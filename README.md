# Anime Duel v0.17 — themed duel arenas and presentation effects

A standalone multiplayer-first anime card duel game inspired by the classic Power of Chaos and Tag Force experience. This is a new game with its own engine, networking and presentation, not a direct port. It does not require Power of Chaos to be installed during development. Original game assets/card data are deferred; the repository does not redistribute Konami assets.

## Product pillars

1. Classic-era rules and presentation: card types, tribute summons, battle positions, Fusion, Spells, Traps, chains and a five-monster/five-spell-trap field.
2. Shared PC display: public battlefield, LP, turn state, reactions and spectator view.
3. Private phone controllers: each player sees their own hand; opponent hand identities are never sent to the PC display or other player.
4. Classic rules by default. Faster duel presets are optional, not replacements for the classic experience.
5. Data-driven card definitions and effects. Local card importing is deferred until the duel engine and clients are substantially implemented.

## Project structure

```text
client/godot/                 Godot 4 PC and Android client shells
server/AnimeDuel.Server/      ASP.NET Core authoritative server
 data/                         Card schema and sample placeholder collection
 docs/                         Architecture, rules, protocol, security and roadmap
 tests/                        Python source checks and .NET automated tests
```

## Current status

**v0.17 is an early multiplayer duel prototype with the first selectable visual theme pack; it is not yet a complete finished game.** The server supports room creation, two player seats, role-scoped credentials, authenticated WebSockets and private/public snapshots. Two browser players can join, select from three original placeholder deck recipes and receive shuffled 20-card decks with five-card opening hands. The Godot PC host now creates its own room, authenticates with the display token and renders both sides of the battlefield, LP, pile counts and public face-up cards; hidden identities remain private. Players can Normal Summon or Set Level 4-or-lower monsters, Set Spells/Traps, Flip Summon a previously set monster, change a face-up monster's battle position once per turn, enter the Battle Phase, attack directly or target an opposing monster, and activate the sample Quick Recovery Spell after its set turn. Basic battle damage, monster destruction, Graveyard movement and LP updates are server-authoritative. The current effect implementation only handles the one original sample Spell; Trap response windows, chains, a full effect registry, complete tribute UI/rules, advanced battle timing, custom decks, Fusion, a full effect registry and cloud hosting remain unfinished. The Godot host now has five selectable character-inspired arena themes, matching card backs and event-driven summon/damage/phase flashes. The browser phone controller has the same five selectable arena/card-back themes and summon/battle banners. Theme selection is currently local to each display/controller and is not synchronized between devices. The Godot host still needs a real Windows runtime acceptance pass.

Public snapshots expose face-up card details and zone occupancy, but never internal card-instance IDs or face-down identities. The owner-only private snapshot includes opaque references for their own field cards so their controller can submit legal field actions. Expired room cleanup invalidates credentials associated with expired matches.

A first .NET test suite now covers room seating, invalid codes, credential rotation/expiry, public snapshot secrecy and role-filtered WebSocket snapshots. Room expiry also runs on a background cleanup service. The server bind address and port are configurable. Still missing are durable room recovery/reconnect UX, cloud hosting for cross-network play, custom deck building and saving, tribute selection, Trap activation/response chains, Fusion, a general card-effect registry and finished phone-controller presentation. The card importer remains intentionally deferred.

## Windows quick launchers

- Double-click **Start Anime Duel Server.bat** to start the ASP.NET Core server in its own console window. Keep that window open; press Ctrl+C in it to stop the server. The health endpoint is `http://127.0.0.1:8080/health`.
- Double-click **Open Anime Duel Host.bat** to launch the Godot host battlefield. It starts the local server automatically if it is not already running, then opens the Godot project. If Godot is not found, paste the path to your Godot 4 executable. The host creates a room and displays the room code and phone join URL.
- Double-click **Open Anime Duel Godot Project.bat** to open the current Godot client project in the Godot editor. It first checks `D:\Godot_v4.8-stable_win64\Godot_v4.8-stable_win64.exe`; if Godot is elsewhere, paste its full path when prompted. You can also set the `GODOT_EXE` environment variable.

These are convenience launchers, not a finished game executable. The Godot host is now the intended PC display and automatically creates a room; the browser remains the player controller on phones/other PCs. The browser lobby is retained as a development fallback. Cross-network internet play is not available yet.

## Run the server on Windows

Install the .NET 10 SDK, then in PowerShell:

```powershell
cd .\server\AnimeDuel.Server
dotnet restore
dotnet run
```

Health check: `http://localhost:8080/health`

By default, the server listens on all network interfaces at port 8080 for LAN testing. Configure it with environment variables before starting:

```powershell
$env:ANIME_DUEL_BIND_ADDRESS = "0.0.0.0" # use 127.0.0.1 to restrict to this PC
$env:ANIME_DUEL_PORT = "8080"
```

Create a room from the browser lobby (`http://localhost:8080/`) or through the API:

```powershell
$room = Invoke-RestMethod -Method Post -Uri "http://localhost:8080/api/rooms"
$room | Format-List
```

