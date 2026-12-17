# Anime Duel — development roadmap

Last updated: 2026-12-16  
Current package: **v0.17 — five selectable arena/card-back themes and event effects**  
Status: **early playable duel prototype; major classic rules and online deployment remain incomplete**

This roadmap is the project's source of truth for what exists, what is incomplete, and what should be built next. Check items only when the implementation and its verification are actually complete. A design note or placeholder does not count as an implemented feature.

## Product decisions that are already settled

- Standalone new game; not a direct port and does not require Power of Chaos installed to develop.
- Godot 4 clients: PC battlefield/display and Android private controller; ASP.NET Core C# authoritative server over WebSockets.
- Classic-era duel experience is the default: 8000 LP, five Monster Zones and five Spell/Trap Zones, classic turn flow, tribute summoning, battle positions, Fusion, Spells, Traps and monster effects.
- The PC sees public match information. Each phone sees only its own hand and private information. Hidden card identities must never be sent to another player or the PC display.
- Original card-pool and local asset importing is deferred until the duel engine and clients are substantially implemented and actual user-supplied sample files can be inspected.
- Do not redistribute proprietary game code, card artwork, audio or voice lines. Use original placeholders until the user imports their own local assets.

## Current implementation snapshot

### Present in the repository

- [x] ASP.NET Core .NET 10 server project and `/health` endpoint.
- [x] Server-created matches with two fixed player seats.
- [x] Six-character room codes; room lifetime and join rate limiting.
- [x] Separate display and player bearer credentials; client cannot choose its own role or player ID.
- [x] SHA-256 token hashes, one-use authentication tokens and token rotation for reconnect.
- [x] WebSocket authentication, message size limit, ping/pong and state request messages.
- [x] Public and per-player private snapshot methods.
- [x] Turn ownership and stale-state checks for supported actions.
- [x] Normal Summon and Set Monster for Level 4-or-lower monsters during Main Phase.
- [x] Set Spell/Trap cards during Main Phase.
- [x] Player controller hand-card selection and action controls; public host battlefield reflects placement.
- [x] Server-loaded sample card catalog, shuffled 20-card placeholder decks and five-card opening hands.
- [x] Private card identity rendering and automatic draw for the next player after End Turn.
- [x] Godot PC host creates a room, authenticates its display session and renders the public duel battlefield; mobile controller networking shell remains available.
- [x] Card schema and a tiny non-proprietary sample data file.
- [x] Lightweight Python source-contract checks.
- [x] Public snapshot hardening: public zone slots expose occupancy only, not internal instance IDs; graveyard and banished piles expose counts only until a card visibility registry exists.
- [x] Expired room cleanup now invalidates all remaining credentials for that match when authentication is attempted.

### Known limitations and unfinished work

- [ ] The .NET project has not yet been compiled in this environment. A successful Python source check is not proof that the C# project builds.
- [x] .NET xUnit test project exists; latest changes still need a Windows build/test run.
- [x] Browser room-code/QR pairing UI exists and two player connections have been confirmed by the user.
- [ ] Browser controller is still a prototype: it supports private hand viewing, summon/set, field actions, basic attacks, sample Spell activation and End Turn, but lacks Trap activation, chain prompts, card inspection and polished action feedback.
- [ ] No durable storage; rooms, matches and sessions are lost when the server restarts.
- [ ] Reconnect uses rotated one-use tokens stored in sessionStorage and retries after a socket close; refresh/network-loss recovery still needs real-device verification.
- [x] Starter deck selection, server-side shuffle, five-card opening hands and turn draws are implemented.
- [ ] Custom deck registration, saving, mulligan/setup flow and deck validation are unfinished.
- [ ] No complete duel phase progression or phase-specific legal-action validation.
- [x] Normal Summon/Set Monster (Level 4 or lower) and Set Spell/Trap are implemented.
- [ ] Tribute summon, change-position restrictions, attack, damage, destruction and battle resolution remain unfinished.
- [ ] No Spell/Trap activation, chain stack, response windows, timing rules or effect resolution.
- [ ] No Fusion summon or Fusion Deck handling.
- [ ] Card definitions are data structures only; there is no validated card database loader or effect registry.
- [ ] Godot host now has a first battlefield layout, but still needs runtime polish, card artwork/backs, animations, QR display and robust window scaling. The mobile client remains browser-based; a native mobile client is not yet finished.
- [ ] No spectator management, match result screen, reconnect indicator or robust disconnect policy.
- [ ] No card importer. This is intentionally deferred.

