# Credits – third-party art

Every pack below is **CC0 1.0** (public domain dedication): no attribution is required, but it is given here
gladly. Only the files the game uses are in the repo, under `godot/assets/<pack>/`, each folder with the pack's own
licence file. Nothing paid, nothing non-CC0 (CLAUDE.md, D89–D91). Total under `godot/assets/`: 0.07 MB (73,513 bytes in 70 files) including Godot's `.import` files (budget 5 MB).

| Pack | Author | Version / date | Where it was downloaded | Licence | In the repo |
| --- | --- | --- | --- | --- | --- |
| Tiny Town | Kenney (kenney.nl) | 1.1, 2023-01-11 | https://opengameart.org/content/tiny-town (`kenney_tiny-town.zip`); home: https://kenney.nl/assets/tiny-town | CC0 | `godot/assets/tiny-town/` – `tilemap_packed.png`, `License.txt` |
| Tiny Farm | Kenney | 1.0, 2026-07-01 | https://opengameart.org/content/tiny-farm (`kenney_tiny-farm.zip`) | CC0 | `godot/assets/tiny-farm/` – `tilemap_packed.png`, `License.txt` |
| Tiny Dungeon | Kenney | 1.0, 2022-07-05 | https://opengameart.org/content/tiny-dungeon (`kenney_tinydungeon.zip`); home: https://kenney.nl/assets/tiny-dungeon | CC0 | `godot/assets/tiny-dungeon/` – `tilemap_packed.png`, `License.txt` |
| Emotes Pack | Kenney | 2018-07-08 (no version number) | https://opengameart.org/content/emotes-pack (`kenney_emotesPack.zip`) | CC0 | `godot/assets/emotes-pack/` – 8 `emote_*.png` (pixel style 1), `License.txt` |
| Pixel UI pack | Kenney, with Lynn Evers | 2015-03-27 (no version number) | https://opengameart.org/content/pixel-ui-pack-750-assets (`PixelUIpack.zip`) | CC0 | `godot/assets/pixel-ui-pack/` – `ui/*.png` (19 files: 9-slice panels and buttons, toggles, arrows, bars; cut from the pack and scaled 2× by `tools/ui-art/make_ui_art.py`), `tan.png` (art spike only), `License.txt` |
| Kenney Fonts (KenPixel) | Kenney | 2011 (OpenGameArt upload) | https://opengameart.org/content/kenney-fonts (`ken_fonts.zip`) | CC0 | `godot/assets/kenney-fonts/` – `kenpixel.ttf` (numbers and short titles), `License.txt` |

kenney.nl refused scripted downloads (HTTP 403), so the Kenney packs came from Kenney's own uploads on OpenGameArt;
the licence files inside the zips are the ones copied. Ninja Adventure (Pixel-boy and AAA, CC0,
https://pixel-boy.itch.io/ninja-adventure-asset-pack) was the G0 comparison pack: its files were removed in G1 once
the Tiny family was confirmed (D90, D91); only the G0 comparison screenshots in `docs/screenshots/v0.3-spike/` still
show it.

Two tiles the family lacks are drawn in code, not taken from any pack (`godot/Scripts/Art/GeneratedArt.cs`): the
river's water and a lit window that fits Tiny Town's house wall. Which file and tile each game thing uses is listed
in `godot/art/catalog.json` (the sprite catalog, D91).

The app icon and boot splash (`godot/icon.png`, `godot/icon.ico`: the halo over a lightning-bolt exclamation mark) were
drawn for this game after its logo; they come from no pack and are part of the game (MIT, like the code).

Since G4 the game uses every pack above: the Tiny family for the world and its people, the Emotes Pack for balloons
(G3), and the Pixel UI pack for every panel, card, button, toggle and bar through one theme,
`godot/art/ui_theme.tres` (D94). The UI files are the pack's own pixels – "9-Slice/Ancient" brown, tan and grey,
"9-Slice/Colored" red and sheet tiles for the toggles, arrows and bars – cut and scaled 2× (nearest) by
`tools/ui-art/make_ui_art.py`, which rebuilds them from the unzipped pack (kept outside the repo). KenPixel draws
numbers and short titles (top-bar values, section headers, map badge numbers, the Verdict title). Prose stays in
Godot's built-in default font, which ships with the engine (no file in the repo): every font in Kenney Fonts draws
its lowercase letters as capitals, so none suits running text, and no other font was added.

Support the authors: https://kenney.nl/support