Join from each phone (use the PC's LAN IP, not localhost, when calling from another device):

```powershell
$join = Invoke-RestMethod -Method Post -Uri "http://<PC-LAN-IP>:8080/api/rooms/$($room.roomCode)/join" -ContentType "application/json" -Body '{"displayName":"Player 1"}'
$join | Format-List
```

Treat tokens as passwords; do not share screenshots containing them. The PC display receives public state only. The Godot PC host now creates a room, obtains the display token and connects to the authenticated WebSocket automatically. The PC scene renders public duel state; private card identities remain on the players’ own browser controllers.

## Browser lobby notes

- Host: `http://localhost:8080/`
- Player join page: `http://localhost:8080/join.html?code=ROOMCODE`
- A room currently supports two player seats; a third join is rejected.
- QR rendering uses a browser QR library from a CDN; the plain join link and code remain available if the CDN is blocked.
- Local/LAN use only at this stage. The server currently uses HTTP; do not expose it directly to the public internet. Cloud HTTPS/WSS hosting is a later milestone.
- The Godot battlefield is the primary public-state display and automatically receives a display token. The browser host page remains available as a fallback/debug view. The player page shows live LP/turn status and private hand cards, and supports server-validated card placement, Flip Summon, position changes, Battle Phase entry, attacks, sample Spell activation and End Turn.

## v0.14.1 hotfix

The join request now accepts the optional `deckId` field used by the browser deck selector. Older clients that omit it continue to use the `balanced` starter deck.

## Local card pool

Put card JSON files generated on your own PC (for example `data/cards/imported_placeholders.json`) next to `starter_cards.json` and the server loads them automatically; artwork keys are ignored. Run `python tools/preview_cards.py` first to see which cards will load and why others are skipped. Pick **Local Card Pool (random 20)** on the join screen to play with them. Monsters above Level 4 need tribute summons, which are not implemented yet, so the pool deck only uses Level 4 and below.

## Validation

Run the lightweight source-contract checks from the repository root:

```powershell
python .\tests\verify_security_contract.py
```

These checks are not a replacement for a .NET build or integration tests. Install .NET 10 and run:

```powershell
cd .\server\AnimeDuel.Server
dotnet build
```

Run the .NET automated tests (requires NuGet package restore):

```powershell
dotnet test .\tests\AnimeDuel.Server.Tests\AnimeDuel.Server.Tests.csproj
```

The browser player page shows private hand cards, supported field actions, deck counts and turn controls. The server deals five cards from a shuffled 20-card placeholder deck to each player and draws one for the next player after End Turn. Two browser players have been successfully connected by the user; End Turn and the v0.14 summon/battle/Spell actions have also been confirmed working by the user. The Godot host now owns the public battlefield. The next steps are tribute-summon selection, Trap response windows/chains, a broader effect registry, card inspection and feedback, custom deck building/saving, more battle edge cases and cloud HTTPS/WSS deployment for cross-network play.

## Project documents

- [`docs/ROADMAP.md`](docs/ROADMAP.md) — complete implementation plan, current gaps, priorities and acceptance criteria.
- [`docs/CHANGELOG.md`](docs/CHANGELOG.md) — version-by-version changes.
- [`docs/PRODUCT_VISION.md`](docs/PRODUCT_VISION.md) — agreed product direction.
- [`docs/GAME_RULES.md`](docs/GAME_RULES.md) and [`docs/GAME_RULES_MVP.md`](docs/GAME_RULES_MVP.md) — rules direction and provisional notes.
- [`docs/NETWORK_PROTOCOL.md`](docs/NETWORK_PROTOCOL.md) — WebSocket and room protocol.
- [`docs/SECURITY_AND_PRIVACY.md`](docs/SECURITY_AND_PRIVACY.md) — private-hand and session design.
- [`docs/CARD_DATA_AND_IMPORT.md`](docs/CARD_DATA_AND_IMPORT.md) — card schema and deferred importer.


## v0.17 — theme packs and duel event effects

- Added five original, character-inspired theme packs: Pharaoh, Cyber Dragon, Red-Eyes, Toon World and Stardust.
- Each pack includes an arena background and matching card-back artwork, generated as original assets rather than copied anime/card art.
- Added a Godot host theme selector; it updates the arena, all face-down field cards, piles and hand card backs.
- Added a browser controller theme selector with persistent local preference and matching arena/card-back artwork.
- Added event-driven visual flashes/banners for monster summons, battle phase and LP damage.
- Theme selection is currently local per device; synchronizing a room-wide theme remains future work.
- Full Godot runtime validation remains outstanding.

## v0.15 — Godot host battlefield and automatic room setup (historical; see docs/CHANGELOG.md for v0.16)

- Replaced the Godot PC connection shell with a styled duel-board layout showing both players, LP, pile counts, five Monster Zones and five Spell/Trap Zones per side, turn and phase.
- Godot now creates a room through the server API, receives the display credential and authenticates automatically over WebSocket.
- The host displays the room code and a LAN join URL; clicking the code copies it. The public display never receives private hand identities.
- Changed **Open Anime Duel Host.bat** to start the backend when needed and launch the Godot host instead of opening the browser lobby.
- Kept the browser host lobby as an optional fallback via **Open Anime Duel Browser Lobby.bat**.
- The phone player controller remains browser-based by design.
- Runtime verification in Godot on Windows is still required; no Godot executable is available in this authoring environment.

### v0.13 gameplay actions (historical)
The active player can Normal Summon or Set a Level 4-or-lower monster and Set a Spell/Trap into an available zone. They can later Flip Summon, change battle position, enter Battle Phase, attack an opposing monster or attack directly, and activate the sample Quick Recovery Spell after its set turn. The server validates actions, resolves basic battle damage/destruction and updates the shared PC battlefield. Full tribute selection, Trap response timing and a general card-effect system are still incomplete.


## v0.18 — controller themes corrected

The Godot host battlefield has been restored to the familiar v0.16 presentation. Theme selection and artwork are now exclusively on the browser player controller, as requested. The five browser themes use matching arena backgrounds and illustrated card backs:
- Pharaoh
- Cyber Dragon
- Red-Eyes
- Toon World
- Stardust

Each phone remembers its own selected theme. The theme is a visual preference and does not change game rules or the Godot host display. The browser CSS now explicitly applies theme artwork and matching accent colours; the previous release only changed a `data-theme` attribute without defining the required theme styles.
