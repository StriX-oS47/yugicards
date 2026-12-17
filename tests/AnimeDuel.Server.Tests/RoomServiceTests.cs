using AnimeDuel.Server.Domain;
using AnimeDuel.Server.Services;
using Xunit;

namespace AnimeDuel.Server.Tests;

public sealed class RoomServiceTests
{
    [Fact]
    public void Room_AllowsTwoPlayers_AndRejectsThirdAndInvalidCode()
    {
        var rooms = CreateRooms(out _);
        var created = rooms.CreateRoom();

        Assert.Null(rooms.JoinRoom("NOT-A-REAL-CODE", "Intruder"));
        Assert.Equal("p1", rooms.JoinRoom(created.RoomCode, "Alice")?.PlayerId);
        Assert.Equal("p2", rooms.JoinRoom(created.RoomCode, "Bob")?.PlayerId);
        Assert.Null(rooms.JoinRoom(created.RoomCode, "Charlie"));
    }

    [Fact]
    public void Authentication_IsSingleUse_AndRotatesCredentialForReconnect()
    {
        var rooms = CreateRooms(out _);
        var created = rooms.CreateRoom();
        var joined = Assert.IsType<JoinRoomResult>(rooms.JoinRoom(created.RoomCode, "Alice"));

        var first = Assert.IsType<AuthenticatedSession>(rooms.Authenticate(joined.SessionToken));
        Assert.Null(rooms.Authenticate(joined.SessionToken));
        var reconnect = Assert.IsType<AuthenticatedSession>(rooms.Authenticate(first.NextSessionToken));
        Assert.Equal(first.Session.PlayerId, reconnect.Session.PlayerId);
        Assert.Null(rooms.Authenticate(first.NextSessionToken));
    }

    [Fact]
    public void ExpiredRoom_InvalidatesDisplayAndEveryPlayerCredential()
    {
        var rooms = CreateRooms(out var clock);
        var created = rooms.CreateRoom();
        var p1 = Assert.IsType<JoinRoomResult>(rooms.JoinRoom(created.RoomCode, "Alice"));
        var p2 = Assert.IsType<JoinRoomResult>(rooms.JoinRoom(created.RoomCode, "Bob"));

        clock.Advance(TimeSpan.FromMinutes(31));
        Assert.Null(rooms.Authenticate(created.DisplayToken));
        Assert.Null(rooms.Authenticate(p1.SessionToken));
        Assert.Null(rooms.Authenticate(p2.SessionToken));
        Assert.Null(rooms.JoinRoom(created.RoomCode, "Late"));
    }

    [Fact]
    public void SessionExpiresIndependentlyOfRoomLifetime()
    {
        var rooms = CreateRooms(out var clock);
        var created = rooms.CreateRoom();
        var player = Assert.IsType<JoinRoomResult>(rooms.JoinRoom(created.RoomCode, "Alice"));

        clock.Advance(TimeSpan.FromHours(12).Add(TimeSpan.FromSeconds(1)));
        Assert.Null(rooms.Authenticate(player.SessionToken));
    }

    private static RoomService CreateRooms(out FakeTimeProvider clock)
    {
        clock = new FakeTimeProvider();
        return new RoomService(new MatchEngine(), clock);
    }

    private sealed class FakeTimeProvider : TimeProvider
    {
        private DateTimeOffset _now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => _now;
        public void Advance(TimeSpan amount) => _now = _now.Add(amount);
    }
}
