#!/usr/bin/env python3
"""Build the local character packs from your own files. Nothing this writes is meant for git.

Inputs (all on your PC):
  --xlsx     yugioh_character_packs.xlsx   (one sheet per character: Card Name, Qty, Category, Type, Attribute, Level, ATK, DEF)
  --list     list_card.txt                 (name -> bmp file list from your extractor)
  --mapping  card_mapping.json             (which bmp files exist as full / mini)
Optional:
  --art-full DIR   folder with the 200x290 BMPs; matching files are COPIED to the server's cardart folder
  --art-mini DIR   folder with the small BMPs (used on the phone's play mat); copied as <id>_mini.bmp.
                   If you leave it out, a sibling folder called "mini" next to --art-full is tried.

Outputs:
  data/cards/local_pack_cards.json   card definitions (id = bmp file name without extension, e.g. lob002)
  data/cards/packs.json              the packs shown in the join screen
  data/cards/local_effects.json      effect ids for the few spells/traps the engine can already run
  server/AnimeDuel.Server/wwwroot/cardart/<id>.bmp        (only with --art-full)  full card: phone hand/preview + Godot
  server/AnimeDuel.Server/wwwroot/cardart/<id>_mini.bmp   (only with --art-mini)  small card: phone play mat

Usage (from the repo root):
  pip install openpyxl
  python tools/build_packs.py --xlsx "D:\\...\\yugioh_character_packs.xlsx" --list "D:\\...\\list_card.txt" \
      --mapping "D:\\YuGiOh project\\carti\\card_mapping.json" --art-full "D:\\YuGiOh project\\Data Joey\\card"
"""
import argparse, json, re, shutil, sys
from collections import defaultdict
from pathlib import Path

try:
    import openpyxl
except ImportError:
    sys.exit("Please run:  pip install openpyxl")

# Spelling differences between the spreadsheet and the game's own list.
ALIASES = {
    "Red-Eyes Black Dragon": "Red-Eyes B. Dragon",
    "Snake Hair": "The Snake Hair",
    "Crush Card Virus": "Crush Card",
}
# Effects the engine can already run (exact card name -> effect id). Everything else loads as "effect not implemented".
EFFECTS = {
    "Monster Reborn": "revive",
    "Polymerization": "fusion",
    "Mirror Force": "destroy_all_attackers",
}
# Fusion monsters: materials by name, or "@Type" / "@ATTRIBUTE" when the exact card is not in that pack.
FUSIONS = {
    "Blue-Eyes Ultimate Dragon": ["Blue-Eyes White Dragon"] * 3,
    "Flame Swordsman": ["@Spellcaster", "@Dragon"],
    "Thousand-Eyes Restrict": ["Relinquished", "@Spellcaster"],
    "Bickuribox": ["@Fiend", "@Fiend"],
}
BLURB_MAX = 90

def norm(s):
    return re.sub(r"[^a-z0-9]", "", str(s).lower())

def slug(s):
    return "pk_" + re.sub(r"[^a-z0-9]+", "_", str(s).lower()).strip("_")

def read_list(path):
    lines = Path(path).read_text(encoding="utf-8", errors="replace").split("\n")
    out = defaultdict(list)  # normalized name -> [file stems]
    i = 0
    while i + 2 < len(lines):
        if lines[i].startswith("//") and re.match(r"//\s+\d{4}:\[", lines[i + 1]):
            name, f = lines[i][2:].strip(), lines[i + 2].strip().lower()
            if name and f.endswith(".bmp") and f != "token_sl.bmp":
                out[norm(name)].append(f[:-4])
            i += 3
        else:
            i += 1
    return out