## Next milestone — M1: buildable, tested multiplayer foundation

**Priority: do this before implementing more duel rules.**

- [ ] Build with .NET 10 on Windows and Linux (current project target); resolve every compiler warning/error that affects correctness.
- [x] Add a .NET test project for `RoomService`, `MatchEngine` and role-filtered snapshot delivery.
- [x] Add tests for room creation, first/second/third seat behavior and invalid codes.
- [x] Add deterministic room/session expiry tests using an injected clock.
- [x] Add tests that expired room credentials are rejected for both players and display.
- [x] Add tests for one-use authentication and token rotation/re-authentication.
- [x] Add WebSocket hub tests that player 1 cannot receive player 2's private hand, player 2 cannot receive player 1's, and the display receives neither.
- [x] Add serialized public-projection tests for hidden card-instance IDs.
- [x] Exercise actual JSON serialization through the WebSocket snapshot sender in privacy tests.
- [ ] Add a local two-phone/PC end-to-end checklist and verify the Godot scripts against the actual protocol.
- [x] Add configurable bind address/port and LAN setup instructions. Keep the server on a trusted LAN; do not expose unauthenticated room creation to the public internet.

**M1 progress (v0.6):** the .NET test project and the automated room/token/privacy tests are written; room expiry now has periodic background cleanup; bind address/port are configurable. These tests have not yet been executed because the current development environment has no .NET SDK.

**M1 acceptance remains open:** `dotnet test` passes; `dotnet build` succeeds; a PC display and two phones can join one room; a reconnect works; and automated tests prove private hand data never reaches another role.

## M2: classic duel setup and turn loop

- [x] Add server-owned starter deck recipe selection and validate deck IDs before seat assignment.
- [ ] Implement custom deck registration/validation, deck size limits and duplicate-copy limits once the exact target card pool/rules profile is confirmed.
- [ ] Shuffle decks with server-side randomness; never accept client-chosen deck order.
- [ ] Implement starting LP (8000), opening hands, starting-player selection and initial state.
- [ ] Implement Draw, Standby, Main Phase 1, Battle Phase, Main Phase 2 and End Phase transitions.
- [ ] Define first-turn draw behavior and the exact classic-era rules profile in a dedicated rules document.
- [ ] Implement once-per-turn draw and normal summon accounting.
- [ ] Enforce legal actions, active player, phase, zone capacity and action preconditions server-side.
- [ ] Add deterministic rule tests for every phase transition and invalid action.

**M2 acceptance:** two players can start a duel with validated decks, draw correctly and complete repeated turns without client-authoritative state.

## M3: monsters and battle system

- [ ] Implement card-instance registry and server-owned instance IDs.
- [ ] Implement hand-to-field placement, face-up summon and face-down set.
- [ ] Implement normal summon and tribute summon requirements.
- [x] Implement basic attack/defense positions and once-per-turn position changes.
- [x] Implement basic attack declaration, target validation, battle damage, LP changes and destruction.
- [x] Implement direct attacks and empty/opposing zone checks.
- [ ] Add battle-step/damage-step rules and edge-case tests.
- [x] Implement safe public card visibility: face-up card details are public; face-down card identity remains hidden; owners see their own set cards privately.

**M3 acceptance:** a complete monster-only duel can be played from setup to a valid win/loss result.

## M4: Spells, Traps, chains and effects

- [ ] Complete Spell/Trap set and activation rules: setting works and one sample Spell activates after its set turn; Trap activation is not implemented.
- [ ] Implement response windows and a server-authoritative chain stack.
- [ ] Implement Spell Speed/chain legality for the selected classic rules profile.
- [ ] Create a data-driven effect registry; card data references known effect IDs, never executable arbitrary scripts.
- [ ] Expand beyond the single sample LP-gain Spell effect to a testable effect registry (draw, damage, destroy, stat modification and negation).
- [ ] Implement effect costs, targets, resolution order, negation and graveyard movement.
- [ ] Add Fusion Deck data, material validation and Fusion summon flow.
- [ ] Expand rule tests for chains, timing and simultaneous/triggered effects.

**M4 acceptance:** the selected starter card set can be played end-to-end with deterministic, tested effect resolution.

## M5: usable PC and mobile clients

