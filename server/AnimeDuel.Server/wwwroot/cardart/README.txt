Card images go here (your own local files; this folder's contents are gitignored).
Name each image after the card's "id" in data/cards/*.json, e.g. lob002.bmp
  <id>.bmp        full card (200x290): phone hand/preview/inspect and the Godot battlefield
  <id>_mini.bmp   small card: phone play mat (falls back to the full image if missing)
Supported: .bmp .png .jpg .jpeg .webp. tools/build_packs.py copies both from your folders.
Cards without an image use the generated placeholder art.
