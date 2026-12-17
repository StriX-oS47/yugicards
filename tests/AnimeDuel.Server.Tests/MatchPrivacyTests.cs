using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using AnimeDuel.Server.Domain;
using AnimeDuel.Server.Services;
using Xunit;

namespace AnimeDuel.Server.Tests;

public sealed class MatchPrivacyTests
{
    [Fact]
    public void PublicSnapshot_ContainsNoHiddenInstanceIdentifiers()
    {
        var engine = new MatchEngine();
        var match = engine.CreateMatch();
        match.Players["p1"].Hand.Add("p1-secret-card");
        match.Players["p2"].Hand.Add("p2-secret-card");
        match.Players["p1"].MonsterZones[0] = "p1-hidden-zone-id";
        match.Players["p2"].SpellTrapZones[2] = "p2-hidden-zone-id";
        match.Players["p1"].Graveyard.Add("p1-graveyard-id");

        var json = JsonSerializer.Serialize(engine.GetPublicView(match.MatchId));

        Assert.DoesNotContain("p1-secret-card", json);
        Assert.DoesNotContain("p2-secret-card", json);
        Assert.DoesNotContain("p1-hidden-zone-id", json);
        Assert.DoesNotContain("p2-hidden-zone-id", json);
        Assert.DoesNotContain("p1-graveyard-id", json);
        Assert.Contains("handCount", json);
        Assert.Contains("occupied", json);
    }

    [Fact]
    public async Task Hub_SendsPrivateHandOnlyToOwningPlayer_NotOtherPlayerOrDisplay()
    {
        var engine = new MatchEngine();
        var match = engine.CreateMatch();
        var definition = new CardDefinition("test", "Private Test Card", CardKind.Monster, 4, 1000, 1000, "LIGHT", "Warrior", null, "test");
        match.CardDefinitions[definition.Id] = definition;
        match.CardInstances["ONLY-P1-HAND"] = new CardInstance("ONLY-P1-HAND", "test", "p1", "p1", "hand", null, CardPosition.FaceDownDefense);
        match.CardInstances["ONLY-P2-HAND"] = new CardInstance("ONLY-P2-HAND", "test", "p2", "p2", "hand", null, CardPosition.FaceDownDefense);
        match.Players["p1"].Hand.Add("ONLY-P1-HAND");
        match.Players["p2"].Hand.Add("ONLY-P2-HAND");
        var hub = new MatchHub(engine);
        var p1Socket = new RecordingWebSocket();
        var p2Socket = new RecordingWebSocket();
        var displaySocket = new RecordingWebSocket();
        var p1 = hub.Register(p1Socket, new Session("", match.MatchId, ClientRole.Player, "p1", DateTimeOffset.UtcNow.AddHours(1)));
        var p2 = hub.Register(p2Socket, new Session("", match.MatchId, ClientRole.Player, "p2", DateTimeOffset.UtcNow.AddHours(1)));
        var display = hub.Register(displaySocket, new Session("", match.MatchId, ClientRole.Display, null, DateTimeOffset.UtcNow.AddHours(1)));

        await hub.SendSnapshotAsync(p1, CancellationToken.None);
        await hub.SendSnapshotAsync(p2, CancellationToken.None);
        await hub.SendSnapshotAsync(display, CancellationToken.None);

        Assert.Contains("ONLY-P1-HAND", p1Socket.Text);
        Assert.DoesNotContain("ONLY-P2-HAND", p1Socket.Text);
        Assert.Contains("ONLY-P2-HAND", p2Socket.Text);
        Assert.DoesNotContain("ONLY-P1-HAND", p2Socket.Text);
        Assert.DoesNotContain("ONLY-P1-HAND", displaySocket.Text);
        Assert.DoesNotContain("ONLY-P2-HAND", displaySocket.Text);
    }

    private sealed class RecordingWebSocket : WebSocket
    {
        private readonly MemoryStream _sent = new();
        public string Text => Encoding.UTF8.GetString(_sent.ToArray());
        public override WebSocketCloseStatus? CloseStatus => null;
        public override string? CloseStatusDescription => null;
        private WebSocketState _state = WebSocketState.Open;
        public override WebSocketState State => _state;
        public override string? SubProtocol => null;
        public override void Abort() => _state = WebSocketState.Aborted;
        public override Task CloseAsync(WebSocketCloseStatus closeStatus, string? statusDescription, CancellationToken cancellationToken)
        { _state = WebSocketState.Closed; return Task.CompletedTask; }
        public override Task CloseOutputAsync(WebSocketCloseStatus closeStatus, string? statusDescription, CancellationToken cancellationToken)
        { _state = WebSocketState.Closed; return Task.CompletedTask; }
        public override void Dispose() => _sent.Dispose();
        public override Task<WebSocketReceiveResult> ReceiveAsync(ArraySegment<byte> buffer, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
        public override Task SendAsync(ArraySegment<byte> buffer, WebSocketMessageType messageType, bool endOfMessage, CancellationToken cancellationToken)
        { _sent.Write(buffer.Array!, buffer.Offset, buffer.Count); return Task.CompletedTask; }
    }
}
