using System.Collections.Concurrent;
using System.Security.Cryptography;
using AnimeDuel.Server.Domain;
using AnimeDuel.Server.Networking;

namespace AnimeDuel.Server.Services;

public sealed partial class MatchEngine
{
    private readonly ConcurrentDictionary<string, MatchState> _matches = new();
    private readonly CardCatalog? _catalog;
    public MatchEngine(CardCatalog? catalog = null) => _catalog = catalog;

    public MatchState CreateMatch()
    {
        var match = new MatchState();
        if (!_matches.TryAdd(match.MatchId, match)) throw new InvalidOperationException("Could not allocate match ID.");
        return match;
    }

    public void SetDeckSelection(string matchId, string playerId, string deckId)
    {
        var match = GetMatch(matchId);
        lock (match)
        {
            if (match.DuelStarted) throw new InvalidOperationException("The duel has already started.");
            if (!match.Players.ContainsKey(playerId)) throw new KeyNotFoundException("Unknown player.");
            if (_catalog is null) throw new InvalidOperationException("No card catalog is configured.");
            _ = _catalog.GetDeck(deckId);
            match.SelectedDecks[playerId] = deckId;
        }
    }

    public void StartDuel(string matchId)
    {
        var match = GetMatch(matchId);
        lock (match)
        {
            if (match.DuelStarted) return;
            if (_catalog is null) throw new InvalidOperationException("No card catalog is configured.");
            foreach (var card in _catalog.Cards) match.CardDefinitions[card.Id] = card;
            foreach (var playerId in match.PlayerOrder)
            {
                var player = match.Players[playerId];
                // Deck recipe is selected by the player; order is always shuffled server-side.
                var definitionIds = _catalog.GetDeck(match.SelectedDecks[playerId]).ToList();
                Shuffle(definitionIds);
                foreach (var definitionId in definitionIds)
                {
                    var instanceId = Guid.NewGuid().ToString("N");
                    match.CardInstances[instanceId] = new CardInstance(instanceId, definitionId, playerId, playerId, "deck", null, CardPosition.FaceDownDefense);
                    player.Deck.Add(instanceId);
                }
                foreach (var definitionId in _catalog.GetFusionDeck(match.SelectedDecks[playerId]))
                {
                    var instanceId = Guid.NewGuid().ToString("N");
                    match.CardInstances[instanceId] = new CardInstance(instanceId, definitionId, playerId, playerId, "fusion_deck", null, CardPosition.FaceDownDefense);
                    player.FusionDeck.Add(instanceId);
                }
                for (var i = 0; i < 5; i++) DrawOne(match, player);
            }
            match.DuelStarted = true;
            match.Phase = TurnPhase.Main1;
            match.StateVersion++;
        }
    }

    public void SetDisplayName(string matchId, string playerId, string displayName)
    {
        var match = GetMatch(matchId);
        lock (match)
        {
            if (match.Players.TryGetValue(playerId, out var player) && player.DisplayName != displayName)
            {
                player.DisplayName = displayName;
                match.StateVersion++;
            }
        }
    }

    public object GetPublicView(string matchId)
    {
        var match = GetMatch(matchId);
        lock (match)
        {
            return new
            {
                match.MatchId, match.StateVersion, match.TurnNumber, duelStarted = match.DuelStarted,
                activePlayerId = match.ActivePlayerId, phase = match.Phase.ToString(),
                pending = PendingView(match),
                players = match.PlayerOrder.Select(id => match.Players[id]).Select(p => new
                {
                    p.Id, p.DisplayName, p.LifePoints, handCount = p.Hand.Count, deckCount = p.Deck.Count,
                    graveyardCount = p.Graveyard.Count, banishedCount = p.Banished.Count,
                    graveyard = p.Graveyard.Select(instanceId => GraveCard(match, instanceId)).ToArray(),
                    monsterZones = p.MonsterZones.Select(instanceId => PublicCard(match, instanceId)).ToArray(),
                    spellTrapZones = p.SpellTrapZones.Select(instanceId => PublicCard(match, instanceId)).ToArray()
                }).ToArray()
            };
        }
    }

