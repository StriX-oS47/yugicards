"""Preview which cards the Anime Duel server will load from data/cards/*.json.

Usage (from the repository root):
    python tools/preview_cards.py                 # checks every JSON in data/cards
    python tools/preview_cards.py path/to/file.json

It mirrors the server's rules (server/AnimeDuel.Server/Services/CardCatalog.cs). Artwork keys are ignored.
"""
import json, random, sys
from collections import Counter
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
CARDS = ROOT / "data" / "cards"
STARTER = "starter_cards.json"
KINDS = {"monster", "spell", "trap"}

def usable(c):
    if not c.get("id") or not c.get("name"): return "missing id/name"
    if str(c["name"]).lower().startswith("untitled card"): return "untitled placeholder"
    if c.get("needsReview") is True: return "needsReview=true"
    kind = str(c.get("kind", "")).lower()
    if kind not in KINDS: return "unknown kind '%s'" % c.get("kind")
    if kind == "monster" and (c.get("level") is None or c.get("attack") is None or c.get("defense") is None):
        return "monster without level/ATK/DEF"
    return None

def text_of(c): return c.get("description") or c.get("printedEffectText") or ""

def main():
    files = [Path(a) for a in sys.argv[1:]] or sorted(CARDS.glob("*.json"))
    cards, skipped, seen = [], Counter(), set()
    # starter first so its ids win, like the server
    files.sort(key=lambda f: (f.name != STARTER, f.name))
    for f in files:
        try: data = json.loads(f.read_text(encoding="utf-8"))
        except Exception as e:
            print("!! %s is not a valid card list (%s) - the server ignores it" % (f.name, e)); continue
        if not isinstance(data, list): print("!! %s is not a list - ignored" % f.name); continue
        n = 0
        for c in data:
            why = None if f.name == STARTER else usable(c)
            if why: skipped[why] += 1; continue
            if c["id"].lower() in seen: skipped["duplicate id"] += 1; continue
            seen.add(c["id"].lower()); cards.append(c); n += 1
        print("%-34s %5d entries -> %5d loaded" % (f.name, len(data), n))
    by_kind = Counter(str(c["kind"]).lower() for c in cards)
    mons = [c for c in cards if str(c["kind"]).lower() == "monster"]
    easy = [c for c in mons if c["level"] <= 4]
    print("\nLoaded %d cards: %s" % (len(cards), dict(by_kind)))
    print("Monsters playable now (Level <= 4): %d   needing tributes (not supported yet): %d" % (len(easy), len(mons) - len(easy)))
    if skipped:
        print("Skipped:"); [print("  %5d  %s" % (v, k)) for k, v in skipped.most_common()]
    print("\nSample of loaded cards:")
    print("  %-34s %-7s %-3s %-11s %s" % ("name", "kind", "lv", "atk/def", "attribute / type"))
    for c in random.Random(1).sample(cards, min(12, len(cards))):
        k = str(c["kind"]).lower()
        stats = "%s/%s" % (c.get("attack"), c.get("defense")) if k == "monster" else "-"
        print("  %-34s %-7s %-3s %-11s %s" % (str(c["name"])[:34], k, c.get("level") or "-", stats, " / ".join(x for x in (c.get("attribute"), c.get("monsterType")) if x)))
    pool = [c for c in cards if c["id"] not in ("monster_training_swordsman", "spell_quick_recovery", "trap_guardian_signal")]
    m = [c for c in pool if str(c["kind"]).lower() == "monster" and c["level"] <= 4]
    s = [c for c in pool if str(c["kind"]).lower() == "spell"]; t = [c for c in pool if str(c["kind"]).lower() == "trap"]
    r = random.Random()
    deck = r.sample(m, min(12, len(m))) + r.sample(s, min(4, len(s))) + r.sample(t, min(4, len(t)))
    print("\nSample 'Local Card Pool' deck (%d cards; the server needs at least 10 or falls back to the starter deck):" % len(deck))
    for c in deck: print("  -", c["name"])
    print("\nNote: spell/trap effects are not implemented yet - they can be Set and activated but only the 3 starter effects do anything.")

if __name__ == "__main__": main()
