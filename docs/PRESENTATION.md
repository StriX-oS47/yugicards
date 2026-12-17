# Presentation, themes and reactions

## PC display

The PC is the shared public stage:
- two player panels with Life Points;
- five Monster Zones and five Spell/Trap Zones per player;
- deck, graveyard and banished counters where public;
- turn owner and phase;
- summon/activation/attack presentation;
- spectator-safe public log.

## Phone controller

Each phone (browser) shows:
- its owner's hand only;
- opponent hand count, never identities;
- own LP and opponent LP;
- legal action buttons contextual to the selected card and phase;
- target/zone selection, trap response prompts and the end-turn control.

## Theme packs (browser controller only)

Five original, generated theme packs (no official Yu-Gi-Oh! art, portraits, logos or audio). Artwork lives in `server/AnimeDuel.Server/wwwroot/theme-art/`; the Godot host does not use themes.

| Theme | Arena mood | Matching card back | Event accent |
|---|---|---|---|
| Pharaoh | Ancient Egyptian temple at sunset | Gold eye / hieroglyphic geometry | Gold-violet |
| Cyber Dragon | Blue holographic mechanical arena | Silver-blue dragon vortex | Electric cyan |
| Red-Eyes | Volcanic fortress and lava-lit field | Crimson dragon vortex | Ember red |
| Toon World | Bright floating storybook castle | Golden star and purple storybook magic | Warm gold |
| Stardust | Futuristic cosmic city | Silver-blue celestial compass | Ice blue |

- The selection is stored locally in each browser and is not synchronized to the room or the other player.
- The controller shows event banners for monster summons, Spell/Trap resolution, Battle Phase, battle damage and duel completion, alongside the floating LP indicator.
- Planned: room-wide themes, attack trails and destruction bursts, victory/defeat presentation, reduced-motion mode.

## Reaction preference (planned)

Per-player, per-display setting:
- **Full** — all supported reaction events.
- **Important Only** — boss summon, heavy damage, top deck, low LP, winning move.
- **Minimal** — winning move and match result only.
- **Off** — no character reaction overlays/voice; essential card-state feedback remains.

Rules for all presentation:
- Cosmetic only: reaction events never change game state.
- Never delay a legal action waiting for an animation or voice line; allow skip/fast-forward.
- Keep an event queue with priority and expiry.
- Never expose hidden card identity through reaction text, camera framing or audio.
- Spectators see the same public reaction events as the PC display.