- [x] Godot PC room creation, display-token handling and room-code display (QR rendering remains open).
- [x] Basic phone join flow, player name, reconnect token rotation and connection error states.
- [ ] Verify reconnect after refresh and network interruption on real devices.
- [x] Build the Godot public duel board with both players' LP, turn/phase, five monster slots and five Spell/Trap slots per side.
- [x] Render public face-up card details and face-down placeholders without leaking identity.
- [x] Show each phone its own private hand count and deck/fusion-deck counts.
- [x] Render actual private card identities and currently supported legal card-action controls in the browser controller.
- [ ] Add card inspection, selection/targeting, confirmation and action-result feedback.
- [ ] Add responsive layouts for phone portrait/landscape and PC display resolutions; current Godot layout is desktop-first.
- [ ] Add disconnect/reconnect status, match end screen and rematch flow.
- [ ] Test on Windows PC plus Android devices over the same LAN.

**M5 acceptance:** two people can comfortably play a complete duel using one PC display and one phone each, without needing editor/debug tools.

## M6: presentation and quality

- [ ] Add configurable reaction levels: Full, Important Only, Minimal and Off.
- [ ] Add original placeholder character portraits, summon overlays, card animations and sound hooks.
- [ ] Add optional voice-line support only for assets the project is permitted to use.
- [ ] Add deck editor, saved decks and match history.
- [ ] Add spectator-only clients and spectator privacy tests.
- [ ] Add accessibility, localization, settings and performance testing.
- [ ] Add optional quick-duel presets without replacing the classic default.

## M7: card collection compatibility/importer — intentionally late

- [ ] Inspect actual user-supplied local sample files before selecting parsers or assuming file formats.
- [ ] Document supported source versions and import limitations.
- [ ] Build a local-only importer for card metadata and permitted user-owned local assets.
- [ ] Keep proprietary assets out of the distributed source package and public builds.
- [ ] Verify imported card definitions against schema and effect support.

**M7 acceptance:** the user can import a supported local collection on their own machine without the repository distributing proprietary assets.

## Release gates

- **Prototype playable:** M1–M3 complete.
- **Classic rules playable:** M1–M5 complete, with core Spell/Trap/Fusion coverage from M4.
- **Feature-complete first release:** M1–M6 complete for the selected card pool.
- **Collection compatibility:** M7 complete separately; not a blocker for developing or playing with original placeholder/sample cards.

## Working rules for future development

1. Inspect and continue from the newest project package; never restart from an older starter archive.
2. Implement a coherent milestone before requesting user testing. Avoid repeated small download/test cycles.
3. Keep this roadmap, README, changelog, protocol and code synchronized whenever scope or implementation changes.
4. Mark features complete only after implementation and appropriate tests.
5. Report build/test commands and results honestly. If a toolchain is unavailable, state that explicitly.
6. Preserve the classic-era direction. Do not silently add modern-era mechanics or change the rules profile.


## v0.9 progress — first browser pairing UI

- [x] Serve a static host page from ASP.NET Core.
- [x] Create a room from the host page using the existing room API.
- [x] Show six-character room code, join URL, expiry and a copyable display token.
- [x] Render a QR code when the external QR helper is available; preserve the manual link/code fallback.
- [x] Authenticate the host browser as the display role and receive public snapshots only.
- [x] Add a phone/PC browser join page that claims one of the two player seats through the existing join API.
- [x] Authenticate the player browser using the returned one-use token and rotate it on WebSocket welcome.
- [ ] Render the player's private hand and actionable controls in the browser.
- [ ] Reconnect automatically after refresh/network interruption, with safe token recovery.
- [ ] Verify a real PC plus two phones on the same LAN.
- [ ] Deploy behind HTTPS/WSS and verify players on different networks.

**Important:** this milestone is a pairing and connection prototype only. It does not start a playable duel, implement spectator seats, or provide internet-wide hosting. The room remains in memory and expires after 30 minutes.


## v0.10 progress — browser controller foundation

- [x] Replace the static connected message with a responsive duel-status view on the player page.
- [x] Render both players' display names, LP, hand counts, active-turn highlight, phase and turn number from public snapshots.
- [x] Render the connected player's private hand count and deck/fusion-deck counts from the role-filtered private snapshot.
- [x] Add an End Turn control that sends the current state version; server-side turn ownership and stale-state checks remain authoritative.
- [x] Persist the rotated one-use reconnect token in sessionStorage and retry after WebSocket closure.
- [ ] Actual card faces, drawing, deck setup and card actions remain unimplemented.
- [ ] Reconnect behavior needs real-device verification, especially abrupt network loss before a rotated token is received.

