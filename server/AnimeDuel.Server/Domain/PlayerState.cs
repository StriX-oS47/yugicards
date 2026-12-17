namespace AnimeDuel.Server.Domain;

public sealed class PlayerState(string id, string displayName)
{
    public string Id { get; } = id;
    public string DisplayName { get; set; } = displayName;
    public int LifePoints { get; set; } = 8000;

    // Canonical card-instance IDs. These collections are never serialized directly.
    public List<string> Deck { get; } = [];
    public List<string> Hand { get; } = [];
    public List<string> Graveyard { get; } = [];
    public List<string> Banished { get; } = [];
    public List<string> FusionDeck { get; } = [];
    public string?[] MonsterZones { get; } = new string?[5];
    public string?[] SpellTrapZones { get; } = new string?[5];
    public bool NormalSummonUsed { get; set; }
    public bool HasDrawnThisTurn { get; set; }
}
