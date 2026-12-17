using System.Net.WebSockets;
using System.Net.NetworkInformation;
using System.Text;
using System.Text.Json;
using System.Threading.RateLimiting;
using AnimeDuel.Server.Domain;
using AnimeDuel.Server.Networking;
using AnimeDuel.Server.Services;

var builder = WebApplication.CreateBuilder(args);
var bindAddress = builder.Configuration["ANIME_DUEL_BIND_ADDRESS"] ?? "0.0.0.0";
var port = builder.Configuration.GetValue<int?>("ANIME_DUEL_PORT") ?? 8080;
builder.WebHost.UseUrls($"http://{bindAddress}:{port}");
builder.Services.AddSingleton(sp => CardCatalog.Load(Path.Combine(AppContext.BaseDirectory, "data", "cards", "starter_cards.json")));
builder.Services.AddSingleton<MatchEngine>();
builder.Services.AddSingleton<RoomService>();
builder.Services.AddHostedService<RoomCleanupService>();
builder.Services.AddSingleton<MatchHub>();
builder.Services.AddRateLimiter(options => options.AddPolicy("room-join", httpContext =>
    RateLimitPartition.GetFixedWindowLimiter(
        httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 10,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
            AutoReplenishment = true
        })));

var app = builder.Build();
app.UseWebSockets(new WebSocketOptions { KeepAliveInterval = TimeSpan.FromSeconds(30) });
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseRateLimiter();

app.MapGet("/health", () => Results.Ok(new { status = "ok", service = "anime-duel-server", protocol = 2 }));
app.MapGet("/api/network", () =>
{
    var addresses = NetworkInterface.GetAllNetworkInterfaces()
        .Where(n => n.OperationalStatus == OperationalStatus.Up && (n.NetworkInterfaceType == NetworkInterfaceType.Ethernet || n.NetworkInterfaceType == NetworkInterfaceType.Wireless80211))
        .SelectMany(n => n.GetIPProperties().UnicastAddresses
            .Where(a => a.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork && !System.Net.IPAddress.IsLoopback(a.Address))
            .Select(a => new { Address = a.Address.ToString(), HasGateway = n.GetIPProperties().GatewayAddresses.Any(g => g.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork) }))
        .OrderByDescending(a => a.HasGateway)
        .Select(a => a.Address)
        .Distinct()
        .ToArray();
    return Results.Ok(new { lanAddresses = addresses });
});
app.MapGet("/api/decks", (CardCatalog catalog) => Results.Ok(catalog.DeckChoices().Select(d => new { id = d.Id, name = d.Name, blurb = d.Blurb, size = d.Size })));
app.MapPost("/api/rooms", (RoomService rooms) => Results.Ok(rooms.CreateRoom()));
app.MapPost("/api/rooms/{code}/join", async (string code, JoinRoomRequest request, CardCatalog catalog, RoomService rooms, MatchEngine matches, MatchHub hub, CancellationToken cancellationToken) =>
{
    if (!catalog.IsValidDeck(request.DeckId))
        return (IResult)Results.BadRequest(new { error = "unknown_deck" });
    var joined = rooms.JoinRoom(code, request.DisplayName);
    if (joined is null) return (IResult)Results.NotFound(new { error = "room_unavailable" });
    matches.SetDisplayName(joined.MatchId, joined.PlayerId, joined.DisplayName);
    matches.SetDeckSelection(joined.MatchId, joined.PlayerId, request.DeckId ?? "balanced");
    if (joined.PlayerId == "p2") matches.StartDuel(joined.MatchId);
    await hub.BroadcastSnapshotAsync(joined.MatchId, cancellationToken);
    return Results.Ok(joined);
}).RequireRateLimiting("room-join");

