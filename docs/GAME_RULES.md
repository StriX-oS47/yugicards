# Game rules direction

## Current prototype profile (implemented)

- 1v1, best-of-one; 8000 Life Points; five Monster Zones and five Spell/Trap Zones per player.
- 20-card decks, 5-card opening hand, one draw at the start of each turn.
- One Normal Summon/Set per turn; tribute summons (Level 5-6 = 1 tribute, Level 7+ = 2); Flip Summon; one battle-position change per monster per turn.
- Battle Phase with direct attacks, monster attacks, trap response windows and a small effect vocabulary (see `data/cards/README.md`).
- The 30-second action timer and Quick Duel presets below are not implemented yet.

## Default ruleset

The default should be a classic-era rules profile, not modern Master Duel rules. Exact rulings and card legality must be pinned to a named historical profile before implementation is considered complete.

Initial target:
- 8000 Life Points.
- 40-card minimum Main Deck.
- Five Monster Zones and five Spell/Trap Zones per player.
- Normal Summon/Set and Tribute Summon.
- Face-up Attack, face-up Defense and face-down Defense positions.
- Flip Summon and Flip Effects.
- Battle Phase and damage calculation.
- Spell/Trap activation and chain/response windows.
- Fusion Summoning and a separate Fusion/Extra Deck area as appropriate to the chosen era.
- Graveyard and banished/removed-from-play zone.
- Field Spell handling and card-specific restrictions.

These values are a starting compatibility profile. Before finalizing card rulings, verify the precise Power of Chaos title/version targeted. Do not mix in modern mechanics such as Pendulum, Link or modern Extra Deck rules unless a separate optional format explicitly adds them.

## Turn state machine

1. Start Turn
2. Draw Phase
3. Standby Phase
4. Main Phase 1
5. Battle Phase
   - Start Step
   - Battle Step
   - Damage Step
   - End Step
6. Main Phase 2
7. End Phase
8. Next player's Start Turn

The server owns phase transitions. A player may only submit actions legal in the current phase. Reaction windows can temporarily suspend the active action flow while a chain is resolved.

## MVP action set

- Draw (server-managed).
- Normal Summon.
- Tribute Summon.
- Set Monster.
- Change Battle Position, subject to once-per-turn and summoning-sickness rules for the selected ruleset.
- Set Spell/Trap.
- Activate Spell/Trap.
- Declare Attack and select target.
- Direct Attack when legal.
- Respond to chain prompt.
- End Phase / End Turn.

## Match pacing

The default should feel like classic Power of Chaos. Fast-match options are separate presets:
- Standard Classic: full rules profile.
- Quick Duel: optional lower LP / compact deck settings, clearly labelled.
- Practice: optional AI opponent later.

A configurable action timer should warn before timeout and apply a clear timeout policy. Animations never hold the authoritative game state hostage.
