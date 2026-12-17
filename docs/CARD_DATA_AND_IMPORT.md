# Card data and later import

## Data-driven card model

Card definition and duel instance are separate.

Card definition:
- stable ID;
- printed name;
- card kind and subtype;
- level, ATK, DEF, attribute and monster type;
- printed effect text;
- effect handler ID;
- historical ruleset/card-pool availability;
- optional local artwork/audio keys.

Card instance:
- unique match instance ID;
- definition ID;
- owner and controller;
- current zone and position;
- face-up/face-down visibility;
- temporary modifiers and status flags.

## Effects

Do not execute arbitrary scripts embedded in card data. Use a server-side registry of tested effect handlers. The card definition references an `effectId`; handler validates costs, targets and timing, then emits deterministic state changes.

## Later asset import

Build the game now with original placeholder art and sample test cards. Later, a local import tool can scan user-provided game assets and map them to card definitions/artwork/audio. The importer must inspect actual files before assuming archive formats. Do not include proprietary assets in this repository or distribute extracted files.
