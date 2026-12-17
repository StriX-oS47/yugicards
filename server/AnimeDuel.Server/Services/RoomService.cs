using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using AnimeDuel.Server.Domain;

namespace AnimeDuel.Server.Services;

public sealed class RoomService(MatchEngine matches, TimeProvider? timeProvider = null)
{
    private readonly TimeProvider _timeProvider = timeProvider ?? TimeProvider.System;
    private static readonly char[] CodeAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789".ToCharArray();
    private static readonly TimeSpan RoomLifetime = TimeSpan.FromMinutes(30);
    private static readonly TimeSpan SessionLifetime = TimeSpan.FromHours(12);
    private readonly ConcurrentDictionary<string, Room> _rooms = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, Session> _sessionsByHash = new(StringComparer.Ordinal);

    public CreatedRoom CreateRoom()
    {
        CleanupExpired();
        var match = matches.CreateMatch();
        string code;
        do { code = CreateCode(); } while (_rooms.ContainsKey(code));

        var displayToken = CreateToken();
        var displaySession = new Session(Hash(displayToken), match.MatchId, ClientRole.Display, null, _timeProvider.GetUtcNow().Add(SessionLifetime));
        var room = new Room(code, match.MatchId, _timeProvider.GetUtcNow().Add(RoomLifetime), displaySession);
        if (!_rooms.TryAdd(code, room)) throw new InvalidOperationException("Could not create room.");
        _sessionsByHash[displaySession.TokenHash] = displaySession;
        return new CreatedRoom(code, match.MatchId, displayToken, room.ExpiresAt);
    }

    public JoinRoomResult? JoinRoom(string code, string? displayName)
    {
        CleanupExpired();
        if (string.IsNullOrWhiteSpace(code) || !_rooms.TryGetValue(code.Trim(), out var room)) return null;
        lock (room)
        {
            if (room.ExpiresAt <= _timeProvider.GetUtcNow() || room.PlayerCount >= 2) return null;
            var playerId = room.PlayerCount == 0 ? "p1" : "p2";
            var token = CreateToken();
            var session = new Session(Hash(token), room.MatchId, ClientRole.Player, playerId, _timeProvider.GetUtcNow().Add(SessionLifetime));
            room.PlayerCount++;
            _sessionsByHash[session.TokenHash] = session;
            return new JoinRoomResult(room.MatchId, playerId, displayName?.Trim() is { Length: > 0 } name ? name[..Math.Min(name.Length, 24)] : playerId == "p1" ? "Player 1" : "Player 2", token, session.ExpiresAt);
        }
    }

    public AuthenticatedSession? Authenticate(string token)
    {
        CleanupExpired();
        if (string.IsNullOrWhiteSpace(token) || token.Length > 256) return null;
        var hash = Hash(token);
        // A credential can authenticate exactly one WebSocket connection. Successful
        // authentication immediately rotates it, so reconnect uses the newly issued token.
        if (!_sessionsByHash.TryRemove(hash, out var session)) return null;
        if (session.ExpiresAt <= _timeProvider.GetUtcNow()) return null;
        if (!CryptographicOperations.FixedTimeEquals(Convert.FromHexString(hash), Convert.FromHexString(session.TokenHash))) return null;

        var nextToken = CreateToken();
        var nextSession = session with { TokenHash = Hash(nextToken) };
        _sessionsByHash[nextSession.TokenHash] = nextSession;
        return new AuthenticatedSession(nextSession, nextToken);
    }

    public void CleanupExpired()
    {
        var now = _timeProvider.GetUtcNow();
        foreach (var pair in _rooms)
        {
            if (pair.Value.ExpiresAt <= now && _rooms.TryRemove(pair.Key, out var expired))
            {
                // Room expiry invalidates every credential for that match, not only
                // the display credential. Otherwise old phone tokens could reconnect.
                foreach (var session in _sessionsByHash.Where(x => x.Value.MatchId == expired.MatchId).ToArray())
                    _sessionsByHash.TryRemove(session.Key, out _);
            }
        }
        foreach (var pair in _sessionsByHash)
            if (pair.Value.ExpiresAt <= now) _sessionsByHash.TryRemove(pair.Key, out _);
    }

    private static string CreateCode()
    {
        Span<byte> bytes = stackalloc byte[6];
        RandomNumberGenerator.Fill(bytes);
        return new string(bytes.ToArray().Select(b => CodeAlphabet[b % CodeAlphabet.Length]).ToArray());
    }

    private static string CreateToken() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    private static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    private sealed class Room(string code, string matchId, DateTimeOffset expiresAt, Session displaySession)
    {
        public string Code { get; } = code;
        public string MatchId { get; } = matchId;
        public DateTimeOffset ExpiresAt { get; } = expiresAt;
        public Session DisplaySession { get; } = displaySession;
        public int PlayerCount { get; set; }
    }
}

public sealed record Session(string TokenHash, string MatchId, ClientRole Role, string? PlayerId, DateTimeOffset ExpiresAt);
public sealed record AuthenticatedSession(Session Session, string NextSessionToken);
public sealed record CreatedRoom(string RoomCode, string MatchId, string DisplayToken, DateTimeOffset ExpiresAt);
public sealed record JoinRoomResult(string MatchId, string PlayerId, string DisplayName, string SessionToken, DateTimeOffset ExpiresAt);
public sealed record JoinRoomRequest(string? DisplayName = null, string? DeckId = null);
