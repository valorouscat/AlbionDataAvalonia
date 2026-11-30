using Albion.Network;
using AlbionDataAvalonia.Shared;
using System;
using System.Collections.Generic;
using System.Linq;

namespace AlbionDataAvalonia.Activity;

public enum SpellLogState { Started, Finished, Applied, Cancelled }
public sealed record SpellLogEntry(long Id, long ActorObjectId, Guid ActorLifetime, string Player, bool IsSelf,
    int? SpellId, SpellLogState State, DateTime CapturedAtUtc, DateTime ObservedAtUtc, long? Sequence)
{
    internal long CorrelationEpoch { get; init; }
    public DateTime LastCapturedAtUtc { get; init; } = CapturedAtUtc;
}
public sealed record SpellLogSnapshot(long Version, IReadOnlyList<SpellLogEntry> Entries, long Received, long Unsupported, long Unbound);
internal sealed record SpellWireEvent(long Caster, int? Spell, long? Sequence, SpellLogState State);

/// <summary>Experimental scalar event schemas only. No positions, array flattening or guessed field offsets.</summary>
internal static class SpellLogPackets
{
    public static bool IsCandidate(int code) => code is (int)EventCodes.CastStart or (int)EventCodes.CastCancel
        or (int)EventCodes.CastFinished or (int)EventCodes.CastSpell or (int)EventCodes.CastSpells;

    public static SpellWireEvent? Read(EventPacket packet)
    {
        if (!Integer(packet.Parameters, 0, out var caster) || caster <= 0) return null;
        var (spellKey, sequenceKey, state) = (EventCodes)packet.EventCode switch
        {
            EventCodes.CastStart => ((byte)5, (byte)8, SpellLogState.Started),
            EventCodes.CastFinished => ((byte)2, (byte)4, SpellLogState.Finished),
            EventCodes.CastSpell => ((byte)3, (byte)6, SpellLogState.Applied),
            EventCodes.CastCancel => ((byte)255, (byte)2, SpellLogState.Cancelled),
            _ => ((byte)255, (byte)255, SpellLogState.Cancelled)
        };
        if (packet.EventCode == (int)EventCodes.CastSpells || !IsCandidate(packet.EventCode)) return null;
        int? spell = null;
        if (state != SpellLogState.Cancelled)
        {
            if (!Integer(packet.Parameters, spellKey, out var id) || id < 0 || id > int.MaxValue) return null;
            spell = (int)id;
        }
        long? sequence = Integer(packet.Parameters, sequenceKey, out var seq) && seq >= 0 ? seq : null;
        return new(caster, spell, sequence, state);
    }

    private static bool Integer(IReadOnlyDictionary<byte, object> fields, byte key, out long value)
    {
        value = 0;
        if (!fields.TryGetValue(key, out var raw)) return false;
        switch (raw)
        {
            case byte x: value = x; return true;
            case short x: value = x; return true;
            case int x: value = x; return true;
            case long x: value = x; return true;
            default: return false;
        }
    }
}

/// <summary>Bounded, process-local observations. One row per matching cast sequence, never a predicted cooldown.</summary>
public sealed class SpellLog
{
    private const int Capacity = 1000;
    private readonly object gate = new();
    private readonly List<SpellLogEntry> entries = new();
    private long version, nextId, received, unsupported, unbound, correlationEpoch;
    private bool enabled, paused;
    public bool IsEnabled { get { lock (gate) return enabled && !paused; } }
    public void SetEnabled(bool value) { lock (gate) { enabled = value; if (!value) ClearCore(); } }
    public void SetPaused(bool value) { lock (gate) { paused = value; correlationEpoch++; version++; } }
    public void Clear() { lock (gate) ClearCore(); }
    private void ClearCore() { entries.Clear(); correlationEpoch++; received = unsupported = unbound = 0; version++; }
    internal void Reject(bool unknownActor)
    {
        lock (gate) { if (!enabled || paused) return; received++; if (unknownActor) unbound++; else unsupported++; version++; }
    }
    internal void Observe(SpellWireEvent spell, Guid lifetime, string player, bool self, DateTime captured, DateTime observed)
    {
        lock (gate)
        {
            if (!enabled || paused) return;
            received++;
            var match = spell.Sequence is { } sequence ? entries.FindLastIndex(x => x.ActorObjectId == spell.Caster
                && x.ActorLifetime == lifetime && x.CorrelationEpoch == correlationEpoch && x.Sequence == sequence && observed - x.ObservedAtUtc <= TimeSpan.FromSeconds(30)
                && observed >= x.ObservedAtUtc && (spell.Spell is null || x.SpellId == spell.Spell)) : -1;
            if (match >= 0)
            {
                var previous = entries[match];
                // Late starts and retransmitted terminal phases cannot regress a cast's observed state.
                if (captured >= previous.LastCapturedAtUtc && previous.State != SpellLogState.Cancelled
                    && (int)spell.State >= (int)previous.State)
                    entries[match] = previous with { State = spell.State, ObservedAtUtc = observed, LastCapturedAtUtc = captured };
            }
            else entries.Add(new(++nextId, spell.Caster, lifetime, player, self, spell.Spell, spell.State, captured, observed, spell.Sequence) { CorrelationEpoch = correlationEpoch });
            Trim(observed);
            version++;
        }
    }
    internal void ForgetActor(long objectId)
    {
        lock (gate)
        {
            for (var index = 0; index < entries.Count; index++)
                if (entries[index].ActorObjectId == objectId) entries[index] = entries[index] with { CorrelationEpoch = -1 };
        }
    }
    private void Trim(DateTime now, TimeSpan? maxAge = null)
    {
        var retention = maxAge is { } age && age > TimeSpan.Zero && age < TimeSpan.FromMinutes(15)
            ? age : TimeSpan.FromMinutes(15);
        var removed = entries.RemoveAll(x => now - x.ObservedAtUtc >= retention);
        if (entries.Count > Capacity) { entries.RemoveRange(0, entries.Count - Capacity); removed++; }
        if (removed > 0) version++;
    }
    public SpellLogSnapshot Snapshot(DateTime now, TimeSpan? maxAge = null)
    {
        lock (gate) { Trim(now, maxAge); return new(version, entries.AsEnumerable().Reverse().ToArray(), received, unsupported, unbound); }
    }
}
