using AnimeDuel.Server.Domain;
using AnimeDuel.Server.Networking;
using AnimeDuel.Server.Services;

namespace EngineScenarios;

// Rule checks that drive MatchEngine directly. Run from the project root:  dotnet run --project tests/engine
public static class Runner
{
    static int pass, fail;
    static CardCatalog catalog = null!;

    static void Check(string name, bool ok) { if (ok) pass++; else fail++; Console.WriteLine((ok ? "PASS  " : "FAIL  ") + name); }

    sealed class Game
    {
        public MatchEngine E; public MatchState M; public string Id => M.MatchId;
        public Game()
        {
            E = new MatchEngine(catalog);
            M = E.CreateMatch();
            E.StartDuel(M.MatchId);
            foreach (var p in M.Players.Values) { p.Hand.Clear(); p.Deck.Clear(); p.Graveyard.Clear(); p.FusionDeck.Clear(); Array.Clear(p.MonsterZones); Array.Clear(p.SpellTrapZones); }
            M.CardInstances.Clear();
            // filler deck cards so draws work
            for (var i = 0; i < 10; i++) Add("p1", "monster_training_swordsman", "deck"); for (var i = 0; i < 10; i++) Add("p2", "monster_training_swordsman", "deck");
        }
        public string Add(string pid, string defId, string zone, int? idx = null, CardPosition pos = CardPosition.FaceUpAttack, int? setTurn = null, int? summonTurn = null)
        {
            var id = Guid.NewGuid().ToString("N");
            M.CardInstances[id] = new CardInstance(id, defId, pid, pid, zone, idx, pos, summonTurn, setTurn);
            var p = M.Players[pid];
            switch (zone)
            {
                case "hand": p.Hand.Add(id); break;
                case "deck": p.Deck.Add(id); break;
                case "graveyard": p.Graveyard.Add(id); break;
                case "fusion_deck": p.FusionDeck.Add(id); break;
                case "monster_zone": p.MonsterZones[idx!.Value] = id; break;
                case "spell_trap_zone": p.SpellTrapZones[idx!.Value] = id; break;
            }
            return id;
        }
        public ActionOutcome Do(string pid, string action, string? card = null, int? zone = null, string? target = null, int? tz = null) =>
            E.TryApplyAction(Id, pid, new ActionPayload(action, card, zone, target, null, tz));
        public int Lp(string pid) => M.Players[pid].LifePoints;
        public string Zone(string id) => M.CardInstances[id].Zone;
    }