    private static object? PendingView(MatchState match)
    {
        if (match.Pending is null) return null;
        var attacker = match.CardInstances[match.Pending.AttackerInstanceId];
        var def = match.CardDefinitions[attacker.DefinitionId];
        return new { type = "attack", responderId = match.Pending.ResponderId, attackerName = def.Name, attackerAttack = def.Attack, targetZone = match.Pending.TargetZone };
    }

    // Graveyards are public information: every card there is face-up.
    private static object GraveCard(MatchState match, string instanceId)
    {
        var card = match.CardDefinitions[match.CardInstances[instanceId].DefinitionId];
        return new { instanceId, card.Id, card.Name, kind = card.Kind.ToString(), card.Level, card.Attack, card.Defense, card.Attribute, card.MonsterType, card.Description };
    }

    private static object PublicCard(MatchState match, string? instanceId)
    {
        if (instanceId is null) return new { occupied = false, card = (object?)null, position = (string?)null };
        var instance = match.CardInstances[instanceId];
        var faceUp = instance.Position is CardPosition.FaceUpAttack or CardPosition.FaceUpDefense;
        if (!faceUp) return new { occupied = true, card = (object?)null, position = instance.Position.ToString() };
        var card = match.CardDefinitions[instance.DefinitionId];
        return new { occupied = true, card = (object?)new { card.Id, card.Name, kind = card.Kind.ToString(), card.Level, card.Attack, card.Defense, card.Attribute, card.MonsterType, card.Description }, position = instance.Position.ToString() };
    }

    public object? GetPrivateView(string matchId, string playerId)
    {
        var match = GetMatch(matchId);
        lock (match)
        {
            if (!match.Players.TryGetValue(playerId, out var player)) return null;
            var hand = player.Hand.Select(id =>
            {
                var instance = match.CardInstances[id];
                var card = match.CardDefinitions[instance.DefinitionId];
                return new { instanceId = id, card.Id, card.Name, kind = card.Kind.ToString(), card.Level, card.Attack, card.Defense, card.Attribute, card.MonsterType, card.Description, needs = NeedsOf(card), implemented = IsImplemented(card) };
            }).ToArray();
            var fieldMonsters = player.MonsterZones.Where(id => id is not null).Select(id =>
            {
                var instance = match.CardInstances[id!];
                var card = match.CardDefinitions[instance.DefinitionId];
                return new { instanceId = instance.InstanceId, card.Id, card.Name, kind = card.Kind.ToString(), card.Level, card.Attack, card.Defense, card.Attribute, card.MonsterType, card.Description, hasAttacked = instance.HasAttackedThisTurn, attackBonus = match.Mods.TryGetValue(instance.InstanceId, out var mod) ? mod.Attack : 0, position = instance.Position.ToString(), zoneIndex = instance.ZoneIndex };
            }).ToArray();
            var fieldSpellTraps = player.SpellTrapZones.Where(id => id is not null).Select(id =>
            {
                var instance = match.CardInstances[id!];
                var card = match.CardDefinitions[instance.DefinitionId];
                return new { instanceId = instance.InstanceId, card.Id, card.Name, kind = card.Kind.ToString(), card.Description, needs = NeedsOf(card), implemented = IsImplemented(card), position = instance.Position.ToString(), zoneIndex = instance.ZoneIndex, setOnTurn = instance.SetOnTurn };
            }).ToArray();
            var fusionDeck = player.FusionDeck.Select(id =>
            {
                var instance = match.CardInstances[id];
                var card = match.CardDefinitions[instance.DefinitionId];
                return new { instanceId = id, card.Id, card.Name, kind = card.Kind.ToString(), card.Level, card.Attack, card.Defense, card.Attribute, card.MonsterType, card.Description, materials = (card.FusionMaterials ?? []).Select(m => m.StartsWith('@') ? "Any " + m[1..] : match.CardDefinitions.TryGetValue(m, out var md) ? md.Name : m).ToArray(), canFuse = FindMaterials(match, player, card, "") is not null };
            }).ToArray();
            var respondOptions = match.Pending is not null && match.Pending.ResponderId == playerId
                ? TrapOptions(match, playerId).Select(id =>
                {
                    var card = match.CardDefinitions[match.CardInstances[id].DefinitionId];
                    return new { instanceId = id, card.Id, card.Name, kind = card.Kind.ToString(), card.Description };
                }).ToArray()
                : [];
            return new { playerId, hand, fieldMonsters, fieldSpellTraps, fusionDeck, respondOptions, deckCount = player.Deck.Count, fusionDeckCount = player.FusionDeck.Count };
        }
    }

