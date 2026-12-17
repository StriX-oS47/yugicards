# Security and privacy requirements

Implemented in the current local prototype:

- The server issues a random room code and independent 256-bit display/player bearer tokens.
- Room codes expire after 30 minutes; session credentials expire after 12 hours. Each credential authenticates one WebSocket connection and is rotated on successful authentication.
- The first two successful joins receive p1 and p2; later joins are rejected.
- Join requests are rate-limited to 10 attempts per minute per source IP.
- WebSocket role, player ID and match ID are derived from the server-side token record. Clients cannot self-assign a role or player ID.
- Public state is an explicit projection. It contains hand counts, never hand IDs or deck order.
- Private state is sent only to the authenticated player whose ID matches the projection request.
- Actions are accepted only from authenticated player sessions, and optional `expectedStateVersion` rejects stale commands.
- WebSocket messages are text-only and capped at 64 KiB.

Still required before internet/public deployment:

- TLS/WSS, persistent session revocation and a recovery flow for a lost one-time reconnect token.
- Durable match storage, reconnect tests and stronger distributed rate limiting.
- Full server-side validation for summons, sets, attacks, chains, card effects, LP and match completion.
- Audit logging designed not to expose private card identities.

Never serialize canonical `MatchState` directly. PC display and spectators receive public projection only. Each phone receives its own hand and private prompts only. Do not trust client-provided LP, damage, ATK/DEF calculations or card effects.
