using System.Text.Json;

namespace AnimeDuel.Server.Networking;

public sealed record ClientEnvelope(int Protocol, string Type, string? RequestId, JsonElement Payload);
public sealed record AuthenticatePayload(string Token);
public sealed record ActionPayload(string Action, string? CardInstanceId = null, int? ZoneIndex = null, string? TargetInstanceId = null, long? ExpectedStateVersion = null, int? TargetZoneIndex = null);

public static class JsonDefaults
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true
    };
}
