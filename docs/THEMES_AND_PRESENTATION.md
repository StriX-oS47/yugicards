# Theme packs and duel presentation (v0.17)

The first visual theme pack uses original generated artwork and does not bundle official Yu-Gi-Oh! card illustrations, character portraits, logos or audio.

| Theme | Arena mood | Matching card back | Event accent |
|---|---|---|---|
| Pharaoh | Ancient Egyptian temple at sunset | Gold eye / hieroglyphic geometry | Gold-violet |
| Cyber Dragon | Blue holographic mechanical arena | Silver-blue dragon vortex | Electric cyan |
| Red-Eyes | Volcanic fortress and lava-lit field | Crimson dragon vortex | Ember red |
| Toon World | Bright floating storybook castle | Golden star and purple storybook magic | Warm gold |
| Stardust | Futuristic cosmic city | Silver-blue celestial compass | Ice blue |

## Current behavior

- The Godot host selector changes its arena background and all card backs shown on the public display.
- The browser player selector changes the controller's arena and card backs; its choice is stored locally in that browser.
- Theme selection is currently per device and is not synchronized to the room or other player's device.
- The Godot display flashes and announces monster summons, LP damage, Spell/Trap resolution, Battle Phase entry and duel completion.
- The browser controller displays event banners for monster summons, Spell/Trap resolution, Battle Phase, battle damage and duel completion. LP changes also retain the existing floating numeric indicator.

## Planned presentation improvements

- Room-wide theme selection so the host and both players always match.
- Dedicated attack trails, destruction bursts, Spell/Trap activation sequences, and victory/defeat presentation.
- Optional reduced-motion mode and per-event volume/visual settings once original sound assets are added.
