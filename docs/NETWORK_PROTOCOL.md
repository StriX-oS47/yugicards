# WebSocket and room protocol (v2)

The PC runs the ASP.NET Core server on the local network. Defaults are `0.0.0.0:8080`; set `ANIME_DUEL_BIND_ADDRESS=127.0.0.1` to restrict access to the PC, or set `ANIME_DUEL_PORT` to choose another port. Do not expose the unauthenticated room-creation endpoint to the public internet. During development:
`http://<PC-LAN-IP>:8080` for room setup and `ws://<PC-LAN-IP>:8080/ws` for clients.

## 1. Create a room from the PC

`POST /api/rooms` with an empty JSON body (or no body) returns:

```json
{
  "roomCode": "7KQ2DM",
  "matchId": "server-generated-id",
  "displayToken": "high-entropy-secret",
  "expiresAt": "..."
}
```

Keep `displayToken` private and configure it only in the PC display client. The room code and all credentials for that match expire after 30 minutes. The join endpoint is rate-limited per source IP.

## 2. Join from each phone

`POST /api/rooms/{roomCode}/join` with `{ "displayName": "Player 1" }` returns a seat and a high-entropy `sessionToken`. The first phone receives `p1`, the second `p2`; a third join is rejected. The initial token expires after 12 hours and can authenticate one WebSocket connection only. The room code is a pairing code, not an authenticated player identity.

## 3. Authenticate the WebSocket

The first WebSocket message must be:

```json
{ "protocol": 2, "type": "authenticate", "payload": { "token": "..." } }
```

The server derives role, player ID and match ID from the token. Clients cannot claim to be a player or choose another player's ID. Authentication consumes the submitted token and returns a fresh `nextSessionToken` in `welcome`; the client must retain that token for its next reconnect. Each token authenticates only one connection. A display session receives public snapshots only; a player session receives the public snapshot plus that player's private snapshot. Public zone slots currently expose occupancy only and public piles expose counts only. This intentionally conservative projection prevents internal card-instance IDs from revealing face-down identities. A later visibility registry will add details for face-up cards only.

## 4. Client messages after authentication

- `request_state` — request a fresh role-filtered snapshot after reconnect.
- `ping` — health check; server responds with `pong`.
- `action` — submit an action intent. Only authenticated players may submit actions.

Example:

```json
{
  "protocol": 2,
  "type": "action",
  "requestId": "req-42",
  "payload": {
    "action": "end_turn",
    "expectedStateVersion": 17
  }
}
```

The server checks authenticated player, active turn and optional expected state version. Unsupported actions are rejected; the server never trusts client-provided LP, damage, ATK/DEF or claimed effects.

## 5. Server messages

- `welcome` — authenticated role, player ID (if a player), match ID and token expiry.
- `public_state` — public battlefield projection; no hand identities or deck order.
- `private_state` — only the authenticated player's hand and private counts.
- `action_result` — accepted/rejected with reason and state version.
- `pong` / `error` — connection and protocol feedback.

Every accepted transition increments `stateVersion` and broadcasts fresh snapshots. The display and spectators never receive private hand contents. Canonical `MatchState` is never serialized directly.

## Reconnection

Reconnect using the latest unexpired `nextSessionToken` received in `welcome`, then await a fresh role-filtered snapshot. Tokens are single-use and rotate at every successful authentication. If a connection drops before the client receives `welcome`, the token may already have been consumed and the room must be re-paired. A session token is a bearer secret: do not put it in screenshots, public logs, or shared URLs. For public deployment, add TLS, persistent session revocation, stronger abuse controls and a deliberate token-rotation/recovery flow.

Protocol version 2 replaces the prototype's insecure `hello` message, where a client could claim its own role and player ID.
