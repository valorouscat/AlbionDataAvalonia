# Experimental spell log

Open **Activity › Spell log**. The default compact overlay shows only `Player · Spell`. Options independently enable player, spell, local capture time and status. At least one field remains visible. Copy exports the displayed fields only. The window supports pause/resume, clear, a 1–100 row limit, including own casts, numeric-ID-only spell labels, opacity, topmost mode and Windows click-through. Auto-clear is enabled by default: each cast expires 30 seconds after its last observed update, including while paused or hidden. Options can disable it or set retention to 1–900 seconds; expired entries are removed from memory and do not return when settings change. The 1,000-entry / 15-minute cap always applies. Opening Options unlocks clicks and expands the widget; closing Options restores its prior compact size. Ctrl+Alt+J hides/shows it, and Ctrl+Alt+K changes overlay/interactive mode. Global shortcuts and click-through require Windows; registration failure leaves the window interactive. The window reuses the combat meter's overlay platform and single-window/placement infrastructure.

The log listens only while its window is open, including when hidden. It is independent of Activity recording to SQLite. After capture restarts it waits for a fresh Join/transport binding before accepting casts, even if Activity retains its old context. It stores up to 1,000 casts / 15 minutes in memory and clears on zone transition, capture restart, window close or application exit. Pause skips new events and breaks in-flight phase correlations. Loaded player identities come from Activity's actor context, never guessed names or coordinates. Mob and unknown actor IDs, and post-Leave casts without a new player baseline, are excluded and counted. A missing player baseline cannot be reconstructed from a cast.

## What this experiment establishes

The implementation can decode selected scalar received events and display a log. It does **not** establish whether a specific game version delivers those events for loaded players outside the screen. It does not decrypt positions, infer distance, identify an off-screen player from coordinates, infer cooldowns or reconstruct missed traffic.

The initial desktop adapter consumes existing shared `EventPacket` envelopes; it is not another Photon parser. It follows the current `EventCodes` enum and these provisional field layouts:

| Event | Caster | Spell index | Cast sequence | Meaning displayed |
|---|---:|---:|---:|---|
| CastStart (14) | 0 | 5 | 8 | Started |
| CastCancel (16) | 0 | absent | 2 | Cancelled |
| CastFinished (18) | 0 | 2 | 4 | Finished |
| CastSpell (19) | 0 | 3 | 6 | Spell event |

`CastSpell` is not proof of damage, a hit or a successful effect. `CastSpells` (20) batch layouts and unsupported/malformed scalar layouts are counted but not flattened or guessed. The adapter accepts integral scalar IDs only. Cast phases merge only for the same actor lifetime, cast sequence and compatible spell ID within 30 seconds. Unmatched cancellations remain `Unknown spell`; a late earlier phase cannot regress the latest observed phase. Leave, pause and zone/capture boundaries break correlations. Existing transport-origin deduplication, connection/generation/challenge and map-time checks run before attribution.

Field-layout references (independent public implementations, not live capture validation):

- [CastStart](https://github.com/Kootain/albiongo/blob/main/pkg/protocol/types/event_14_cast_start.go)
- [CastCancel](https://github.com/Kootain/albiongo/blob/main/pkg/protocol/types/event_16_cast_cancel.go)
- [CastFinished](https://github.com/Kootain/albiongo/blob/main/pkg/protocol/types/event_18_cast_finished.go)
- [CastSpell](https://github.com/Kootain/albiongo/blob/main/pkg/protocol/types/event_19_20_cast_spell.go)

## Spell reference and patch drift

`ReferenceData/spell-catalog.json.gz` contains 9,350 indexed entries generated from the pinned [ao-bin-dumps spells.xml](https://github.com/ao-data/ao-bin-dumps/blob/d277a5cf8a76535f1dccadbf35b36350ae2665aa/spells.xml). The catalog records the source URL and SHA-256. The generator preserves XML document order, skips color tags and reserves an extra index for an active spell's nested channeling spell. A grouped JSON list loses this ordering. Indexing can be cross-checked against [Triky313's SpellData](https://github.com/Triky313/AlbionOnline-StatisticsAnalysis/blob/main/src/StatisticsAnalysisTool/GameFileData/SpellData.cs) and [albiongo's generator](https://github.com/Kootain/albiongo/blob/main/cmd/data_gen/pkg/spell.go).

Names use the already bundled English localization; missing translations keep the unique name, and out-of-range IDs show `Spell #ID`. Numeric IDs and unique names remain in row tooltips. A game update can shift otherwise valid indexes: reference labels are **not** proof of a live match. Options › Reference spell names can be disabled to show network IDs while validating a new patch. Do not map an unordered list by position.

Regenerate after checking a new game dump revision (refresh the existing English reference first if needed):

```sh
python3 scripts/generate-spell-catalog.py --revision d277a5cf8a76535f1dccadbf35b36350ae2665aa
```

## Live verification

1. Enable own casts temporarily and confirm several known cast, instant, channelled and cancelled spells, comparing both IDs and names.
2. With another player, record their known sequence of spells while standing outside the screen but after receiving their character baseline. Then repeat approaching into view and leaving reception range. Capture synchronized video and the displayed log. Do not describe the threshold as a known distance from this overlay alone.
3. Check whether started, finished and spell-event phases arrive, and whether sequence IDs correlate. Inspect the Options counters for unsupported layouts and unbound/non-player actors; a missing row is not proof the player did not cast.
4. Test zone changes, reconnect/capture restart, object-ID reuse, pause/resume and a window close/reopen. Confirm old casts do not become a new player's casts.
5. On Windows, verify both hotkeys with the game focused and test click-through/recovery with the map and combat widget open. Linux headless screenshots do not verify Win32 behavior or off-screen delivery.

The screenshots in this change use actual Avalonia controls with synthetic decoded event observations, not a live game capture.
