namespace AnimeDuel.Server.Domain;

public enum CardPosition { FaceUpAttack, FaceUpDefense, FaceDownDefense, FaceDownSpellTrap }

public sealed record CardInstance(
    string InstanceId,
    string DefinitionId,
    string OwnerPlayerId,
    string ControllerPlayerId,
    string Zone,
    int? ZoneIndex,
    CardPosition Position,
    int? SummonedOnTurn = null,
    int? SetOnTurn = null,
    int? PositionChangedOnTurn = null,
    bool HasAttackedThisTurn = false);
