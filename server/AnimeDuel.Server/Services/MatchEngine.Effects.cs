using AnimeDuel.Server.Domain;
using AnimeDuel.Server.Networking;

namespace AnimeDuel.Server.Services;

// Spell / trap effects, trap response windows, battle resolution and fusion.
// Effect ids look like "name" or "name:amount" (for example "gain_lp:500"). Legacy ids are mapped by NormalizeEffect.
public sealed partial class MatchEngine
{
    public static readonly HashSet<string> SpellEffects = new(StringComparer.OrdinalIgnoreCase)
    {
        "gain_lp", "burn", "draw", "destroy_all_monsters", "destroy_all_opp_monsters", "destroy_opp_spelltraps",
        "destroy_target", "boost_atk", "revive", "fusion"
    };
    public static readonly HashSet<string> TrapEffects = new(StringComparer.OrdinalIgnoreCase)
    {
        "negate_attack", "destroy_attacker", "destroy_all_attackers", "reduce_damage"
    };

    public static string? NormalizeEffect(string? id) => string.IsNullOrWhiteSpace(id) ? null : id switch
    {
        "gain_lp_500" => "gain_lp:500",
        "reduce_next_damage_500" => "reduce_damage:500",
        _ => id
    };

    public static (string Name, int Arg) ParseEffect(string? id)
    {
        var n = NormalizeEffect(id);
        if (n is null) return ("", 0);
        var i = n.IndexOf(':');
        if (i < 0) return (n, 0);
        return (n[..i], int.TryParse(n[(i + 1)..], out var a) ? a : 0);
    }

    // What the player must choose before the card can be activated.
    public static string? NeedsOf(CardDefinition d) => ParseEffect(d.EffectId).Name switch
    {
        "destroy_target" => "oppMonster",
        "boost_atk" => "ownMonster",
        "revive" => "graveyard",
        "fusion" => "fusion",
        _ => null
    };

    public static bool IsImplemented(CardDefinition d) => d.Kind switch
    {
        CardKind.Monster => true,
        CardKind.Spell => SpellEffects.Contains(ParseEffect(d.EffectId).Name),
        _ => TrapEffects.Contains(ParseEffect(d.EffectId).Name)
    };

    private static bool Eq(string? a, string? b) => a is not null && b is not null && string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    private static string OpponentOf(MatchState match, string playerId) => match.PlayerOrder.First(id => id != playerId);
    private static ActionOutcome Fail(MatchState match, string reason) => new(false, reason, match.StateVersion);
    private static ActionOutcome Ok(MatchState match) { match.StateVersion++; return new ActionOutcome(true, null, match.StateVersion); }

    private static int EffAtk(MatchState match, CardInstance c)
    {
        var v = match.CardDefinitions[c.DefinitionId].Attack ?? 0;
        if (match.Mods.TryGetValue(c.InstanceId, out var m)) v += m.Attack;
        return Math.Max(0, v);
    }
    private static int EffDef(MatchState match, CardInstance c)
    {
        var v = match.CardDefinitions[c.DefinitionId].Defense ?? 0;
        if (match.Mods.TryGetValue(c.InstanceId, out var m)) v += m.Defense;
        return Math.Max(0, v);
    }

    private static void CheckWin(MatchState match)
    {
        if (match.Players.Values.Any(p => p.LifePoints <= 0)) match.Phase = TurnPhase.Finished;
    }

    private static bool OnField(MatchState match, string instanceId) =>
        match.CardInstances.TryGetValue(instanceId, out var c) && c.Zone == "monster_zone";

    private static void DestroyMonster(MatchState match, string instanceId)
    {
        if (!OnField(match, instanceId)) return;
        var c = match.CardInstances[instanceId];
        SendToGraveyard(match, match.Players[c.ControllerPlayerId], instanceId);
    }

    // ---------------------------------------------------------------- spells

