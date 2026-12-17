# Changelog

## v0.4 — room and session foundation

- Replaced client-claimed `hello` role/player IDs with token authentication (protocol v2).
- Added REST room creation and two-seat joining, short room codes, expiry and per-IP join rate limiting.
- Added 256-bit bearer credentials stored as SHA-256 hashes; each WebSocket authentication consumes its token and returns a rotated one-time reconnect token.
- Added authenticated connection tracking and public/private state snapshot broadcasts.
- Fixed duplicate `TurnPhase` declarations and the broken normal-summon counter reset.
- Updated Godot PC/mobile connection scripts and setup/protocol/security/roadmap documentation.
- Added lightweight source-contract checks. Full .NET build and live integration tests remain outstanding because the .NET SDK is not installed in the current environment.

## v0.5 — privacy hardening and roadmap

- Added a detailed milestone roadmap with implementation checklists, acceptance criteria, release gates and known gaps.
- Updated the root README with the current status, limitations, validation steps and links to project documents.
- Hardened public snapshots to expose zone occupancy and public pile counts only, never raw internal card-instance IDs.
- Made room expiry invalidate every remaining player/display credential for the expired match during cleanup/authentication.
- Expanded source-contract checks for hidden zone IDs and expired-room credential cleanup.

## v0.6 — M1 test foundation

- Added a .NET 8 xUnit test project covering room seats, invalid codes, expiry, one-use authentication, token rotation, turn ownership/stale-state checks, hidden public data and role-filtered WebSocket snapshots.
- Injected `TimeProvider` into `RoomService` for deterministic expiry tests.
- Added a hosted periodic cleanup service so expired rooms and their credentials are removed even when the server is otherwise idle.
- Made server bind address and port configurable through `ANIME_DUEL_BIND_ADDRESS` and `ANIME_DUEL_PORT`.
- Updated setup and test instructions and marked M1 progress accurately.
- Validation in this environment: Python source-contract checks pass; .NET tests/build and Godot runtime remain unverified because their toolchains are unavailable.

## v0.9 — first browser lobby

- Added a browser host lobby served by ASP.NET Core at `/`.
- Added room creation, room code, join URL, expiry display and copy controls.
- Added QR rendering with a manual-link fallback.
- Added a browser join page at `/join.html` that claims one of the two existing player seats.
- Added WebSocket authentication for host display and player browser sessions; the host receives public state only.
- Added a LAN browser-host launcher and updated setup/roadmap documentation.
- This is not yet a playable duel; browser private-hand UI, reconnect UX, spectators and cloud HTTPS/WSS deployment remain unfinished.

## v0.10 — browser player controller foundation

- Replaced the connected-only player page with a responsive duel status/controller view.
- Added live public display of both players' names, LP, hand counts, active turn, phase and turn number.
- Added private display of the connected player's hand count and deck/fusion-deck counts; no opponent private data is rendered.
- Added a version-checked End Turn action with server-authoritative validation and feedback.
- Added sessionStorage persistence of the rotated reconnect token and automatic reconnect attempts after WebSocket closure.
- Expanded source-contract checks for private-state handling, reconnect and end-turn message shape.
- Actual card rendering, draw/deck setup, card actions, reconnect edge-case verification and cloud hosting remain unfinished.

## v0.11 — first server-side duel setup

- Added a server-loaded sample card catalog copied into the application output.
- Starting the duel when the second player joins now creates and cryptographically shuffles a 20-card placeholder deck for each player.
- Deals five opening cards to each player and starts in Main Phase 1.
- End Turn now advances the active player and automatically draws one card for them.
- Private snapshots now contain the owning player's card identities and basic card details; public snapshots continue to expose only hand/deck counts and hidden-zone occupancy.
- Updated the browser controller to render the private hand.
- Added automated test coverage for starting hands and the turn draw.
- Placeholder deck composition deliberately repeats the three original sample card definitions; this is scaffolding, not a balanced or final card pool. Summons, battles, spell/trap activation, effects and full rules remain unimplemented.

## v0.12 — battlefield and starter deck foundations