def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--xlsx", required=True); ap.add_argument("--list", required=True); ap.add_argument("--mapping", required=True)
    ap.add_argument("--art-full"); ap.add_argument("--art-mini"); ap.add_argument("--out", default="data/cards")
    ap.add_argument("--cardart", default="server/AnimeDuel.Server/wwwroot/cardart")
    a = ap.parse_args()

    names = read_list(a.list)
    mapping = json.load(open(a.mapping, encoding="utf-8"))
    wb = openpyxl.load_workbook(a.xlsx)
    summary = {r[0]: r[1] for r in wb["Summary"].iter_rows(values_only=True) if r[0]}
    cards, packs, effects, problems = {}, [], {}, []
    copy_list = []

    def resolve(name):
        key = norm(ALIASES.get(name, name))
        for stem in names.get(key, []):
            m = mapping.get(stem)
            if m and (m.get("full") or m.get("mini")):
                return stem
        return None

    for ws in wb.worksheets[1:]:
        rows = [r for r in list(ws.iter_rows(values_only=True))[1:] if r and r[0]]
        theme = summary.get(ws.title, "")
        main, fusion = [], []
        for r in rows:
            name, qty, cat, typ, attr, lvl, atk, dfn = (r + (None,) * 8)[:8]
            stem = resolve(name)
            cid = stem or slug(name)
            if not stem:
                problems.append(f"{ws.title}: '{name}' has no image in your list/mapping (text-only card)")
            kind = str(cat).lower()
            if cid not in cards:
                c = {"id": cid, "name": name, "kind": kind}
                if kind == "monster":
                    c.update(level=int(lvl), attack=int(atk), defense=int(dfn), attribute=str(attr), monsterType=str(typ).split(" / ")[0],
                             description=f"{typ}. ATK {atk} / DEF {dfn}.")
                    if name in FUSIONS:
                        c["fusionMaterials"] = FUSIONS[name]
                        c["description"] = f"{typ}. " + " + ".join(m.lstrip("@") if m.startswith("@") else f'"{m}"' for m in FUSIONS[name]) + ". Can only be Special Summoned by Fusion Summon."
                else:
                    c["description"] = str(typ)
                    if name in EFFECTS:
                        effects[name] = EFFECTS[name]
                cards[cid] = c
                if stem:
                    copy_list.append(stem)
            if name in FUSIONS and "fusionMaterials" in cards[cid]:
                fusion.append(cid)
            else:
                main.append({"id": cid, "qty": min(int(qty or 1), 3)})
        packs.append({"id": ws.title.lower(), "name": f"{ws.title} pack", "blurb": str(theme)[:BLURB_MAX], "main": main, "fusion": fusion})

    out = Path(a.out); out.mkdir(parents=True, exist_ok=True)
    (out / "local_pack_cards.json").write_text(json.dumps(list(cards.values()), indent=1, ensure_ascii=False), encoding="utf-8")
    (out / "packs.json").write_text(json.dumps(packs, indent=1, ensure_ascii=False), encoding="utf-8")
    (out / "local_effects.json").write_text(json.dumps(effects, indent=1, ensure_ascii=False), encoding="utf-8")
    print(f"cards: {len(cards)}  packs: {len(packs)}  with image: {len(copy_list)}")
    for p in packs:
        n = sum(x['qty'] for x in p['main'])
        print(f"  {p['id']:8} {len(p['main'])} unique, {n} cards + {len(p['fusion'])} fusion (padded to 40 by the server)")

    def copy_art(src_dir, suffix, label):
        dst = Path(a.cardart); dst.mkdir(parents=True, exist_ok=True)
        src = Path(src_dir); done = 0
        for stem in copy_list:
            for cand in (src / f"{stem}.bmp", src / f"{stem.upper()}.bmp", src / f"{stem}.BMP"):
                if cand.exists():
                    shutil.copyfile(cand, dst / f"{stem}{suffix}.bmp"); done += 1; break
            else:
                problems.append(f"{label}: no file for {stem} in {src}")
        print(f"copied {done} {label} images to {dst}")

    if a.art_full:
        copy_art(a.art_full, "", "full")
        mini_dir = a.art_mini
        if not mini_dir:
            guess = Path(a.art_full).parent / "mini"
            if guess.is_dir():
                mini_dir = str(guess); print(f"using mini folder {guess}")
        if mini_dir:
            copy_art(mini_dir, "_mini", "mini")
        else:
            problems.append("mini: no --art-mini folder given (the phone mat will show the full card instead)")
    elif a.art_mini:
        copy_art(a.art_mini, "_mini", "mini")
    for p in problems:
        print("note:", p)

if __name__ == "__main__":
    main()
