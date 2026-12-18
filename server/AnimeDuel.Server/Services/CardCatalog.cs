using System.Text.Json;
using System.Text.RegularExpressions;
using AnimeDuel.Server.Domain;
using AnimeDuel.Server.Networking;

namespace AnimeDuel.Server.Services;

public sealed class CardCatalog
{
    private readonly Dictionary<string, CardDefinition> _cards;
    private readonly Dictionary<string, Pack> _packs;
    private CardCatalog(IEnumerable<CardDefinition> cards, IEnumerable<Pack>? packs = null)
    {
        _cards = cards.ToDictionary(c => c.Id, StringComparer.OrdinalIgnoreCase);
        if (_cards.Count == 0) throw new InvalidDataException("The card catalog is empty.");
        _packs = (packs ?? Array.Empty<Pack>()).ToDictionary(p => p.Id, StringComparer.OrdinalIgnoreCase);
    }

    // A fixed card list loaded from data/cards/packs.json (written by tools/build_packs.py). Cards are referenced by id.
    // Main lists are padded up to DeckMin by repeating cards (max 3 copies each); fusion monsters go to the Fusion Deck.
    public sealed record Pack(string Id, string Name, string Blurb, IReadOnlyList<(string Id, int Qty)> Main, IReadOnlyList<string> Fusion);
    public IReadOnlyCollection<Pack> Packs => _packs.Values;

    public IReadOnlyCollection<CardDefinition> Cards => _cards.Values;
    // Fixed tutorial decks (20 cards, may repeat a card many times).
    public static IReadOnlyDictionary<string, string> StarterDecks { get; } = new Dictionary<string, string>
    {
        ["balanced"] = "Balanced Training (20)",
        ["monsters"] = "Monster Rush (20)",
        ["control"] = "Spell & Trap Practice (20)"
    };

    // Character-inspired decks, built from whatever cards are loaded (generic type/attribute/stat rules, no card names).
    // Normal duel size: 40 cards, up to 3 copies of a card.
    public const int DeckMin = 40, DeckMax = 60, MaxCopies = 3;
    private sealed record Theme(string Name, string Blurb, string[] Types, string[] Attributes, bool ByAttack, int Monsters, int Spells, int Traps);
    private static readonly Dictionary<string, Theme> Themes = new()
    {
        ["yugi"] = new("Yugi-inspired", "Spellcasters and warriors, plenty of magic and traps", new[] { "Spellcaster", "Warrior", "Fairy" }, new[] { "LIGHT", "DARK" }, false, 16, 14, 10),
        ["joey"] = new("Joey-inspired", "Warriors, beasts and dragons, lots of traps", new[] { "Warrior", "Beast-Warrior", "Beast", "Dragon", "Machine" }, Array.Empty<string>(), false, 20, 8, 12),
        ["kaiba"] = new("Kaiba-inspired", "Dragons and machines, hardest hitters first", new[] { "Dragon", "Machine" }, new[] { "LIGHT", "DARK" }, true, 22, 10, 8),
        ["mai"] = new("Mai-inspired", "Winged beasts, fairies and trap tricks", new[] { "Winged Beast", "Fairy", "Beast", "Plant" }, new[] { "WIND", "LIGHT" }, false, 18, 8, 14),
        ["pegasus"] = new("Pegasus-inspired", "Fiends, zombies and spellcasters, spell-heavy", new[] { "Fiend", "Zombie", "Spellcaster" }, new[] { "DARK" }, false, 16, 16, 8)
    };

    public IEnumerable<(string Id, string Name, string Blurb, int Size)> DeckChoices()
    {
        foreach (var d in StarterDecks) yield return (d.Key, d.Value, "Fixed tutorial deck", 20);
        foreach (var p in _packs.Values) yield return (p.Id, p.Name + " (40)", p.Blurb, DeckMin);
        foreach (var t in Themes.Where(t => !_packs.ContainsKey(t.Key))) yield return (t.Key, t.Value.Name + " (40)", t.Value.Blurb, DeckMin);
        yield return ("pool", "Random pool (40)", "20 monsters / 10 spells / 10 traps picked at random", DeckMin);
        yield return ("random", "Random - you pick the numbers", "Choose how many monsters, spells and traps (40-60 total)", DeckMin);
    }

