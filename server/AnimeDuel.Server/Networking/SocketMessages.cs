using System.Net.WebSockets;
using System.Text;
using System.Text.Json;

namespace AnimeDuel.Server.Networking;

public static class SocketMessages
{
    public static async Task SendAsync(WebSocket socket, object message, CancellationToken cancellationToken)
    {
        var bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(message, JsonDefaults.Options));
        await socket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, cancellationToken);
    }
}
