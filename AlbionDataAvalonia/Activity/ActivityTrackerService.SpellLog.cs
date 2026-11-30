using Albion.Network;
using AlbionDataAvalonia.Activity.Models;
using System;

namespace AlbionDataAvalonia.Activity;

public sealed partial class ActivityTrackerService
{
    public SpellLog SpellLog { get; } = new();

    public bool SpellCaptureReady
    {
        get
        {
            lock (sync) return HasConfirmedContext && actorJoinStartedAt is null
            && connectionIdentity is not null && !string.IsNullOrEmpty(connectionId);
        }
    }

    public void ObserveSpell(EventPacket packet)
    {
        if (!SpellLogPackets.IsCandidate(packet.EventCode) || !SpellLog.IsEnabled) return;
        lock (sync)
        {
            var at = Utc(packet.CapturedAt);
            if (disposed || !SpellCaptureReady || packet.MessageIdentity is null || string.IsNullOrEmpty(packet.ConnectionId) || at < mapEnteredAt
                || !SameConnection(packet.ConnectionId, packet.MessageIdentity)
                || !Accept(packet.MessageIdentity?.OriginKey, "SpellLog", at)) return;
            if (SpellLogPackets.Read(packet) is not { } spell) { SpellLog.Reject(false); return; }
            var actor = actors.Resolve(spell.Caster);
            if (actor.Kind != ActivityActorKind.Player || !actors.CanAttributeSpell(spell.Caster, at)) { SpellLog.Reject(true); return; }
            SpellLog.Observe(spell, actor.LifetimeId, actor.Name, actor.Relationship == ActorRelationship.Self, at, DateTime.UtcNow);
        }
    }
}