app.Map("/ws", async (HttpContext context, RoomService rooms, MatchEngine matches, MatchHub hub) =>
{
    if (!context.WebSockets.IsWebSocketRequest)
    {
        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        return;
    }

    using var socket = await context.WebSockets.AcceptWebSocketAsync();
    ClientConnection? connection = null;
    var buffer = new byte[8192];
    try
    {
        while (socket.State == WebSocketState.Open && !context.RequestAborted.IsCancellationRequested)
        {
            using var stream = new MemoryStream();
            WebSocketReceiveResult result;
            do
            {
                result = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), context.RequestAborted);
                if (result.MessageType == WebSocketMessageType.Close)
                {
                    if (socket.State == WebSocketState.CloseReceived)
                        await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Goodbye", CancellationToken.None);
                    return;
                }
                if (result.MessageType != WebSocketMessageType.Text || stream.Length + result.Count > 65536)
                {
                    await socket.CloseAsync(WebSocketCloseStatus.PolicyViolation, "Invalid or oversized message", CancellationToken.None);
                    return;
                }
                stream.Write(buffer, 0, result.Count);
            } while (!result.EndOfMessage);

            ClientEnvelope? message;
            try
            {
                message = JsonSerializer.Deserialize<ClientEnvelope>(Encoding.UTF8.GetString(stream.ToArray()), JsonDefaults.Options);
            }
            catch (JsonException)
            {
                await SendError(socket, "invalid_json", context.RequestAborted);
                continue;
            }

            if (message is null || message.Protocol != 2)
            {
                await SendError(socket, "unsupported_protocol", context.RequestAborted);
                continue;
            }

            if (connection is null)
            {
                if (message.Type != "authenticate")
                {
                    await SendError(socket, "authentication_required", context.RequestAborted);
                    continue;
                }
                AuthenticatePayload? auth;
                try { auth = message.Payload.Deserialize<AuthenticatePayload>(JsonDefaults.Options); }
                catch (JsonException) { auth = null; }
                var authenticated = auth is null ? null : rooms.Authenticate(auth.Token);
                if (authenticated is null)
                {
                    await SendError(socket, "invalid_or_expired_token", context.RequestAborted);
                    await socket.CloseAsync(WebSocketCloseStatus.PolicyViolation, "Authentication failed", CancellationToken.None);
                    return;
                }
                var session = authenticated.Session;
                connection = hub.Register(socket, session);
                await hub.SendAsync(connection, new
                {
                    type = "welcome",
                    payload = new
                    {
                        protocol = 2,
                        role = session.Role.ToString().ToLowerInvariant(),
                        playerId = session.PlayerId,
                        matchId = session.MatchId,
                        expiresAt = session.ExpiresAt,
                        nextSessionToken = authenticated.NextSessionToken
                    }
                }, context.RequestAborted);
                await hub.SendSnapshotAsync(connection, context.RequestAborted);
                continue;
            }

            switch (message.Type)
            {
                case "request_state":
                    await hub.SendSnapshotAsync(connection, context.RequestAborted);
                    break;
                case "ping":
                    await hub.SendAsync(connection, new { type = "pong", requestId = message.RequestId, payload = new { serverTime = DateTimeOffset.UtcNow } }, context.RequestAborted);
                    break;
                case "action":
                    if (connection.Session.Role != ClientRole.Player || connection.Session.PlayerId is null)
                    {
                        await hub.SendAsync(connection, new { type = "action_result", requestId = message.RequestId, payload = new { accepted = false, reason = "player_role_required" } }, context.RequestAborted);
                        break;
                    }
                    ActionPayload? action;
                    try { action = message.Payload.Deserialize<ActionPayload>(JsonDefaults.Options); }
                    catch (JsonException) { action = null; }
                    var outcome = matches.TryApplyAction(connection.Session.MatchId, connection.Session.PlayerId, action);
                    await hub.SendAsync(connection, new { type = "action_result", requestId = message.RequestId, payload = outcome }, context.RequestAborted);
                    if (outcome.Accepted)
                        await hub.BroadcastSnapshotAsync(connection.Session.MatchId, context.RequestAborted);
                    break;
                default:
                    await hub.SendAsync(connection, new { type = "error", payload = new { code = "unknown_message_type" } }, context.RequestAborted);
                    break;
            }
        }
    }
    catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested) { }
    catch (WebSocketException) { }
    finally
    {
        if (connection is not null) hub.Unregister(connection);
    }
});

app.Run();

static Task SendError(WebSocket socket, string code, CancellationToken cancellationToken) =>
    SocketMessages.SendAsync(socket, new { type = "error", payload = new { code } }, cancellationToken);