- Added a live PC host-browser battlefield showing both players, LP, phase/turn, five Monster Zones and five Spell/Trap Zones per side, and public pile counts.
- Public face-up cards can display their identity and stats; face-down card identities remain hidden.
- Added three independent starter deck choices: Balanced Training, Monster Rush and Spell & Trap Practice.
- The server validates deck choice and performs the shuffle; the recipes currently use three original placeholder card definitions.
- Updated browser/security source checks and roadmap.
- Not yet implemented: card placement, summoning, battle, custom deck building/saving, full Godot presentation or online deployment.

## v0.12.1 — join request deck selection fix

- Fixed a compile-time contract mismatch: `JoinRoomRequest` now includes the optional `DeckId` field consumed by the join endpoint and sent by the browser deck selector.
- Kept `DeckId` optional so older clients and API callers continue to join using the Balanced Training default.
- Added a source-contract check for the request DTO/endpoint/browser agreement.

## v0.13 — First playable field actions
- Added server-authoritative Normal Summon (face-up Attack Position) and Set Monster (face-down Defense Position).
- Added setting Spell/Trap cards to an available Spell/Trap Zone.
- Added active-player, Main Phase, card ownership/hand membership, card type, level, summon limit, zone index and occupancy validation.
- Player controller now lets the player select a private hand card and issue the supported actions.
- Public host battlefield updates through the existing state broadcast; face-down cards remain hidden.
- Added xUnit coverage for monster summoning and invalid placement.
- Spell/Trap activation, tribute summons, battle, position changes and card effects remain future work.

## v0.14 — first battle and field interaction actions

- Added private field-card references for the owning player's controller only.
- Added Flip Summon for a previously set monster and restricted position changes to once per turn and not on the turn a monster was summoned/set.
- Added Battle Phase entry, Main Phase 2 entry, direct attacks and attacks against opponent monster zones.
- Added basic ATK/DEF battle damage, monster destruction, Graveyard movement and LP-zero match finish.
- Added activation for the original Quick Recovery Spell after its set turn; it grants 500 LP and moves to the Graveyard.
- Added player-controller controls for field actions and attack targeting.
- Added xUnit coverage for direct attack and delayed Spell activation.
- .NET build/xUnit execution remains pending because no .NET SDK is available in this authoring environment.

## v0.15 — Godot host battlefield and automatic room setup

- Replaced the Godot PC connection shell with a styled battlefield showing both players, LP, pile counts, five Monster Zones and five Spell/Trap Zones per side, turn and phase.
- Godot now creates a room through the REST API, authenticates the returned display token and receives public state over WebSocket.
- Displays the room code and a LAN join URL; clicking the room code copies it.
- Changed the main host launcher to start the server if needed and launch Godot rather than a browser.
- Preserved the browser host lobby as a fallback launcher.
- Runtime verification in Godot on Windows remains outstanding.

## v0.16 — New Godot board, landscape phone controller, local card pool
- Phone: hand cards are bigger and centred; tapping one enlarges it. Inspect overlay (OPP S/T, OPP GRAVE, MY GRAVE) lets you tap revealed cards to read them.
- Server: public state now includes each player's graveyard card list.
- Phone: opponent monster row removed from the main grid; ATTACK opens a target picker (inspect view); direct attack is sent when the opponent has no monsters.
- Godot: turn label shows an integer (was "TURN 6.0").

Godot PC host
- Fixed the grey window on launch (no `class_name` dependency; dark default clear color).
- Launchers default to `D:\Godot_v4.8-stable_win64\Godot_v4.8-stable_win64.exe`; the project launcher now opens the editor.
- Rebuilt the battlefield: card preview + text panel, LP capsules with animated counters, phase column (DP/SP/M1/BP/M2/EP), two 5x2 zone grids, deck/graveyard/fusion/field slots, hand backs at both edges, lobby panel until both players join. All art is drawn in code.
- The duel field is shown only in the Godot app (removed from the browser host and player pages).

Phone / browser player controller
- Rebuilt for landscape: LP capsules, phase chips, tap a hand card -> tap an action -> tap a glowing zone; attack by tapping an enemy monster or Direct Attack; phase banners, LP popups and zone flash. Portrait shows a rotate prompt. Code now in `wwwroot/controller.js` and `controller.css`.
- Real card faces (name bar, attribute orb, stars, art window, ATK/DEF bar); hand peeks from the bottom edge; large preview card.
- Web pages restyled with `theme.css` to match the Godot board.
- Card art: images named after the card id in `wwwroot/cardart/` (png/jpg/webp/bmp) are shown automatically; otherwise generated placeholder art.