    private ActionOutcome ActivateSpell(MatchState match, string playerId, ActionPayload action)
    {
        if (match.Phase is not (TurnPhase.Main1 or TurnPhase.Main2)) return Fail(match, "wrong_phase");
        if (string.IsNullOrWhiteSpace(action.CardInstanceId) || !match.CardInstances.TryGetValue(action.CardInstanceId, out var spell)
            || spell.ControllerPlayerId != playerId || spell.Zone is not ("hand" or "spell_trap_zone"))
            return Fail(match, "spell_not_available");
        var def = match.CardDefinitions[spell.DefinitionId];
        if (def.Kind != CardKind.Spell) return Fail(match, "not_a_spell");
        if (spell.Zone == "spell_trap_zone" && spell.SetOnTurn == match.TurnNumber) return Fail(match, "cannot_activate_spell_same_turn_it_was_set");
        var (name, arg) = ParseEffect(def.EffectId);
        var player = match.Players[playerId];
        var opponent = match.Players[OpponentOf(match, playerId)];

        switch (name)
        {
            case "gain_lp":
                player.LifePoints = Math.Min(99999, player.LifePoints + arg);
                break;
            case "burn":
                opponent.LifePoints = Math.Max(0, opponent.LifePoints - arg);
                break;
            case "draw":
                if (player.Deck.Count < arg) return Fail(match, "not_enough_cards_in_deck");
                for (var i = 0; i < arg; i++) DrawOne(match, player);
                break;
            case "destroy_all_monsters":
                foreach (var id in player.MonsterZones.Concat(opponent.MonsterZones).Where(z => z is not null).ToList()) DestroyMonster(match, id!);
                break;
            case "destroy_all_opp_monsters":
                foreach (var id in opponent.MonsterZones.Where(z => z is not null).ToList()) DestroyMonster(match, id!);
                break;
            case "destroy_opp_spelltraps":
                foreach (var id in opponent.SpellTrapZones.Where(z => z is not null).ToList()) SendToGraveyard(match, opponent, id!);
                break;
            case "destroy_target":
            {
                if (action.TargetZoneIndex is null or < 0 or > 4 || opponent.MonsterZones[action.TargetZoneIndex.Value] is not { } targetId) return Fail(match, "invalid_target");
                DestroyMonster(match, targetId);
                break;
            }
            case "boost_atk":
            {
                if (string.IsNullOrWhiteSpace(action.TargetInstanceId) || !OnField(match, action.TargetInstanceId)) return Fail(match, "invalid_target");
                var t = match.CardInstances[action.TargetInstanceId];
                if (t.ControllerPlayerId != playerId || t.Position is CardPosition.FaceDownDefense) return Fail(match, "invalid_target");
                match.Mods.TryGetValue(t.InstanceId, out var old);
                match.Mods[t.InstanceId] = new StatMod((old?.Attack ?? 0) + arg, old?.Defense ?? 0, match.TurnNumber);
                break;
            }
            case "revive":
            {
                if (string.IsNullOrWhiteSpace(action.TargetInstanceId) || !match.CardInstances.TryGetValue(action.TargetInstanceId, out var t) || t.Zone != "graveyard"
                    || match.CardDefinitions[t.DefinitionId].Kind != CardKind.Monster) return Fail(match, "invalid_target");
                var zone = Array.FindIndex(player.MonsterZones, z => z is null);
                if (zone < 0) return Fail(match, "no_free_monster_zone");
                foreach (var p in match.Players.Values) p.Graveyard.Remove(t.InstanceId);
                player.MonsterZones[zone] = t.InstanceId;
                match.CardInstances[t.InstanceId] = t with { ControllerPlayerId = playerId, Zone = "monster_zone", ZoneIndex = zone, Position = CardPosition.FaceUpAttack, SummonedOnTurn = match.TurnNumber, HasAttackedThisTurn = false };
                break;
            }
            case "fusion":
            {
                // TargetInstanceId = "<fusion monster>" (materials chosen automatically) or "<fusion monster>,<material>,<material>...".
                var parts = (action.TargetInstanceId ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                if (parts.Length == 0 || !player.FusionDeck.Contains(parts[0])) return Fail(match, "fusion_monster_not_found");
                var fi = match.CardInstances[parts[0]];
                var chosen = parts.Skip(1).ToList();
                if (chosen.Count > 0 && (chosen.Distinct().Count() != chosen.Count || chosen.Any(id => id == spell.InstanceId || !(player.Hand.Contains(id) || player.MonsterZones.Contains(id)))))
                    return Fail(match, "invalid_fusion_materials");
                var mats = FindMaterials(match, player, match.CardDefinitions[fi.DefinitionId], spell.InstanceId, chosen.Count > 0 ? chosen : null);
                if (mats is not null && chosen.Count > 0 && mats.Count != chosen.Count) return Fail(match, "invalid_fusion_materials");
                if (mats is null) return Fail(match, "fusion_materials_missing");
                var onField = mats.Count(id => player.MonsterZones.Contains(id));
                if (player.MonsterZones.Count(z => z is null) + onField < 1) return Fail(match, "no_free_monster_zone");
                foreach (var id in mats) SendToGraveyard(match, player, id);
                var zone = Array.FindIndex(player.MonsterZones, z => z is null);
                player.FusionDeck.Remove(fi.InstanceId);
                player.MonsterZones[zone] = fi.InstanceId;
                match.CardInstances[fi.InstanceId] = fi with { Zone = "monster_zone", ZoneIndex = zone, Position = CardPosition.FaceUpAttack, SummonedOnTurn = match.TurnNumber };
                break;
            }
            default:
                return Fail(match, "unsupported_spell_effect");
        }
        SendToGraveyard(match, player, spell.InstanceId);
        CheckWin(match);
        return Ok(match);
    }

    private static bool MaterialMatches(string requirement, CardDefinition d) =>
        requirement.StartsWith('@') ? Eq(requirement[1..], d.MonsterType) || Eq(requirement[1..], d.Attribute) : Eq(requirement, d.Id) || Eq(requirement, d.Name);

    // Picks materials for a fusion monster from the player's hand and monster zones (hand cards are used first).
    private static List<string>? FindMaterials(MatchState match, PlayerState player, CardDefinition fusion, string excludeInstanceId, List<string>? only = null)
    {
        var req = fusion.FusionMaterials;
        if (req is not { Length: > 0 }) return null;
        var pool = player.Hand.Concat(player.MonsterZones.Where(z => z is not null).Select(z => z!))
            .Where(id => id != excludeInstanceId && (only is null || only.Contains(id)) && match.CardDefinitions[match.CardInstances[id].DefinitionId].Kind == CardKind.Monster).ToList();
        var used = new List<string>();
        bool Solve(int i)
        {
            if (i == req.Length) return true;
            foreach (var id in pool)
            {
                if (used.Contains(id) || !MaterialMatches(req[i], match.CardDefinitions[match.CardInstances[id].DefinitionId])) continue;
                used.Add(id);
                if (Solve(i + 1)) return true;
                used.RemoveAt(used.Count - 1);
            }
            return false;
        }
        return Solve(0) ? used : null;
    }

    // ---------------------------------------------------------------- battle and trap windows

    private static List<string> TrapOptions(MatchState match, string responderId)
    {
        var result = new List<string>();
        foreach (var id in match.Players[responderId].SpellTrapZones)
        {
            if (id is null) continue;
            var inst = match.CardInstances[id];
            var def = match.CardDefinitions[inst.DefinitionId];
            if (def.Kind == CardKind.Trap && inst.Position == CardPosition.FaceDownSpellTrap && inst.SetOnTurn < match.TurnNumber
                && TrapEffects.Contains(ParseEffect(def.EffectId).Name)) result.Add(id);
        }
        return result;
    }

    private ActionOutcome ResolveAttack(MatchState match, string playerId, ActionPayload action)
    {
        if (match.Phase != TurnPhase.BattleStep) return Fail(match, "wrong_phase");
        if (string.IsNullOrWhiteSpace(action.CardInstanceId) || !match.CardInstances.TryGetValue(action.CardInstanceId, out var attacker)
            || attacker.ControllerPlayerId != playerId || attacker.Zone != "monster_zone" || attacker.Position != CardPosition.FaceUpAttack)
            return Fail(match, "invalid_attacker");
        if (attacker.SummonedOnTurn == match.TurnNumber || attacker.HasAttackedThisTurn) return Fail(match, "attacker_cannot_attack");
        var opponentId = OpponentOf(match, playerId);
        var defender = match.Players[opponentId];
        if (action.TargetZoneIndex is null)
        {
            if (defender.MonsterZones.Any(id => id is not null)) return Fail(match, "opponent_monsters_remain");
        }
        else
        {
            if (action.TargetZoneIndex is < 0 or > 4 || defender.MonsterZones[action.TargetZoneIndex.Value] is null) return Fail(match, "invalid_target");
        }
        if (TrapOptions(match, opponentId).Count > 0)
        {
            match.Pending = new PendingAttack(attacker.InstanceId, action.TargetZoneIndex, opponentId);
            return Ok(match);
        }
        return ResolveBattle(match, playerId, attacker.InstanceId, action.TargetZoneIndex, false, 0);
    }

    private ActionOutcome Respond(MatchState match, string playerId, ActionPayload action)
    {
        var pend = match.Pending;
        if (pend is null) return Fail(match, "nothing_to_respond_to");
        if (pend.ResponderId != playerId) return Fail(match, "not_your_response");
        var attackerPlayerId = match.ActivePlayerId;
        var negate = false;
        var reduction = 0;
        if (!string.IsNullOrWhiteSpace(action.CardInstanceId))
        {
            if (!TrapOptions(match, playerId).Contains(action.CardInstanceId)) return Fail(match, "invalid_trap");
            var trap = match.CardInstances[action.CardInstanceId];
            var (name, arg) = ParseEffect(match.CardDefinitions[trap.DefinitionId].EffectId);
            switch (name)
            {
                case "negate_attack": negate = true; break;
                case "destroy_attacker": negate = true; DestroyMonster(match, pend.AttackerInstanceId); break;
                case "destroy_all_attackers":
                    negate = true;
                    foreach (var id in match.Players[attackerPlayerId].MonsterZones.Where(z => z is not null).ToList())
                        if (match.CardInstances[id!].Position == CardPosition.FaceUpAttack) DestroyMonster(match, id!);
                    break;
                case "reduce_damage": reduction = arg; break;
            }
            SendToGraveyard(match, match.Players[playerId], trap.InstanceId);
        }
        match.Pending = null;
        return ResolveBattle(match, attackerPlayerId, pend.AttackerInstanceId, pend.TargetZone, negate, reduction);
    }

    private static void Damage(MatchState match, string playerId, int amount)
    {
        if (amount <= 0) return;
        var p = match.Players[playerId];
        p.LifePoints = Math.Max(0, p.LifePoints - amount);
    }

    private ActionOutcome ResolveBattle(MatchState match, string attackerPlayerId, string attackerId, int? targetZone, bool negate, int reduction)
    {
        var defenderId = OpponentOf(match, attackerPlayerId);
        var defender = match.Players[defenderId];
        if (!negate && OnField(match, attackerId))
        {
            var attacker = match.CardInstances[attackerId];
            var atk = EffAtk(match, attacker);
            if (targetZone is null)
            {
                Damage(match, defenderId, Math.Max(0, atk - reduction));
            }
            else if (defender.MonsterZones[targetZone.Value] is { } targetId && match.CardInstances.TryGetValue(targetId, out var target))
            {
                if (target.Position == CardPosition.FaceDownDefense)
                {
                    target = target with { Position = CardPosition.FaceUpDefense };
                    match.CardInstances[targetId] = target;
                }
                if (target.Position == CardPosition.FaceUpAttack)
                {
                    var tAtk = EffAtk(match, target);
                    if (atk > tAtk) { Damage(match, defenderId, Math.Max(0, atk - tAtk - reduction)); DestroyMonster(match, targetId); }
                    else if (atk < tAtk) { Damage(match, attackerPlayerId, tAtk - atk); DestroyMonster(match, attackerId); }
                    else { DestroyMonster(match, targetId); DestroyMonster(match, attackerId); }
                }
                else
                {
                    var tDef = EffDef(match, target);
                    if (atk > tDef) DestroyMonster(match, targetId);
                    else if (atk < tDef) Damage(match, attackerPlayerId, tDef - atk);
                }
            }
        }
        if (OnField(match, attackerId)) match.CardInstances[attackerId] = match.CardInstances[attackerId] with { HasAttackedThisTurn = true };
        CheckWin(match);
        return Ok(match);
    }

    private static void ExpireMods(MatchState match)
    {
        foreach (var key in match.Mods.Where(kv => kv.Value.UntilTurn <= match.TurnNumber).Select(kv => kv.Key).ToList()) match.Mods.Remove(key);
    }
}