    public ActionOutcome TryApplyAction(string matchId, string playerId, ActionPayload? action)
    {
        var match = GetMatch(matchId);
        lock (match)
        {
            if (action is null || string.IsNullOrWhiteSpace(action.Action)) return new ActionOutcome(false, "invalid_action", match.StateVersion);
            if (!match.Players.ContainsKey(playerId)) return new ActionOutcome(false, "unknown_player", match.StateVersion);
            if (action.ExpectedStateVersion is long expected && expected != match.StateVersion) return new ActionOutcome(false, "stale_state", match.StateVersion);
            if (!match.DuelStarted) return new ActionOutcome(false, "duel_not_started", match.StateVersion);
            var actionName = action.Action.Trim().ToLowerInvariant();
            if (match.Pending is not null) return actionName == "respond" ? Respond(match, playerId, action) : new ActionOutcome(false, "awaiting_response", match.StateVersion);
            if (actionName == "respond") return new ActionOutcome(false, "nothing_to_respond_to", match.StateVersion);
            if (playerId != match.ActivePlayerId) return new ActionOutcome(false, "not_your_turn", match.StateVersion);

            switch (actionName)
            {
                case "draw":
                    if (match.Phase != TurnPhase.Draw) return new ActionOutcome(false, "wrong_phase", match.StateVersion);
                    if (!DrawOne(match, match.Players[playerId])) { match.Phase = TurnPhase.Finished; match.StateVersion++; return new ActionOutcome(false, "deck_empty", match.StateVersion); }
                    match.Phase = TurnPhase.Main1; match.StateVersion++;
                    return new ActionOutcome(true, null, match.StateVersion);
                case "summon":
                case "set_monster":
                case "set_spell_trap":
                    return PlayFromHand(match, playerId, action, action.Action.Trim().ToLowerInvariant());
                case "change_position":
                    return ChangePosition(match, playerId, action);
                case "flip_summon":
                    return FlipSummon(match, playerId, action);
                case "enter_battle_phase":
                    if (match.Phase != TurnPhase.Main1) return new ActionOutcome(false, "wrong_phase", match.StateVersion);
                    match.Phase = TurnPhase.BattleStep; match.StateVersion++;
                    return new ActionOutcome(true, null, match.StateVersion);
                case "enter_main2":
                    if (match.Phase is not (TurnPhase.BattleStep or TurnPhase.BattleEnd)) return new ActionOutcome(false, "wrong_phase", match.StateVersion);
                    match.Phase = TurnPhase.Main2; match.StateVersion++;
                    return new ActionOutcome(true, null, match.StateVersion);
                case "attack":
                    return ResolveAttack(match, playerId, action);
                case "activate_spell":
                    return ActivateSpell(match, playerId, action);
                case "end_turn":
                    if (match.Phase == TurnPhase.Finished) return new ActionOutcome(false, "match_finished", match.StateVersion);
                    ExpireMods(match);
                    match.Players[playerId].NormalSummonUsed = false;
                    match.Players[playerId].HasDrawnThisTurn = false;
                    foreach (var id in match.Players[playerId].MonsterZones.Where(id => id is not null))
                        if (match.CardInstances.TryGetValue(id!, out var ownCard)) match.CardInstances[id!] = ownCard with { HasAttackedThisTurn = false };
                    match.ActivePlayerIndex = (match.ActivePlayerIndex + 1) % match.PlayerOrder.Length;
                    match.TurnNumber++;
                    match.Phase = TurnPhase.Draw;
                    if (!DrawOne(match, match.Players[match.ActivePlayerId])) { match.Phase = TurnPhase.Finished; match.StateVersion++; return new ActionOutcome(false, "deck_empty", match.StateVersion); }
                    match.Players[match.ActivePlayerId].HasDrawnThisTurn = true;
                    match.Phase = TurnPhase.Main1;
                    match.StateVersion++;
                    return new ActionOutcome(true, null, match.StateVersion);
                default: return new ActionOutcome(false, "action_not_implemented_yet", match.StateVersion);
            }
        }
    }


