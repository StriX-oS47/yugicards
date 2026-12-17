namespace AnimeDuel.Server.Domain;

public enum ClientRole { Player, Display }

// A temporary stat boost on a monster, removed at the end of the turn it expires on.
public sealed record StatMod(int Attack, int Defense, int UntilTurn);
// An attack is waiting for the defending player to activate a trap (or pass).
public sealed record PendingAttack(string AttackerInstanceId, int? TargetZone, string ResponderId);

public sealed class MatchState
{
    public string MatchId { get; init; } = Guid.NewGuid().ToString("N");
    public long StateVersion { get; set; }
    public string[] PlayerOrder { get; init; } = ["p1", "p2"];
    public int ActivePlayerIndex { get; set; }
    public TurnPhase Phase { get; set; } = TurnPhase.Draw;
    public int TurnNumber { get; set; } = 1;
    public bool DuelStarted { get; set; }
    public PendingAttack? Pending { get; set; }
    public Dictionary<string, StatMod> Mods { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, string> SelectedDecks { get; } = new() { ["p1"] = "balanced", ["p2"] = "balanced" };
    public Dictionary<string, CardDefinition> CardDefinitions { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, CardInstance> CardInstances { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, PlayerState> Players { get; init; } = new()
    {
        ["p1"] = new PlayerState("p1", "Player 1"),
        ["p2"] = new PlayerState("p2", "Player 2")
    };

    public string ActivePlayerId => PlayerOrder[ActivePlayerIndex];
}
