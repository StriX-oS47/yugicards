# Anime presentation and reaction system

## PC display

The PC is the shared public stage:
- two player panels with character portraits and Life Points;
- five Monster Zones and five Spell/Trap Zones per player;
- deck, graveyard and banished counters/inspection where public;
- turn owner, phase and timer;
- summon/activation/attack presentation;
- spectator-safe public log.

## Mobile controller

Each phone shows:
- its owner's hand only;
- opponent hand count, never identities;
- own LP and opponent LP;
- legal action buttons contextual to selected card and phase;
- target/zone selection;
- chain response prompts;
- end turn and timer state.

## Reaction preference

Per-player preference:
- Full
- Important Only
- Minimal
- Off

Suggested event classes:
- Top Deck
- Heavy Damage
- Boss Monster Summon
- Winning Move
- Low Life Points

Important Only includes those high-impact events. Minimal includes winning move and match result. Off disables character reaction overlays/voice lines but not essential card-state feedback.

## Presentation rules

- Cosmetic only: reaction events never change game state.
- Never delay a legal action waiting for a voice line.
- Allow skip/fast-forward.
- Keep an event queue with priority and expiry.
- Do not expose hidden card identity through reaction text, camera framing or audio.
- Spectators see the same public reaction events as the PC display.