    private static ActionOutcome PlayFromHand(MatchState match, string playerId, ActionPayload action, string actionName)
    {
        if (match.Phase is not (TurnPhase.Main1 or TurnPhase.Main2)) return new ActionOutcome(false, "wrong_phase", match.StateVersion);
        if (string.IsNullOrWhiteSpace(action.CardInstanceId) || !match.CardInstances.TryGetValue(action.CardInstanceId, out var instance) || instance.ControllerPlayerId != playerId || instance.Zone != "hand")
            return new ActionOutcome(false, "card_not_in_your_hand", match.StateVersion);
        if (action.ZoneIndex is null or < 0 or > 4) return new ActionOutcome(false, "invalid_zone", match.StateVersion);
        var player = match.Players[playerId];
        var definition = match.CardDefinitions[instance.DefinitionId];
        if (actionName is "summon" or "set_monster")
        {
            if (definition.Kind != CardKind.Monster) return new ActionOutcome(false, "not_a_monster", match.StateVersion);
            if (player.NormalSummonUsed) return new ActionOutcome(false, "normal_summon_already_used", match.StateVersion);
            var requiredTributes = definition.Level is >= 7 ? 2 : definition.Level is >= 5 ? 1 : 0;
            var tributeIds = action.TargetInstanceId?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries) ?? [];
            if (tributeIds.Length != requiredTributes) return new ActionOutcome(false, requiredTributes > 0 ? "tribute_selection_required" : "unexpected_tributes", match.StateVersion);
            if (tributeIds.Distinct().Count() != tributeIds.Length) return new ActionOutcome(false, "duplicate_tribute", match.StateVersion);
            foreach (var tributeId in tributeIds)
            {
                if (!match.CardInstances.TryGetValue(tributeId, out var tribute) || tribute.ControllerPlayerId != playerId || tribute.Zone != "monster_zone") return new ActionOutcome(false, "invalid_tribute", match.StateVersion);
            }
            if (player.MonsterZones[action.ZoneIndex.Value] is not null && !tributeIds.Contains(player.MonsterZones[action.ZoneIndex.Value])) return new ActionOutcome(false, "zone_occupied", match.StateVersion);
            foreach (var tributeId in tributeIds) SendToGraveyard(match, player, tributeId);
            player.Hand.Remove(instance.InstanceId);
            player.MonsterZones[action.ZoneIndex.Value] = instance.InstanceId;
            player.NormalSummonUsed = true;
            match.CardInstances[instance.InstanceId] = instance with { Zone = "monster_zone", ZoneIndex = action.ZoneIndex, Position = actionName == "summon" ? CardPosition.FaceUpAttack : CardPosition.FaceDownDefense, SummonedOnTurn = actionName == "summon" ? match.TurnNumber : null, SetOnTurn = actionName == "set_monster" ? match.TurnNumber : null };
        }
        else
        {
            if (definition.Kind == CardKind.Monster) return new ActionOutcome(false, "monster_cannot_be_set_as_spell_trap", match.StateVersion);
            if (player.SpellTrapZones[action.ZoneIndex.Value] is not null) return new ActionOutcome(false, "zone_occupied", match.StateVersion);
            player.Hand.Remove(instance.InstanceId);
            player.SpellTrapZones[action.ZoneIndex.Value] = instance.InstanceId;
            match.CardInstances[instance.InstanceId] = instance with { Zone = "spell_trap_zone", ZoneIndex = action.ZoneIndex, Position = CardPosition.FaceDownSpellTrap, SetOnTurn = match.TurnNumber };
        }
        match.StateVersion++;
        return new ActionOutcome(true, null, match.StateVersion);
    }

    private static ActionOutcome ChangePosition(MatchState match, string playerId, ActionPayload action)
    {
        if (match.Phase is not (TurnPhase.Main1 or TurnPhase.Main2)) return new ActionOutcome(false, "wrong_phase", match.StateVersion);
        if (string.IsNullOrWhiteSpace(action.CardInstanceId) || !match.CardInstances.TryGetValue(action.CardInstanceId, out var instance) || instance.ControllerPlayerId != playerId || instance.Zone != "monster_zone")
            return new ActionOutcome(false, "monster_not_on_your_field", match.StateVersion);
        if (instance.Position == CardPosition.FaceDownDefense)
            return new ActionOutcome(false, "use_flip_summon_for_set_monster", match.StateVersion);
        if (instance.SummonedOnTurn == match.TurnNumber || instance.SetOnTurn == match.TurnNumber)
            return new ActionOutcome(false, "monster_cannot_change_position_this_turn", match.StateVersion);
        if (instance.PositionChangedOnTurn == match.TurnNumber || instance.HasAttackedThisTurn)
            return new ActionOutcome(false, "position_change_already_used", match.StateVersion);
        var next = instance.Position == CardPosition.FaceUpAttack ? CardPosition.FaceUpDefense : CardPosition.FaceUpAttack;
        match.CardInstances[instance.InstanceId] = instance with { Position = next, PositionChangedOnTurn = match.TurnNumber };
        match.StateVersion++;
        return new ActionOutcome(true, null, match.StateVersion);
    }

    private static ActionOutcome FlipSummon(MatchState match, string playerId, ActionPayload action)
    {
        if (match.Phase is not (TurnPhase.Main1 or TurnPhase.Main2)) return new ActionOutcome(false, "wrong_phase", match.StateVersion);
        if (string.IsNullOrWhiteSpace(action.CardInstanceId) || !match.CardInstances.TryGetValue(action.CardInstanceId, out var instance) || instance.ControllerPlayerId != playerId || instance.Zone != "monster_zone" || instance.Position != CardPosition.FaceDownDefense)
            return new ActionOutcome(false, "set_monster_not_found", match.StateVersion);
        if (instance.SetOnTurn == match.TurnNumber) return new ActionOutcome(false, "cannot_flip_summon_same_turn_it_was_set", match.StateVersion);
        match.CardInstances[instance.InstanceId] = instance with { Position = CardPosition.FaceUpAttack, SummonedOnTurn = match.TurnNumber };
        match.StateVersion++;
        return new ActionOutcome(true, null, match.StateVersion);
    }

    private static void SendToGraveyard(MatchState match, PlayerState _, string instanceId)
    {
        foreach (var p in match.Players.Values)
        {
            var monsterIndex = Array.IndexOf(p.MonsterZones, instanceId);
            if (monsterIndex >= 0) p.MonsterZones[monsterIndex] = null;
            var spellIndex = Array.IndexOf(p.SpellTrapZones, instanceId);
            if (spellIndex >= 0) p.SpellTrapZones[spellIndex] = null;
            p.Hand.Remove(instanceId);
            p.FusionDeck.Remove(instanceId);
        }
        var current = match.CardInstances[instanceId];
        var owner = match.Players[current.OwnerPlayerId];
        if (!owner.Graveyard.Contains(instanceId)) owner.Graveyard.Add(instanceId);
        match.Mods.Remove(instanceId);
        match.CardInstances[instanceId] = current with { Zone = "graveyard", ZoneIndex = null };
    }

    private static bool DrawOne(MatchState match, PlayerState player)
    {
        if (player.Deck.Count == 0) return false;
        var last = player.Deck[^1]; player.Deck.RemoveAt(player.Deck.Count - 1);
        player.Hand.Add(last);
        var card = match.CardInstances[last];
        match.CardInstances[last] = card with { Zone = "hand", ZoneIndex = null };
        return true;
    }

    private static void Shuffle<T>(IList<T> items)
    {
        for (var i = items.Count - 1; i > 0; i--)
        {
            var j = RandomNumberGenerator.GetInt32(i + 1);
            (items[i], items[j]) = (items[j], items[i]);
        }
    }

    private MatchState GetMatch(string matchId) => _matches.TryGetValue(matchId, out var match) ? match : throw new KeyNotFoundException("Match not found.");
}

public sealed record ActionOutcome(bool Accepted, string? Reason, long StateVersion);
