# Credits – third-party art

Every pack below is **CC0 1.0** (public domain dedication): no attribution is required, but it is given here
gladly. Only the files the game uses are in the repo, under `godot/assets/<pack>/`, each folder with the pack's own
licence file. Nothing paid, nothing non-CC0 (CLAUDE.md, D89–D91). Total under `godot/assets/`: 0.05 MB (51,576 bytes in 32 files) including Godot's `.import` files (budget 5 MB).

| Pack | Author | Version / date | Where it was downloaded | Licence | In the repo |
| --- | --- | --- | --- | --- | --- |
| Tiny Town | Kenney (kenney.nl) | 1.1, 2023-01-11 | https://opengameart.org/content/tiny-town (`kenney_tiny-town.zip`); home: https://kenney.nl/assets/tiny-town | CC0 | `godot/assets/tiny-town/` – `tilemap_packed.png`, `License.txt` |
| Tiny Farm | Kenney | 1.0, 2026-07-01 | https://opengameart.org/content/tiny-farm (`kenney_tiny-farm.zip`) | CC0 | `godot/assets/tiny-farm/` – `tilemap_packed.png`, `License.txt` |
| Tiny Dungeon | Kenney | 1.0, 2022-07-05 | https://opengameart.org/content/tiny-dungeon (`kenney_tinydungeon.zip`); home: https://kenney.nl/assets/tiny-dungeon | CC0 | `godot/assets/tiny-dungeon/` – `tilemap_packed.png`, `License.txt` |
| Emotes Pack | Kenney | 2018-07-08 (no version number) | https://opengameart.org/content/emotes-pack (`kenney_emotesPack.zip`) | CC0 | `godot/assets/emotes-pack/` – 8 `emote_*.png` (pixel style 1), `License.txt` |
| Pixel UI pack | Kenney, with Lynn Evers | 2015-03-27 (no version number) | https://opengameart.org/content/pixel-ui-pack-750-assets (`PixelUIpack.zip`) | CC0 | `godot/assets/pixel-ui-pack/` – `tan.png` (9-slice), `License.txt` |
| Kenney Fonts (KenPixel) | Kenney | 2011 (OpenGameArt upload) | https://opengameart.org/content/kenney-fonts (`ken_fonts.zip`) | CC0 | `godot/assets/kenney-fonts/` – `kenpixel.ttf`, `License.txt` |

kenney.nl refused scripted downloads (HTTP 403), so the Kenney packs came from Kenney's own uploads on OpenGameArt;
the licence files inside the zips are the ones copied. Ninja Adventure (Pixel-boy and AAA, CC0,
https://pixel-boy.itch.io/ninja-adventure-asset-pack) was the G0 comparison pack: its files were removed in G1 once
the Tiny family was confirmed (D90, D91); only the G0 comparison screenshots in `docs/screenshots/v0.3-spike/` still
show it.

Two tiles the family lacks are drawn in code, not taken from any pack (`godot/Scripts/Art/GeneratedArt.cs`): the
river's water and a lit window that fits Tiny Town's house wall. Which file and tile each game thing uses is listed
in `godot/art/catalog.json` (the sprite catalog, D91).

After G1 the game itself uses Tiny Town, Tiny Farm and Tiny Dungeon. The Emotes pack, the Pixel UI pack and KenPixel
are kept for G2–G4 (villager emotes, card frames, a pixel font); until then only the art spike (`ArtSpike.tscn`)
draws them.

Support the authors: https://kenney.nl/support