**Pairing acceptance update:** the user successfully connected two browser players to one room in v0.9. This confirms room creation and two-seat pairing on the tested setup. It does not yet verify PC + two phones, reconnect, .NET build/test results in the development environment, or internet-wide access.


## v0.11 progress — first duel setup

- [x] Load the original sample card catalog on the server.
- [x] When the second player joins, create and shuffle a 20-card placeholder deck for each seat.
- [x] Deal five opening cards privately to each player.
- [x] Render card name, type and basic monster stats only in the owning player's browser.
- [x] End Turn advances to the opponent and draws one card server-side.
- [x] Keep public snapshots free of card identities and opaque instance IDs.
- [ ] Replace the repeated placeholder deck list with editable deck construction and validation.
- [ ] Add normal summon, tribute summon, set, field zones and battle positions.
- [ ] Implement battle calculations, LP changes, win/loss and deck-out.
- [ ] Add spell/trap activation, chains and a safe server-side effect registry.

**Status:** implementation is in place; source-contract and browser JavaScript checks pass. A .NET build/xUnit run has not been performed in this environment, so this milestone is not yet build-verified.


## v0.12 progress — battlefield and starter deck foundations

- [x] Add a live battlefield to the PC host browser page, driven by public WebSocket snapshots.
- [x] Render both player sides, LP, turn/phase, pile counts and all ten field slots per player.
- [x] Expose only public face-up card details; face-down cards render as hidden.
- [x] Add three selectable 20-card starter recipes using the original placeholder catalog.
- [x] Validate selected deck IDs server-side and shuffle selected recipes on the server.
- [ ] Add actual card placement/actions and battle resolution; current field slots are display foundations only.
- [ ] Add custom deck builder, collection browser and saved decks.
- [ ] Complete the native Godot PC battlefield; browser display is an interim functional presentation.


## v0.13 implementation status
- [x] Select a card in the private hand.
- [x] Normal Summon a Level 4-or-lower monster face-up in a chosen Monster Zone.
- [x] Set a Level 4-or-lower monster face-down in a chosen Monster Zone.
- [x] Set a Spell/Trap in a chosen Spell/Trap Zone.
- [x] Server validates active player, Main Phase, hand ownership, card kind, summon limit and zone occupancy.
- [ ] Tribute summons and higher-level monsters (engine has initial tribute validation, but no high-level starter card or complete player selection UI).
- [x] Activate the original Quick Recovery Spell after the turn it was set; resolve its 500 LP gain and send it to the Graveyard.
- [ ] Activate Traps in response windows and resolve their effects.
- [x] Enter Battle Phase, declare direct/monster attacks, calculate basic ATK/DEF damage, destroy monsters and update LP.
- [ ] Full battle timing, attack restrictions/edge cases and victory presentation.
- [x] Flip Summon and once-per-turn face-up battle-position changes; full position-change edge cases remain to be tested.


## v0.14 implementation notes
The server now supports basic Flip Summon, once-per-turn face-up position changes, entering Battle Phase/Main Phase 2, direct attacks, attacks against opposing monster zones, ATK/DEF comparison, basic battle damage/destruction, LP updates, Graveyard movement and activation of the sample Quick Recovery Spell after its set turn. The owner-only private snapshot includes references for their own field cards; public snapshots still omit internal instance IDs and face-down identities. The C# tests cover direct attacks and delayed Spell activation, but they have not been executed in this authoring environment because the .NET SDK is unavailable.


**v0.15 update:** the Godot host now owns room creation and the public duel display. The browser host page is retained only as a fallback. The host launcher starts the backend if needed and launches Godot. This milestone still needs the user's Windows Godot runtime check before it can be considered accepted.


## v0.17 presentation update
- [x] Add five original character-inspired arena/card-back themes: Pharaoh, Cyber Dragon, Red-Eyes, Toon World and Stardust.
- [x] Add local theme selection to Godot host and browser controller.
- [x] Add initial event-driven summon, battle-phase and LP-damage presentation effects.
- [ ] Synchronize selected theme across the host and both player controllers through room state.
- [ ] Add distinct attack, destruction, Spell/Trap activation and victory animations.
- [ ] Add richer card art and optional reduced-motion setting.
- [ ] Verify all five themes at actual Windows desktop and phone aspect ratios.


## v0.18 presentation correction
- Godot host presentation remains the familiar v0.16 battlefield.
- Browser controller owns per-device theme selection and rendering.
- Future: optionally allow each player to select theme in the pre-duel join flow; preserve per-device setting.
