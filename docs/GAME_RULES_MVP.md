# MVP rules proposal

These are provisional tuning values, not final balance decisions.

## Match format

- 1v1, best-of-one.
- 20-card decks.
- 4000 Life Points.
- 3 Monster Zones and 3 Spell/Trap Zones per player.
- 5-card opening hand.
- One normal summon per turn.
- One battle phase per turn.
- 30-second action timer, with a small extension for resolving a chain.
- Target match length: 5–15 minutes.

## Card families

- Monster: level/rank, ATK, DEF, attribute, type, effect text and structured effect identifier.
- Spell: speed/speed class, activation condition and effect identifier.
- Trap: set-first rule, activation condition and effect identifier.

## Turn outline

Draw → Main Phase 1 → Battle Phase → Main Phase 2 → End Phase.

For the first prototype, use a deliberately small effect vocabulary rather than a general-purpose scripting language. Example effect operations: draw, gain LP, inflict damage, destroy a target, change ATK/DEF until end of turn, and negate one activation.

## Reaction presentation

Reaction settings are per player and per display:
- Full: all supported reaction events.
- Important Only: boss summon, major damage, top-deck event, low LP and winning move.
- Minimal: only winning move and match result.
- Off: no character reactions; essential game-state animations remain.

Reactions are cosmetic and must never pause or alter authoritative game rules. A reaction event can be skipped if its presentation timer expires.
