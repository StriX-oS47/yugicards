# Multiplayer architecture

## Topology

The PC hosts the authoritative ASP.NET Core server and the PC display client. Phones connect over the same Wi-Fi using the browser controller served by the same server.

```text
Phone A ─┐
         ├── WebSocket ── Authoritative Match Server ── Public View ── PC Display
Phone B ─┘                         │
                                  ├── Private View A → Phone A only
                                  └── Private View B → Phone B only
```

## Components

- Godot PC client: public battlefield, LP, turn state, animations, reactions and spectator rendering.
- Browser phone controller (`wwwroot/join.html`, `controller.js`): private hand, action controls, prompts, theme choice.
- ASP.NET Core server: room pairing, sessions, match state, turn engine, effect resolution, timers and event log.
- Content database: card definitions and effect IDs. Artwork/audio are local optional assets, not included here.

## Room and session flow

1. PC calls `POST /api/rooms`; server returns a six-character room code and a separate display token.
2. Each of the first two phones joins through `POST /api/rooms/{code}/join`; server assigns p1/p2 and returns a random player session token.
3. All clients authenticate to `/ws` using their token. Role, player ID and match ID come from the server's token record, never from client claims.
4. Display gets only public snapshots. Each phone gets public state plus only its own private hand.
5. Reconnecting with a still-valid session token re-authenticates and receives a fresh filtered snapshot.

## Authoritative state

Server stores deck order, both hands, card instances/zones, LP, turn state, summon/set counters, chain stack, timers and result. Clients submit intents, never calculated outcomes. See `docs/ROADMAP.md` for what is still unimplemented.

## State projections

- PublicMatchView: field state, LP, turn, public graveyard/banished cards and opponent hand counts.
- PlayerPrivateView: that player's hand and private counts/prompts.
- Display/spectator sessions receive public state only.

Never serialize canonical `MatchState` directly. The public/private projection methods are separate and run server-side.