    // random:M:S:T carries the player's chosen counts.
    public bool IsValidDeck(string? deckId)
    {
        if (string.IsNullOrEmpty(deckId)) return true;
        if (StarterDecks.ContainsKey(deckId) || _packs.ContainsKey(deckId) || Themes.ContainsKey(deckId) || deckId == "pool") return true;
        return TryParseRandom(deckId, out _, out _, out _);
    }
    private static bool TryParseRandom(string id, out int m, out int s, out int t)
    {
        m = s = t = 0;
        var parts = id.Split(':');
        if (parts.Length != 4 || parts[0] != "random") return false;
        if (!int.TryParse(parts[1], out m) || !int.TryParse(parts[2], out s) || !int.TryParse(parts[3], out t)) return false;
        return m >= 0 && s >= 0 && t >= 0 && m + s + t >= DeckMin && m + s + t <= DeckMax;
    }

    public IReadOnlyList<string> GetDeck(string deckId)
    {
        if (TryParseRandom(deckId, out var rm, out var rs, out var rt)) return BuildDeck(rm, rs, rt, null);
        if (_packs.TryGetValue(deckId, out var pack)) return BuildPackDeck(pack);
        if (Themes.TryGetValue(deckId, out var theme)) return BuildDeck(theme.Monsters, theme.Spells, theme.Traps, theme);
        return deckId switch
        {
            "balanced" => Enumerable.Repeat("monster_training_swordsman", 12).Concat(Enumerable.Repeat("spell_quick_recovery", 4)).Concat(Enumerable.Repeat("trap_guardian_signal", 4)).ToArray(),
            "monsters" => Enumerable.Repeat("monster_training_swordsman", 16).Concat(Enumerable.Repeat("spell_quick_recovery", 2)).Concat(Enumerable.Repeat("trap_guardian_signal", 2)).ToArray(),
            "control" => Enumerable.Repeat("monster_training_swordsman", 8).Concat(Enumerable.Repeat("spell_quick_recovery", 6)).Concat(Enumerable.Repeat("trap_guardian_signal", 6)).ToArray(),
            "pool" => BuildDeck(20, 10, 10, null),
            _ => throw new KeyNotFoundException($"Unknown starter deck: {deckId}")
        };
    }
    public CardDefinition Get(string id) => _cards.TryGetValue(id, out var card) ? card : throw new KeyNotFoundException($"Unknown card definition: {id}");

    // Builds a deck of the requested size. About a quarter of the monsters are Level 5+ (they need tributes).
    // Candidates are ranked (theme match first, then random); each card gets up to 3 copies, cycling through
    // roughly the best half of the candidates so decks have a few repeated cards and some variety.
    private IReadOnlyList<string> BuildDeck(int monsters, int spells, int traps, Theme? theme)
    {
        var deck = new List<string>();
        var high = Math.Min(monsters / 4, _cards.Values.Count(c => c.Kind == CardKind.Monster && (c.Level ?? 0) >= 5 && c.FusionMaterials is null));
        deck.AddRange(Pick(c => c.Kind == CardKind.Monster && (c.Level ?? 99) <= 4 && c.FusionMaterials is null, monsters - high, theme));
        deck.AddRange(Pick(c => c.Kind == CardKind.Monster && (c.Level ?? 0) >= 5 && c.FusionMaterials is null, high, theme));
        var fusionSpells = _cards.Values.Where(c => c.Kind == CardKind.Spell && MatchEngine.ParseEffect(c.EffectId).Name == "fusion").ToList();
        var hasFusion = _cards.Values.Any(c => c.FusionMaterials is { Length: > 0 });
        var fusionCount = hasFusion && fusionSpells.Count > 0 ? Math.Min(2, spells) : 0;
        if (fusionCount > 0) deck.AddRange(Enumerable.Repeat(fusionSpells[Random.Shared.Next(fusionSpells.Count)].Id, fusionCount));
        deck.AddRange(Pick(c => c.Kind == CardKind.Spell && !fusionSpells.Contains(c), spells - fusionCount, null));
        deck.AddRange(Pick(c => c.Kind == CardKind.Trap, traps, null));
        return deck;
    }

