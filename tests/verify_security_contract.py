"""Lightweight source-contract checks; not a substitute for .NET integration tests."""
from pathlib import Path
ROOT = Path(__file__).resolve().parents[1]
match_state = (ROOT / "server/AnimeDuel.Server/Domain/MatchState.cs").read_text()
match_engine = (ROOT / "server/AnimeDuel.Server/Services/MatchEngine.cs").read_text()
room_service = (ROOT / "server/AnimeDuel.Server/Services/RoomService.cs").read_text()
program = (ROOT / "server/AnimeDuel.Server/Program.cs").read_text()
hub = (ROOT / "server/AnimeDuel.Server/Services/MatchHub.cs").read_text()
assert "enum TurnPhase" not in match_state
assert "public enum TurnPhase" in (ROOT / "server/AnimeDuel.Server/Domain/TurnPhase.cs").read_text()
public_projection = match_engine.split("public object GetPublicView", 1)[1].split("public object? GetPrivateView", 1)[0]
assert "hand =" not in public_projection and "deck =" not in public_projection
assert "p.Hand" not in public_projection.replace("handCount = p.Hand.Count", "")
assert "handCount = p.Hand.Count" in public_projection
assert "graveyardCount = p.Graveyard.Count" in public_projection
assert "banishedCount = p.Banished.Count" in public_projection
assert "PublicCard(match, instanceId)" in public_projection
assert "if (!faceUp)" in match_engine and "card.Name" in match_engine
assert "p.Graveyard.ToArray()" not in public_projection
assert "p.Banished.ToArray()" not in public_projection
assert "p.MonsterZones.ToArray()" not in public_projection
assert "p.SpellTrapZones.ToArray()" not in public_projection
private_projection = match_engine.split("public object? GetPrivateView", 1)[1].split("public ActionOutcome TryApplyAction", 1)[0]
assert "var hand = player.Hand.Select" in private_projection
assert "card.Name" in private_projection
assert "match.CardInstances[id]" in private_projection
assert "SHA256.HashData" in room_service and "RandomNumberGenerator.GetBytes(32)" in room_service
assert "TryRemove(hash, out var session)" in room_service and "NextSessionToken" in room_service
assert 'RequireRateLimiting("room-join")' in program
assert 'message.Type != "authenticate"' in program
assert 'message.Type == "hello"' not in program
assert "connection.Session.Role != ClientRole.Player" in program
assert "connection.Session.PlayerId" in hub and "GetPrivateView" in hub
print("PASS: source security contract checks")
assert "public void CleanupExpired()" in room_service
assert "AddHostedService<RoomCleanupService>()" in program
assert "ANIME_DUEL_BIND_ADDRESS" in program and "ANIME_DUEL_PORT" in program
assert (ROOT / "tests/AnimeDuel.Server.Tests/RoomServiceTests.cs").exists()
assert (ROOT / "tests/AnimeDuel.Server.Tests/MatchPrivacyTests.cs").exists()