    public static int Main()
    {
        var dataDir = Environment.GetEnvironmentVariable("ANIME_DUEL_DATA") ?? "data/cards";
        catalog = CardCatalog.Load(Path.Combine(dataDir, "starter_cards.json"));
        var mon = "orig_monster_";

        { // spell from hand
            var g = new Game(); var s = g.Add("p1", "spell_quick_recovery", "hand");
            var r = g.Do("p1", "activate_spell", s);
            Check("activate gain_lp spell from hand", r.Accepted && g.Lp("p1") == 8500 && g.Zone(s) == "graveyard");
        }
        { var g = new Game(); var t = g.Add("p1", "trap_guardian_signal", "hand"); Check("traps cannot be activated from hand", !g.Do("p1", "activate_spell", t).Accepted); }
        { var g = new Game(); var s = g.Add("p1", "orig_spell_twin_draw", "hand"); var r = g.Do("p1", "activate_spell", s); Check("draw:2", r.Accepted && g.M.Players["p1"].Hand.Count == 2); }
        { var g = new Game(); var s = g.Add("p1", "orig_spell_lightning_burst", "hand"); g.Do("p1", "activate_spell", s); Check("burn:800", g.Lp("p2") == 7200); }
        { var g = new Game(); g.Add("p1", mon + "ember_cub", "monster_zone", 0); g.Add("p2", mon + "tide_scout", "monster_zone", 1); var s = g.Add("p1", "orig_spell_void_sweep", "hand");
          g.Do("p1", "activate_spell", s); Check("destroy_all_monsters", g.M.Players["p1"].MonsterZones.All(z => z is null) && g.M.Players["p2"].MonsterZones.All(z => z is null) && g.M.Players["p1"].Graveyard.Count == 2); }
        { var g = new Game(); var v = g.Add("p2", mon + "tide_scout", "monster_zone", 2); var s = g.Add("p1", "orig_spell_sniper_bolt", "hand");
          var bad = g.Do("p1", "activate_spell", s, tz: 0); var ok = g.Do("p1", "activate_spell", s, tz: 2); Check("destroy_target needs a real target", !bad.Accepted && ok.Accepted && g.Zone(v) == "graveyard"); }
        { var g = new Game(); var a = g.Add("p1", mon + "ember_cub", "monster_zone", 0, summonTurn: 0); var d = g.Add("p2", mon + "iron_hound", "monster_zone", 0);
          var s = g.Add("p1", "orig_spell_power_surge", "hand"); g.Do("p1", "activate_spell", s, target: a); g.Do("p1", "enter_battle_phase");
          var r = g.Do("p1", "attack", a, tz: 0); Check("boost_atk 1200+700 beats 1700", r.Accepted && g.Zone(d) == "graveyard" && g.Lp("p2") == 8000 - 200); }
        { var g = new Game(); var dead = g.Add("p2", mon + "iron_hound", "graveyard"); var s = g.Add("p1", "orig_spell_revival_light", "hand");
          var r = g.Do("p1", "activate_spell", s, target: dead); Check("revive from opponent graveyard", r.Accepted && g.Zone(dead) == "monster_zone" && g.M.CardInstances[dead].ControllerPlayerId == "p1" && g.M.Players["p2"].Graveyard.Count == 0); }
        { var g = new Game(); var s = g.Add("p1", "orig_spell_break_seal", "hand"); var t = g.Add("p2", "trap_guardian_signal", "spell_trap_zone", 0, CardPosition.FaceDownSpellTrap, 0);
          g.Do("p1", "activate_spell", s); Check("destroy_opp_spelltraps", g.Zone(t) == "graveyard"); }
        { // set spell activates next turn
            var g = new Game(); var s = g.Add("p1", "spell_quick_recovery", "hand"); g.Do("p1", "set_spell_trap", s, 0);
            Check("set spell cannot activate same turn", !g.Do("p1", "activate_spell", s).Accepted);
            g.M.CardInstances[s] = g.M.CardInstances[s] with { SetOnTurn = 0 }; Check("set spell activates later", g.Do("p1", "activate_spell", s).Accepted);
        }
        { // tributes
            var g = new Game(); var big = g.Add("p1", mon + "flame_colossus", "hand"); var t1 = g.Add("p1", mon + "ember_cub", "monster_zone", 0);
            Check("level 5 without tribute is refused", !g.Do("p1", "summon", big, 1).Accepted);
            var r = g.Do("p1", "summon", big, 1, target: t1); Check("level 5 with 1 tribute", r.Accepted && g.Zone(t1) == "graveyard" && g.Zone(big) == "monster_zone");
            var g2 = new Game(); var dr = g2.Add("p1", mon + "abyss_dragon", "hand"); var a = g2.Add("p1", mon + "ember_cub", "monster_zone", 0); var b = g2.Add("p1", mon + "tide_scout", "monster_zone", 1);
            Check("level 7 needs 2 tributes", !g2.Do("p1", "summon", dr, 2, target: a).Accepted && g2.Do("p1", "summon", dr, 2, target: a + "," + b).Accepted);
        }
        { // fusion
            var g = new Game(); var fi = g.Add("p1", mon + "blazing_wyrm_knight", "fusion_deck"); var gate = g.Add("p1", "orig_spell_fusion_gate", "hand");
            g.Add("p1", mon + "wyrmling_scout", "hand"); var m2 = g.Add("p1", mon + "blade_dancer", "monster_zone", 0);
            var r = g.Do("p1", "activate_spell", gate, target: fi);
            Check("fusion summon from hand+field", r.Accepted && g.Zone(fi) == "monster_zone" && g.Zone(m2) == "graveyard" && g.M.Players["p1"].FusionDeck.Count == 0);
            var g4 = new Game(); var f4 = g4.Add("p1", mon + "chrome_hound_dragon", "fusion_deck"); var gt4 = g4.Add("p1", "orig_spell_fusion_gate", "hand");
            var m1 = g4.Add("p1", mon + "iron_hound", "hand"); var m2b = g4.Add("p1", mon + "bolt_drone", "hand"); var d1 = g4.Add("p1", mon + "wyrmling_scout", "hand"); var d2 = g4.Add("p1", mon + "wyrmling_scout", "hand");
            Check("fusion rejects materials that do not fit", !g4.Do("p1", "activate_spell", gt4, target: f4 + "," + m1 + "," + m2b).Accepted);
            var r4 = g4.Do("p1", "activate_spell", gt4, target: f4 + "," + m1 + "," + d2);
            Check("fusion with chosen materials", r4.Accepted && g4.Zone(m1) == "graveyard" && g4.Zone(d2) == "graveyard" && g4.Zone(d1) == "hand" && g4.Zone(m2b) == "hand");
            var g2 = new Game(); var f2 = g2.Add("p1", mon + "blazing_wyrm_knight", "fusion_deck"); var gt = g2.Add("p1", "orig_spell_fusion_gate", "hand"); g2.Add("p1", mon + "wyrmling_scout", "hand");
            Check("fusion fails without materials", !g2.Do("p1", "activate_spell", gt, target: f2).Accepted);
            var g3 = new Game(); var f3 = g3.Add("p1", mon + "chrome_hound_dragon", "fusion_deck"); var gt3 = g3.Add("p1", "orig_spell_fusion_gate", "hand"); g3.Add("p1", mon + "iron_hound", "hand"); g3.Add("p1", mon + "wyrmling_scout", "hand");
            Check("fusion with @Type materials", g3.Do("p1", "activate_spell", gt3, target: f3).Accepted);
        }
        { // trap windows
            Game Setup(string trapId, out string atk, out string trap)
            {
                var g = new Game(); atk = g.Add("p1", mon + "wyrmling_scout", "monster_zone", 0, summonTurn: 0); trap = g.Add("p2", trapId, "spell_trap_zone", 0, CardPosition.FaceDownSpellTrap, 0);
                g.Do("p1", "enter_battle_phase"); return g;
            }
            var g1 = Setup("orig_trap_barrier_veil", out var a1, out var t1);
            var r = g1.Do("p1", "attack", a1);
            Check("attack opens a response window", r.Accepted && g1.M.Pending is not null && g1.Lp("p2") == 8000);
            Check("other actions blocked while waiting", !g1.Do("p1", "end_turn").Accepted && !g1.Do("p2", "end_turn").Accepted);
            var rr = g1.Do("p2", "respond", t1);
            Check("negate_attack: no damage, trap used", rr.Accepted && g1.Lp("p2") == 8000 && g1.Zone(t1) == "graveyard" && g1.M.Pending is null);
            var g2 = Setup("orig_trap_barrier_veil", out var a2, out _); g2.Do("p1", "attack", a2); g2.Do("p2", "respond");
            Check("pass: attack goes through (1800)", g2.Lp("p2") == 6200);
            var g3 = Setup("orig_trap_spike_trap", out var a3, out _); g3.Do("p1", "attack", a3); var t3 = g3.M.Players["p2"].SpellTrapZones[0]!; g3.Do("p2", "respond", t3);
            Check("destroy_attacker", g3.Zone(a3) == "graveyard" && g3.Lp("p2") == 8000);
            var g4 = Setup("orig_trap_mirror_shield", out var a4, out var t4); var other = g4.Add("p1", mon + "ember_cub", "monster_zone", 1); g4.Do("p1", "attack", a4); g4.Do("p2", "respond", t4);
            Check("destroy_all_attackers", g4.Zone(a4) == "graveyard" && g4.Zone(other) == "graveyard");
            var g5 = Setup("trap_guardian_signal", out var a5, out var t5); g5.Do("p1", "attack", a5); g5.Do("p2", "respond", t5);
            Check("reduce_damage:500 (1800 -> 1300)", g5.Lp("p2") == 6700);
            var g6 = new Game(); var a6 = g6.Add("p1", mon + "wyrmling_scout", "monster_zone", 0, summonTurn: 0); g6.Add("p2", "trap_guardian_signal", "spell_trap_zone", 0, CardPosition.FaceDownSpellTrap, 0);
            g6.M.CardInstances[g6.M.Players["p2"].SpellTrapZones[0]!] = g6.M.CardInstances[g6.M.Players["p2"].SpellTrapZones[0]!] with { SetOnTurn = g6.M.TurnNumber };
            g6.Do("p1", "enter_battle_phase"); g6.Do("p1", "attack", a6); Check("trap set this turn cannot respond", g6.M.Pending is null && g6.Lp("p2") == 6200);
        }
        { // defense battles
            var g = new Game(); var a = g.Add("p1", mon + "ember_cub", "monster_zone", 0, summonTurn: 0); g.Add("p2", mon + "grove_sentinel", "monster_zone", 0, CardPosition.FaceDownDefense);
            g.Do("p1", "enter_battle_phase"); g.Do("p1", "attack", a, tz: 0);
            Check("attacking weaker defender: attacker takes the difference (1200 vs DEF1600)", g.Lp("p1") == 8000 - 400);
        }
        { // decks
            foreach (var id in new[] { "yugi", "joey", "kaiba", "mai", "pegasus", "pool", "random:30:5:5", "random:40:15:5" })
            {
                var deck = catalog.GetDeck(id);
                var maxCopies = deck.GroupBy(x => x).Max(x => x.Count());
                Check($"deck {id}: size {deck.Count}, max copies {maxCopies}", deck.Count >= 40 && deck.Count <= 60);
            }
            var fd = catalog.GetFusionDeck("kaiba"); Check("fusion deck has 3 fusion monsters", fd.Count == 3 && fd.All(i => catalog.Get(i).FusionMaterials is { Length: > 0 }));
            Check("random 70 cards is invalid", !catalog.IsValidDeck("random:40:20:10") && catalog.IsValidDeck("random:20:10:10"));
        }
        { // packs.json (local, user-built): fixed card lists padded to 40, fusion list, art-free
            var tmp = Path.Combine(Path.GetTempPath(), "ad_packs_" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(tmp);
            File.Copy(Path.Combine(dataDir, "starter_cards.json"), Path.Combine(tmp, "starter_cards.json"));
            var cj = new List<string>();
            for (var i = 0; i < 12; i++) cj.Add($"{{\"id\":\"t_m{i}\",\"name\":\"Test Mon {i}\",\"kind\":\"monster\",\"level\":{(i < 9 ? 4 : 6)},\"attack\":1000,\"defense\":800,\"attribute\":\"DARK\",\"monsterType\":\"Fiend\"}}");
            cj.Add("{\"id\":\"t_s0\",\"name\":\"Test Raise\",\"kind\":\"spell\"}"); cj.Add("{\"id\":\"t_t0\",\"name\":\"Test Wall\",\"kind\":\"trap\"}");
            cj.Add("{\"id\":\"t_f0\",\"name\":\"Test Fusion\",\"kind\":\"monster\",\"level\":7,\"attack\":2500,\"defense\":2000,\"attribute\":\"DARK\",\"monsterType\":\"Fiend\",\"fusionMaterials\":[\"@Fiend\",\"@Fiend\"]}");
            File.WriteAllText(Path.Combine(tmp, "local_pack_cards.json"), "[" + string.Join(",", cj) + "]");
            File.WriteAllText(Path.Combine(tmp, "local_effects.json"), "{\"Test Raise\":\"gain_lp:500\"}");
            File.WriteAllText(Path.Combine(tmp, "packs.json"), "[{\"id\":\"kaiba\",\"name\":\"Kaiba pack\",\"blurb\":\"test\",\"main\":[" + string.Join(",", Enumerable.Range(0, 12).Select(i => $"{{\"id\":\"t_m{i}\",\"qty\":{(i == 0 ? 3 : 1)}}}")) + ",{\"id\":\"t_s0\",\"qty\":2},{\"id\":\"t_t0\"},{\"id\":\"nope\"}],\"fusion\":[\"t_f0\"]}]");
            var pc = CardCatalog.Load(Path.Combine(tmp, "starter_cards.json"));
            Check("pack listed in deck choices and replaces the themed deck", pc.DeckChoices().Count(d => d.Id == "kaiba") == 1 && pc.DeckChoices().First(d => d.Id == "kaiba").Name.StartsWith("Kaiba pack"));
            Check("pack deck id is valid", pc.IsValidDeck("kaiba"));
            var pd = pc.GetDeck("kaiba");
            Check($"pack deck padded to 40 (got {pd.Count}), max 3 copies", pd.Count == 40 && pd.GroupBy(x => x).Max(x => x.Count()) <= 3);
            Check("pack deck keeps its own cards and no unknown ids", pd.All(id => pc.Cards.Any(c => c.Id == id)) && pd.Count(x => x == "t_m0") == 3 && !pd.Contains("t_f0"));
            Check("pack fusion deck comes from the pack", pc.GetFusionDeck("kaiba").SequenceEqual(new[] { "t_f0" }));
            Check("local_effects.json applies to spells", pc.Get("t_s0").EffectId == "gain_lp:500");
            Check("catalog without packs.json still lists themed decks", catalog.DeckChoices().Any(d => d.Id == "kaiba" && d.Name.StartsWith("Kaiba-inspired")));
            Directory.Delete(tmp, true);
        }
        { // effect guessing
            Check("guess draw", CardCatalog.GuessEffect(CardKind.Spell, "Draw 2 cards.") == "draw:2");
            Check("guess fusion", CardCatalog.GuessEffect(CardKind.Spell, "Fusion Summon 1 Fusion Monster from your Fusion Deck.") == "fusion");
            Check("guess negate", CardCatalog.GuessEffect(CardKind.Trap, "When an opponent's monster declares an attack: Negate the attack.") == "negate_attack");
            Check("guess none", CardCatalog.GuessEffect(CardKind.Spell, "Something unusual happens.") is null);
        }
        Console.WriteLine($"\n{pass} passed, {fail} failed");
        return fail == 0 ? 0 : 1;
    }
}
