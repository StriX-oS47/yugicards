using AnimeDuel.Server.Domain;
using AnimeDuel.Server.Networking;
using AnimeDuel.Server.Services;
using Xunit;

namespace AnimeDuel.Server.Tests;

public sealed class MatchEngineTests
{
    private static CardCatalog CreateCatalog() => CardCatalog.Load(Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "data", "cards", "starter_cards.json")));

    [Fact]
    public void StartingDuel_DealsFivePrivateCardsPerPlayer_AndEndTurnDrawsForNextPlayer()
    {
        var engine = new MatchEngine(CreateCatalog());
        var match = engine.CreateMatch();
        engine.StartDuel(match.MatchId);

        Assert.True(match.DuelStarted);
        Assert.Equal(TurnPhase.Main1, match.Phase);
        Assert.Equal(5, match.Players["p1"].Hand.Count);
        Assert.Equal(5, match.Players["p2"].Hand.Count);
        Assert.Equal(15, match.Players["p1"].Deck.Count);
        Assert.Equal(15, match.Players["p2"].Deck.Count);

        var result = engine.TryApplyAction(match.MatchId, "p1", new ActionPayload("end_turn", ExpectedStateVersion: match.StateVersion));
        Assert.True(result.Accepted);
        Assert.Equal(6, match.Players["p2"].Hand.Count);
        Assert.Equal(14, match.Players["p2"].Deck.Count);
    }

    [Fact]
    public void PlayersCanChooseDifferentStarterDeckRecipesBeforeDuelStarts()
    {
        var engine = new MatchEngine(CreateCatalog());
        var match = engine.CreateMatch();
        engine.SetDeckSelection(match.MatchId, "p1", "monsters");
        engine.SetDeckSelection(match.MatchId, "p2", "control");
        engine.StartDuel(match.MatchId);

        Assert.Equal(20, match.Players["p1"].Deck.Count + match.Players["p1"].Hand.Count);
        Assert.Equal(20, match.Players["p2"].Deck.Count + match.Players["p2"].Hand.Count);
        Assert.Equal(16, match.CardInstances.Values.Count(c => c.OwnerPlayerId == "p1" && c.DefinitionId == "monster_training_swordsman"));
        Assert.Equal(8, match.CardInstances.Values.Count(c => c.OwnerPlayerId == "p2" && c.DefinitionId == "monster_training_swordsman"));
    }

    [Fact]
    public void OnlyActivePlayerCanEndTurn_AndStateVersionPreventsStaleActions()
    {
        var engine = new MatchEngine(CreateCatalog());
        var match = engine.CreateMatch();
        engine.StartDuel(match.MatchId);

        var wrongPlayer = engine.TryApplyAction(match.MatchId, "p2", new ActionPayload("end_turn"));
        Assert.False(wrongPlayer.Accepted);
        Assert.Equal("not_your_turn", wrongPlayer.Reason);

        var stale = engine.TryApplyAction(match.MatchId, "p1", new ActionPayload("end_turn", ExpectedStateVersion: 99));
        Assert.False(stale.Accepted);
        Assert.Equal("stale_state", stale.Reason);

        var accepted = engine.TryApplyAction(match.MatchId, "p1", new ActionPayload("end_turn", ExpectedStateVersion: 1));
        Assert.True(accepted.Accepted);
        Assert.Equal("p2", match.ActivePlayerId);
        Assert.Equal(2, match.TurnNumber);
        Assert.Equal(6, match.Players["p2"].Hand.Count);
        Assert.Equal(14, match.Players["p2"].Deck.Count);
        Assert.Equal(2, accepted.StateVersion);
    }

    [Fact]
    public void ActivePlayerCanSummonLevelFourMonsterFromHandIntoChosenZone()
    {
        var engine = new MatchEngine(CreateCatalog());
        var match = engine.CreateMatch();
        engine.SetDeckSelection(match.MatchId, "p1", "monsters");
        engine.StartDuel(match.MatchId);
        var cardId = match.Players["p1"].Hand.First(id => match.CardDefinitions[match.CardInstances[id].DefinitionId].Kind == CardKind.Monster);
        var result = engine.TryApplyAction(match.MatchId, "p1", new ActionPayload("summon", cardId, 2, ExpectedStateVersion: match.StateVersion));
        Assert.True(result.Accepted);
        Assert.Equal(cardId, match.Players["p1"].MonsterZones[2]);
        Assert.DoesNotContain(cardId, match.Players["p1"].Hand);
        Assert.Equal(CardPosition.FaceUpAttack, match.CardInstances[cardId].Position);
        Assert.True(match.Players["p1"].NormalSummonUsed);
    }

    [Fact]
    public void SummonRejectsOccupiedZoneAndNonActivePlayer()
    {
        var engine = new MatchEngine(CreateCatalog());
        var match = engine.CreateMatch();
        engine.SetDeckSelection(match.MatchId, "p1", "monsters");
        engine.StartDuel(match.MatchId);
        var cardId = match.Players["p1"].Hand[0];
        match.Players["p1"].MonsterZones[0] = "already_here";
        var occupied = engine.TryApplyAction(match.MatchId, "p1", new ActionPayload("summon", cardId, 0));
        Assert.False(occupied.Accepted);
        Assert.Equal("zone_occupied", occupied.Reason);
        var other = engine.TryApplyAction(match.MatchId, "p2", new ActionPayload("summon", match.Players["p2"].Hand[0], 0));
        Assert.False(other.Accepted);
        Assert.Equal("not_your_turn", other.Reason);
    }


    [Fact]
    public void PlayerCanEnterBattleAndDirectAttackAfterSummonTurn()
    {
        var engine = new MatchEngine(CreateCatalog());
        var match = engine.CreateMatch();
        engine.SetDeckSelection(match.MatchId, "p1", "monsters");
        engine.StartDuel(match.MatchId);
        var monster = match.Players["p1"].Hand.First(id => match.CardDefinitions[match.CardInstances[id].DefinitionId].Kind == CardKind.Monster);
        Assert.True(engine.TryApplyAction(match.MatchId, "p1", new ActionPayload("summon", monster, 0)).Accepted);
        Assert.True(engine.TryApplyAction(match.MatchId, "p1", new ActionPayload("end_turn")).Accepted);
        Assert.True(engine.TryApplyAction(match.MatchId, "p2", new ActionPayload("end_turn")).Accepted);
        Assert.True(engine.TryApplyAction(match.MatchId, "p1", new ActionPayload("enter_battle_phase")).Accepted);
        var attack = engine.TryApplyAction(match.MatchId, "p1", new ActionPayload("attack", monster));
        Assert.True(attack.Accepted);
        Assert.Equal(6400, match.Players["p2"].LifePoints);
        Assert.True(match.CardInstances[monster].HasAttackedThisTurn);
    }

    [Fact]
    public void SetSpellCannotActivateSameTurnButResolvesAndGoesToGraveyardLater()
    {
        var engine = new MatchEngine(CreateCatalog());
        var match = engine.CreateMatch();
        engine.StartDuel(match.MatchId);
        var spell = match.Players["p1"].Deck.First(id => match.CardDefinitions[match.CardInstances[id].DefinitionId].Kind == CardKind.Spell);
        match.Players["p1"].Deck.Remove(spell);
        match.Players["p1"].Hand.Add(spell);
        match.CardInstances[spell] = match.CardInstances[spell] with { Zone = "hand", ZoneIndex = null };
        Assert.True(engine.TryApplyAction(match.MatchId, "p1", new ActionPayload("set_spell_trap", spell, 0)).Accepted);
        var early = engine.TryApplyAction(match.MatchId, "p1", new ActionPayload("activate_spell", spell));
        Assert.False(early.Accepted);
        Assert.Equal("cannot_activate_spell_same_turn_it_was_set", early.Reason);
        Assert.True(engine.TryApplyAction(match.MatchId, "p1", new ActionPayload("end_turn")).Accepted);
        Assert.True(engine.TryApplyAction(match.MatchId, "p2", new ActionPayload("end_turn")).Accepted);
        var activate = engine.TryApplyAction(match.MatchId, "p1", new ActionPayload("activate_spell", spell));
        Assert.True(activate.Accepted);
        Assert.Equal(8500, match.Players["p1"].LifePoints);
        Assert.Contains(spell, match.Players["p1"].Graveyard);
    }


    [Fact]
    public void EqualAttackMonstersDestroyEachOtherInBattle()
    {
        var engine = new MatchEngine(CreateCatalog());
        var match = engine.CreateMatch();
        engine.SetDeckSelection(match.MatchId, "p1", "monsters");
        engine.SetDeckSelection(match.MatchId, "p2", "monsters");
        engine.StartDuel(match.MatchId);
        var p1Monster = match.Players["p1"].Hand.First(id => match.CardDefinitions[match.CardInstances[id].DefinitionId].Kind == CardKind.Monster);
        Assert.True(engine.TryApplyAction(match.MatchId, "p1", new ActionPayload("summon", p1Monster, 0)).Accepted);
        Assert.True(engine.TryApplyAction(match.MatchId, "p1", new ActionPayload("end_turn")).Accepted);
        var p2Monster = match.Players["p2"].Hand.First(id => match.CardDefinitions[match.CardInstances[id].DefinitionId].Kind == CardKind.Monster);
        Assert.True(engine.TryApplyAction(match.MatchId, "p2", new ActionPayload("summon", p2Monster, 0)).Accepted);
        Assert.True(engine.TryApplyAction(match.MatchId, "p2", new ActionPayload("end_turn")).Accepted);
        Assert.True(engine.TryApplyAction(match.MatchId, "p1", new ActionPayload("enter_battle_phase")).Accepted);
        var result = engine.TryApplyAction(match.MatchId, "p1", new ActionPayload("attack", p1Monster, TargetZoneIndex: 0));
        Assert.True(result.Accepted);
        Assert.Contains(p1Monster, match.Players["p1"].Graveyard);
        Assert.Contains(p2Monster, match.Players["p2"].Graveyard);
        Assert.Null(match.Players["p1"].MonsterZones[0]);
        Assert.Null(match.Players["p2"].MonsterZones[0]);
    }

}
