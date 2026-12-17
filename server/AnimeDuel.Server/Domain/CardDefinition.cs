namespace AnimeDuel.Server.Domain;

public enum CardKind { Monster, Spell, Trap }

public sealed record CardDefinition(
    string Id,
    string Name,
    CardKind Kind,
    int? Level,
    int? Attack,
    int? Defense,
    string? Attribute,
    string? MonsterType,
    string? EffectId,
    string Description,
    string[]? FusionMaterials = null);