    // Pack deck: the pack's own cards first, then extra copies (low-level monsters, spells, traps, then big monsters) until 40.
    private IReadOnlyList<string> BuildPackDeck(Pack pack)
    {
        var deck = new List<string>();
        var copies = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var (id, qty) in pack.Main)
            for (var i = 0; i < Math.Min(qty, MaxCopies) && deck.Count < DeckMax; i++) { deck.Add(id); copies[id] = copies.GetValueOrDefault(id) + 1; }
        int Rank(string id) { var c = _cards[id]; return c.Kind == CardKind.Monster ? ((c.Level ?? 0) <= 4 ? 0 : 3) : c.Kind == CardKind.Spell ? 1 : 2; }
        var order = pack.Main.Select(m => m.Id).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(Rank).ToList();
        for (var added = true; deck.Count < DeckMin && added;)
        {
            added = false;
            foreach (var id in order)
            {
                if (deck.Count >= DeckMin) break;
                if (copies.GetValueOrDefault(id) >= MaxCopies) continue;
                deck.Add(id); copies[id] = copies.GetValueOrDefault(id) + 1; added = true;
            }
        }
        return deck;
    }

    // Up to 3 fusion monsters for decks that can use them (themed, pool and random decks).
    public IReadOnlyList<string> GetFusionDeck(string deckId)
    {
        if (StarterDecks.ContainsKey(deckId)) return Array.Empty<string>();
        if (_packs.TryGetValue(deckId, out var pack)) return pack.Fusion;
        return _cards.Values.Where(c => c.Kind == CardKind.Monster && c.FusionMaterials is { Length: > 0 })
            .OrderBy(_ => Random.Shared.Next()).Take(3).Select(c => c.Id).ToList();
    }

    private List<string> Pick(Func<CardDefinition, bool> filter, int count, Theme? theme)
    {
        var all = _cards.Values.Where(filter).ToList();
        if (all.Count == 0 || count <= 0) return new List<string>();
        double Score(CardDefinition c)
        {
            var sc = Random.Shared.NextDouble();
            if (theme is not null)
            {
                if (theme.Types.Any(t => string.Equals(t, c.MonsterType, StringComparison.OrdinalIgnoreCase))) sc += 2;
                if (theme.Attributes.Any(a => string.Equals(a, c.Attribute, StringComparison.OrdinalIgnoreCase))) sc += 0.7;
                if (theme.ByAttack) sc += (c.Attack ?? 0) / 1000.0;
            }
            return sc;
        }
        var ranked = all.OrderByDescending(Score).ToList();
        var window = ranked.Take(Math.Min(ranked.Count, Math.Max(1, (count + 1) / 2))).ToList();
        var result = new List<string>();
        var copies = new Dictionary<string, int>();
        for (var pass = 0; result.Count < count && pass < 200; pass++)
        {
            var pool = pass < MaxCopies ? window : ranked;
            foreach (var c in pool)
            {
                if (result.Count >= count) break;
                var n = copies.GetValueOrDefault(c.Id);
                if (n >= MaxCopies && pass < 3 * MaxCopies) continue;
                copies[c.Id] = n + 1; result.Add(c.Id);
            }
        }
        return result;
    }

    // Best-effort effect guess from printed text, used only for cards that have no effectId and no entry in effects.json.
    // The patterns are generic wording ("Draw 2 cards", "Negate the attack"), not card names.
    private static readonly (Regex Pattern, CardKind Kind, Func<Match, string> Effect)[] Guesses =
    {
        (new(@"fusion summon", RegexOptions.IgnoreCase), CardKind.Spell, _ => "fusion"),
        (new(@"draw (\d+|one|two|three) cards?", RegexOptions.IgnoreCase), CardKind.Spell, m => "draw:" + Num(m.Groups[1].Value)),
        (new(@"destroy all monsters your opponent controls", RegexOptions.IgnoreCase), CardKind.Spell, _ => "destroy_all_opp_monsters"),
        (new(@"destroy all monsters on the field", RegexOptions.IgnoreCase), CardKind.Spell, _ => "destroy_all_monsters"),
        (new(@"destroy all spell(?: and |/)trap cards your opponent controls", RegexOptions.IgnoreCase), CardKind.Spell, _ => "destroy_opp_spelltraps"),
        (new(@"destroy 1 monster your opponent controls", RegexOptions.IgnoreCase), CardKind.Spell, _ => "destroy_target"),
        (new(@"inflicts? (\d+) damage to your opponent", RegexOptions.IgnoreCase), CardKind.Spell, m => "burn:" + m.Groups[1].Value),
        (new(@"(?:gain|increase your life points by) (\d+)(?: life points)?", RegexOptions.IgnoreCase), CardKind.Spell, m => "gain_lp:" + m.Groups[1].Value),
        (new(@"special summon 1 .*monster.* from (?:either|your|the) graveyard", RegexOptions.IgnoreCase), CardKind.Spell, _ => "revive"),
        (new(@"gains? (\d+) atk until the end of (?:this|the) turn", RegexOptions.IgnoreCase), CardKind.Spell, m => "boost_atk:" + m.Groups[1].Value),
        (new(@"negate the attack", RegexOptions.IgnoreCase), CardKind.Trap, _ => "negate_attack"),
        (new(@"destroy all attack position monsters your opponent controls", RegexOptions.IgnoreCase), CardKind.Trap, _ => "destroy_all_attackers"),
        (new(@"destroy the attacking monster", RegexOptions.IgnoreCase), CardKind.Trap, _ => "destroy_attacker"),
        (new(@"reduce (?:the )?(?:battle )?damage.*?(\d+)", RegexOptions.IgnoreCase), CardKind.Trap, m => "reduce_damage:" + m.Groups[1].Value)
    };
    private static string Num(string s) => s.ToLowerInvariant() switch { "one" => "1", "two" => "2", "three" => "3", _ => s };

    public static string? GuessEffect(CardKind kind, string? text)
    {
        if (kind == CardKind.Monster || string.IsNullOrWhiteSpace(text)) return null;
        foreach (var g in Guesses)
        {
            if (g.Kind != kind) continue;
            var m = g.Pattern.Match(text);
            if (m.Success) return g.Effect(m);
        }
        return null;
    }

    private static bool IsUsable(CardJson c, out CardKind kind)
    {
        kind = CardKind.Monster;
        if (string.IsNullOrWhiteSpace(c.Id) || string.IsNullOrWhiteSpace(c.Name)) return false;
        if (c.Name.StartsWith("Untitled Card", StringComparison.OrdinalIgnoreCase)) return false;
        if (c.NeedsReview == true) return false;
        if (!Enum.TryParse(c.Kind, true, out kind)) return false;
        if (kind == CardKind.Monster && (c.Level is null || c.Attack is null || c.Defense is null)) return false;
        return true;
    }

    private static CardDefinition ToDefinition(CardJson c, CardKind kind) => new(c.Id, c.Name, kind,
        kind == CardKind.Monster ? c.Level : null, kind == CardKind.Monster ? c.Attack : null, kind == CardKind.Monster ? c.Defense : null,
        c.Attribute, c.MonsterType, c.EffectId, c.Description ?? c.PrintedEffectText ?? "", c.FusionMaterials);

    // Loads starter_cards.json (required) plus every other *.json card file in the same folder (optional).
    // Extra files may use the importer schema (printedEffectText, needsReview, artwork ...). Artwork keys are ignored.
    public static CardCatalog Load(string path)
    {
        if (!File.Exists(path)) throw new FileNotFoundException("Starter card data was not found.", path);
        var raw = JsonSerializer.Deserialize<List<CardJson>>(File.ReadAllText(path), JsonDefaults.Options)
            ?? throw new InvalidDataException("Starter card data is invalid.");
        var cards = new Dictionary<string, CardDefinition>(StringComparer.OrdinalIgnoreCase);
        foreach (var c in raw) cards[c.Id] = new CardDefinition(c.Id, c.Name, Enum.Parse<CardKind>(c.Kind, true), c.Level, c.Attack, c.Defense, c.Attribute, c.MonsterType, c.EffectId, c.Description ?? c.PrintedEffectText ?? "");
        var dir = Path.GetDirectoryName(path) ?? ".";
        foreach (var extra in Directory.GetFiles(dir, "*.json").Where(f => !string.Equals(Path.GetFileName(f), Path.GetFileName(path), StringComparison.OrdinalIgnoreCase)).OrderBy(f => f))
        {
            try
            {
                var more = JsonSerializer.Deserialize<List<CardJson>>(File.ReadAllText(extra), JsonDefaults.Options) ?? new List<CardJson>();
                foreach (var c in more)
                    if (IsUsable(c, out var kind) && !cards.ContainsKey(c.Id)) cards[c.Id] = ToDefinition(c, kind);
            }
            catch (JsonException) { /* ignore files that are not card lists */ }
        }
        var overrides = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var effectsFile = Path.Combine(dir, "effects.json");
        if (File.Exists(effectsFile))
        {
            try { overrides = new Dictionary<string, string>(JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(effectsFile), JsonDefaults.Options) ?? new(), StringComparer.OrdinalIgnoreCase); }
            catch (JsonException) { }
        }
        var localEffects = Path.Combine(dir, "local_effects.json");
        if (File.Exists(localEffects))
        {
            try { foreach (var kv in JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(localEffects), JsonDefaults.Options) ?? new()) overrides.TryAdd(kv.Key, kv.Value); }
            catch (JsonException) { }
        }
        foreach (var key in cards.Keys.ToList())
        {
            var c = cards[key];
            if (c.Kind == CardKind.Monster) continue;
            string? effect = overrides.TryGetValue(c.Id, out var o) ? o : overrides.TryGetValue(c.Name, out var o2) ? o2 : c.EffectId;
            effect ??= GuessEffect(c.Kind, c.Description);
            if (!string.Equals(effect, c.EffectId, StringComparison.Ordinal)) cards[key] = c with { EffectId = effect };
        }
        return new CardCatalog(cards.Values, LoadPacks(Path.Combine(dir, "packs.json"), cards));
    }

    private sealed record PackJson(string Id, string Name, string? Blurb, List<PackEntry>? Main, List<string>? Fusion);
    private sealed record PackEntry(string Id, int Qty = 1);

    // Optional. Entries that point at unknown card ids are dropped with a console warning; a pack needs at least 10 cards left.
    private static List<Pack> LoadPacks(string file, Dictionary<string, CardDefinition> cards)
    {
        var result = new List<Pack>();
        if (!File.Exists(file)) return result;
        List<PackJson>? raw;
        try { raw = JsonSerializer.Deserialize<List<PackJson>>(File.ReadAllText(file), JsonDefaults.Options); }
        catch (JsonException) { Console.WriteLine("packs.json is not valid JSON, ignoring it."); return result; }
        foreach (var p in raw ?? new())
        {
            if (string.IsNullOrWhiteSpace(p.Id) || string.IsNullOrWhiteSpace(p.Name)) continue;
            var main = new List<(string, int)>();
            foreach (var e in p.Main ?? new())
            {
                if (cards.TryGetValue(e.Id ?? "", out var def) && def.FusionMaterials is null) main.Add((def.Id, Math.Clamp(e.Qty, 1, MaxCopies)));
                else Console.WriteLine($"packs.json: pack '{p.Id}' skips unknown card '{e.Id}'.");
            }
            var fusion = (p.Fusion ?? new()).Where(id => cards.TryGetValue(id, out var d) && d.FusionMaterials is { Length: > 0 }).Select(id => cards[id].Id).ToList();
            if (main.Sum(m => m.Item2) < 10) { Console.WriteLine($"packs.json: pack '{p.Id}' has too few usable cards, ignoring it."); continue; }
            result.Add(new Pack(p.Id.ToLowerInvariant(), p.Name, p.Blurb ?? "", main, fusion));
        }
        return result;
    }

    private sealed record CardJson(string Id, string Name, string Kind, int? Level, int? Attack, int? Defense,
        string? Attribute, string? MonsterType, string? EffectId, string? Description, string? PrintedEffectText = null, bool? NeedsReview = null, string[]? FusionMaterials = null);
}
