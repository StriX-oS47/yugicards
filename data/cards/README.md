# Card data

This repository intentionally does not invent replacement cards and present them as original Power of Chaos cards.

For development, use clearly labelled temporary test fixtures that are not represented as canonical card-pool data. The production card database will be populated after the target historical card pool is verified. Card artwork and audio are loaded through local asset keys and are not redistributed in this repository.

## Loading your own card files (v0.16)

Any `*.json` file in this folder (other than `starter_cards.json`) is loaded by the server at startup. Fields used: `id`, `name`, `kind` (monster/spell/trap), `level`, `attack`, `defense`, `attribute`, `monsterType`, `effectId`, and `description` or `printedEffectText`. Entries with `needsReview: true`, names starting with `Untitled Card`, or monsters missing level/ATK/DEF are skipped. Artwork keys are ignored by the server; card art is shown on the phone from `server/AnimeDuel.Server/wwwroot/cardart/<id>.png` (or .jpg/.webp/.bmp). Preview with `python tools/preview_cards.py`.

## Effects (v0.16)
Spell effect ids: `gain_lp:N`, `burn:N`, `draw:N`, `destroy_all_monsters`, `destroy_all_opp_monsters`, `destroy_opp_spelltraps`, `destroy_target`, `boost_atk:N`, `revive`, `fusion`.
Trap effect ids (used when the opponent attacks): `negate_attack`, `destroy_attacker`, `destroy_all_attackers`, `reduce_damage:N`.
Give a card one with `"effectId"` in its JSON, or map it in `data/cards/effects.json`:
`{ "some_card_id": "draw:2", "Exact Card Name": "negate_attack" }`
Fusion monsters add `"fusionMaterials": ["card_id", "Exact Name", "@Dragon", "@FIRE"]`.
Cards with no matching effect load fine; the phone marks them "effect not implemented".
