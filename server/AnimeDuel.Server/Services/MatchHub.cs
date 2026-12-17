using System.Collections.Concurrent;
using System.Net.WebSockets;
using AnimeDuel.Server.Networking;

namespace AnimeDuel.Server.Services;

public sealed class MatchHub(MatchEngine matches)
{
    private readonly ConcurrentDictionary<Guid, ClientConnection> _connections = new();

    public ClientConnection Register(WebSocket socket, Session session)
    {
        var connection = new ClientConnection(socket, session);
        _connections[connection.Id] = connection;
        return connection;
    }

    public void Unregister(ClientConnection connection) => _connections.TryRemove(connection.Id, out _);

    public async Task SendSnapshotAsync(ClientConnection connection, CancellationToken cancellationToken)
    {
        await SendAsync(connection, new { type = "public_state", payload = matches.GetPublicView(connection.Session.MatchId) }, cancellationToken);
        if (connection.Session.Role == AnimeDuel.Server.Domain.ClientRole.Player && connection.Session.PlayerId is not null)
        {
            var privateView = matches.GetPrivateView(connection.Session.MatchId, connection.Session.PlayerId);
            if (privateView is not null)
                await SendAsync(connection, new { type = "private_state", payload = privateView }, cancellationToken);
        }
    }

    public async Task BroadcastSnapshotAsync(string matchId, CancellationToken cancellationToken)
    {
        foreach (var connection in _connections.Values.Where(c => c.Session.MatchId == matchId))
            await SendSnapshotAsync(connection, cancellationToken);
    }

    public async Task SendAsync(ClientConnection connection, object message, CancellationToken cancellationToken)
    {
        if (connection.Socket.State != WebSocketState.Open) return;
        await connection.SendLock.WaitAsync(cancellationToken);
        try
        {
            if (connection.Socket.State == WebSocketState.Open)
                await SocketMessages.SendAsync(connection.Socket, message, cancellationToken);
        }
        catch (WebSocketException) { }
        finally { connection.SendLock.Release(); }
    }
}

public sealed class ClientConnection(WebSocket socket, Session session)
{
    public Guid Id { get; } = Guid.NewGuid();
    public WebSocket Socket { get; } = socket;
    public Session Session { get; } = session;
    public SemaphoreSlim SendLock { get; } = new(1, 1);
}