Server / data
- Public and private card payloads include attribute, type, description and card id (and stats for your own field cards).
- The card catalog now loads `starter_cards.json` plus every other `*.json` in `data/cards/` (importer schema: `printedEffectText`, `needsReview`, ...). Untitled, needs-review, unknown-kind and stat-less monsters are skipped; artwork keys are ignored. New deck option "Local Card Pool (random 20)". Not compiled in the authoring environment - run `dotnet build`.
- `tools/preview_cards.py` previews what the server will load before you start it.


### v0.16 additions (decks)
- Attack target picker is now a row of tiles (red highlight) with an ATTACK THIS button.
- Deck choice on the join page, loaded from /api/decks: tutorial decks (20), Yugi/Joey/Kaiba/Mai/Pegasus-inspired decks (40 cards, max 3 copies), Random pool (20/10/10), and Random with your own monster/spell/trap counts (40-60 total).
- Themed decks use generic rules (monster type, attribute, attack) over whatever cards are loaded; no card names are hard-coded.
- New original pack data/cards/original_pack.json (16 monsters, 2 spells, 2 traps).

### v0.16 additions (join, drag, QR)
- Join page: removed the "Enter the room code shown by the host." line (status box is hidden until there is a message).
- Phone: drag a hand card onto an empty zone; a prompt offers Summon (face-up Attack) / Set (face-down Defense) for monsters and Set for spells/traps.
- Godot lobby: QR code of the join link, "Copy join link" and "Copy code" buttons (scripts/pc/qr_code.gd, qr_view.gd).

### v0.16 additions (rules)
- Spells can be activated straight from the hand (or set and activated from the field next turn).
- Effects: gain_lp:N, burn:N, draw:N, destroy_all_monsters, destroy_all_opp_monsters, destroy_opp_spelltraps, destroy_target, boost_atk:N (until end of turn), revive (from either graveyard), fusion.
- Trap windows: when you attack and the defender has a trap set since an earlier turn, the attack pauses and they can activate it or pass. Trap effects: negate_attack, destroy_attacker, destroy_all_attackers, reduce_damage:N.
- Tribute summons (Level 5-6 = 1 tribute, Level 7+ = 2) with a tribute picker on the phone.
- Fusion Deck: fusion monsters list their materials (`fusionMaterials` in card JSON; "@Dragon" means any Dragon). Choose the materials or let the server pick.
- Battle: attacking a Defense monster with less ATK than its DEF now hurts the attacker by the difference (real rule).
- Cards without an effectId get a best-effort effect guess from their printed text; override with data/cards/effects.json ({"card id or name": "effect id"}).
- Decks now include Level 5+ monsters (about a quarter) and fusion cards.
- tests/engine: 42 rule checks (`dotnet run --project tests/engine` from the project root).

## v0.17 — themed arenas and event presentation
- Added five original theme packs: Pharaoh, Cyber Dragon, Red-Eyes, Toon World and Stardust.
- Added matching arena backgrounds and card-back artwork for Godot and browser controllers.
- Added theme selectors to the Godot host and browser phone controller; browser selection persists locally.
- Added event-driven host flashes for monster summons, LP damage and battle-phase entry.
- Added browser banners for monster summons and battle-phase entry, alongside existing LP delta indicators.
- Theme choices are currently per-device, not synchronized through the room state.
- Static source checks and browser JavaScript syntax checks pass; Godot runtime parsing and .NET build remain unverified in this environment.

## v0.18
- Restored the Godot host battlefield scripts/card rendering to the v0.16 presentation.
- Moved all five theme choices to the browser controller only.
- Added actual CSS theme rules for battlefield artwork, card backs, borders, panels and phase highlights.
- Kept themes local to each phone; no host-side theme changes.

## Unreleased - repository cleanup
- Removed unused files: Godot `assets/themes` (themes are browser-only since v0.18), the unreferenced Godot mobile controller stub, and a stray Python wheel served from `wwwroot`.
- Merged `THEMES_AND_PRESENTATION.md` and `REACTIONS_AND_PRESENTATION.md` into `docs/PRESENTATION.md`; folded `GAME_RULES_MVP.md` into `GAME_RULES.md` with the values the server actually uses.
- Removed release-note sections duplicated in the README; the changelog is now ordered by version.
