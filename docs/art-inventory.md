# Art inventory – v0.3 G0 (design-v0.3 §A5 checked against the real files)

Checked on 2026-12-05 against the downloaded packs (see `docs/credits.md`). Only the files listed under
`godot/assets/` are in the repo; the packs themselves stay outside it.

**How to read the indices.** Kenney's packs ship a `Tilemap/tilemap_packed.png` of 12 × 11 tiles, 16 × 16 px, no
spacing. An index *n* is column `n % 12`, row `n / 12`. **TT** = Tiny Town, **TF** = Tiny Farm, **TD** = Tiny Dungeon.
Ninja Adventure positions are `Sheet (x, y)` in 16 px tiles, `w×h` when bigger than one tile; **NA** = Ninja
Adventure, sheets from `Backgrounds/Tilesets/`.

**Status:** **OK** = a sprite exists · **TINT ONLY** = an existing sprite with a colour/scale change ·
**NEEDS TWO PIECES** = composed from several sprites · **MISSING** = nothing in the family; the fill is given.

## A5 rows

| Game thing | Tiny family file(s) | Status | Ninja Adventure equivalent |
| --- | --- | --- | --- |
| Grass, variants | TT 0 (plain), 1 (tufts), 2 (flowers) | OK | TilesetFloor (0,12) plain, (3,11) (4,12) (2,12) variants – OK |
| Paths between plots | TT 12–14 / 24–26 / 36–38 dirt 9-slice (25 = plain centre), 39–42 dirt with grass corners, 40 speckled | OK | TilesetFloor dirt autotile around (12,8) – OK |
| Plaza | TT 96–98 / 108–110 / 120–122 light-stone 9-slice; TT 104 well as the centre; TT 43 stepping stones | OK | TilesetFloor (11,19) stone; no 9-slice picked – OK |
| River | none: no water tile in Tiny Town, Farm or Dungeon (only TT 104 well, TT 131 / TF 110–111 water in buckets/troughs) | **MISSING** → two generated 16 × 16 tiles in the family's blues (spike: `TinyPack.MakeWater`) | TilesetWater (1,1) + a full shore autotile, lily pads – OK |
| Forest border | TT 6–8 / 18–20 / 30–32 green forest 9-slice, TT 9–11 / 21–23 / 33–35 autumn forest 9-slice (no inner corners) | OK | TilesetNature trees 2×2 at (0,0) (2,0) (6,0), snow/pink variants; no forest fill – NEEDS TWO PIECES (many trees) |
| Single trees | TT 4 / 16 / 28 green, 3 / 15 / 27 autumn, 5 bush, 17 sprout; TF 3 / 15 / 27 / 39 pines and bush, 2 / 14 / 26 / 38 dead trees | OK | TilesetNature 2×2 trees, stumps – OK |
| Rocks | not in Tiny Town; **TF 77** (pebbles), **TF 89** (boulder) | OK (Tiny Farm) | TilesetNature boulders 2×2 and (17,9) (18,9) pebbles – OK |
| Fields + season | TF soil: 0 / 1 mounds, vertical furrows 12–13 (top) 24–25 (mid) 36–37 (bottom), horizontal 48–51 / 60–63. Crops in 4 stages (sprout → growing → ripe → withered): wheat 64–67, corn 28–31, tomato 40–43, cabbage 52–55, turnip 16–19; carrot 4–6 (+7 pulled). Produce icons 8, 20, 32, 44, 56, 68; seed bags 9 / 10 … | OK – the four stages map 1:1 to spring, summer, autumn, winter | TilesetField: 3×3 colour patches green / yellow-green / orange / pink / white – **no crops**; TINT ONLY (season = patch colour) |
| House plot (empty) | no outline sprite | **MISSING** → keep today's faint procedural outline, or a TT 25 dirt patch | none – MISSING |
| Construction site | TT 106 log pile + TF 76 crate (stage 1), walls without roof TT 72 + 74 (stage 2), untinted roof TT 60 / 62 over 72 / 74 (stage 3); no scaffold | NEEDS TWO PIECES | none; the house sprite tinted – MISSING |
| House – normal | 2 × 2: roof TT 60 + 62 (grey, takes the per-house roof tint) or 64 + 66 (red), walls TT 84 (window) + 85 (door); stone walls 88 + 89; wider houses with 52–54 / 64–67 gable | NEEDS TWO PIECES | TilesetHouse whole houses 3×3 (0,7) … 4×3 (0,0) (4,0) (8,0) – OK but 48–64 px wide: they touch on the 3-tile plot grid |
| House – crowded | the house + a red count badge (procedural, as today); "people sitting outside" = villagers drawn at the door | NEEDS TWO PIECES | same |
| House – burning | **no fire or smoke sprite** in the family (TD 29 is a banner) | **MISSING** → pixel flames + smoke particles (spike: 4 drawn flames). *G3 (D93): generated 16 px flame, smoke and ember tiles in the family palette (`fx.*`), pooled particles in game time* | `FX/Elemental/Flam`, `FX/Smoke` animations – OK |
| House – burned | walls TT 72 + 74 darkened + TT 106 logs | TINT ONLY | the house darkened – TINT ONLY |
| Temple | stone chapel: roof TT 48 + 63 (gable) + 50, walls TT 76 + 90 (door) + 79, a small tower TT 125 on top, gravestones TD 65 either side | NEEDS TWO PIECES – **yes, a chapel can be built from Tiny Town pieces** | TilesetHouse dojo (12,0) 4×3, torii gate, statues – OK (Japanese) |
| Stockpile + food level | TF crates of produce 11 / 23 / 35 / 47 / 59 / 71, hay bales 96 / 97, barrel 85, sack 74, basket 75 – 0–6 pieces by food per head | OK | TilesetElement crates / barrels / jars – OK |
| Villager – adult man | TD 85, 98, 112 (headband), 88 (bare-chested); TF 108, 109 (farmers) | OK | Villager, Villager2, Villager3, Hunter, ManGreen … (4-direction walk sheets) – OK |
| Villager – adult woman | TD 99 – **the only young woman** | OK, but one body: variety by tint only | Woman, Villager4, Princess, Cavegirl, … – OK |
| Villager – elder | man: TD 86 (bald, beard), 84 (wizard), 111 (hooded monk); woman: TD 100 (grey hair) | OK | OldMan, OldMan2, OldMan3, OldWoman – OK |
| Villager – child | none in Tiny Dungeon, Town or Farm | TINT ONLY – the adult of the same sex at 75 % | Child, Boy, EggBoy, EggGirl – OK |
| Priest (temple) | TD 111 hooded monk, TD 84 wizard | OK | Monk, Monk2, Master – OK |
| Activity props | hoe/pitchfork TT 116, TF 88 (sickle); hammer TT 128 / TF 86; axe TT 127 / TF 87; pickaxe TT 115; watering can TF 84; bucket TF 72–73; potions TD 113–116 | OK; **bowl MISSING** (use TF 72 bucket or a produce icon) | Items folder (not inventoried beyond a glance) |
| Poses: kneel (worship), hands up (riot) | static sprites only | **MISSING** → a 2-frame bob, a lower draw offset for kneeling, a raised prop for riots (procedural) | 4-direction walk + attack frames; no kneel – MISSING |
| Law broken | Emotes "!" (`emote_exclamation`) + an outline shader | OK + shader – *G3: `emote.alert`, the procedural "!" removed* | `Ui/Emote/emote22` "!" – OK |
| Smite / Bless / Inspire | none (no lightning, sparkle or beam) | **MISSING** → *G3: generated bolt (3 tiles, flickering), flash halo, dust, sparkles, motes and a light beam (`fx.*`)* | `FX/Elemental/Thunder…`, `FX/Magic`, `FX/Particle` – OK |
| Prayer waiting | Emotes "?" (`emote_question`) + today's soft light | OK – *G3: `emote.question` over a stepped pixel glow (`fx.glow`)* | emote25 "?" – OK |
| Riot, chaos | Emotes anger / exclamations; **torches and smoke MISSING** | NEEDS TWO PIECES + MISSING → *G3: `emote.anger` + generated 2-frame torch (`fx.torch`) with embers* | emote9 / 4 angry faces; `FX/Smoke` – OK |
| Lost town | ruins (tint), desaturate (shader); **crows MISSING** (TD 120 bat as a stand-in) | TINT ONLY / MISSING – *G3: desaturate-and-darken screen shader (`map.lost` shade), empty houses as ruins; still no crows* | Animal folder has no crow either – MISSING |
| HUD, rail, Verdict | Pixel UI pack: 9-slices `9-Slice/Ancient/{tan,brown,grey,white}(+_inlay,_pressed)`, `Colored/*`, `Outline/*`, plus a 750-tile sheet (16 px, 2 px margin); Kenney fonts `kenpixel*.ttf` | OK (see the font note below) | `Ui/` dialog boxes, theme, fonts – OK |

## The specific questions

**How many distinct human characters?** Tiny Dungeon has 13 humanoid characters (indices 84–88, 96–100, 110–112), of
which 7 are plain townsfolk (85, 86, 88, 98, 99, 100, 112), 2 robed elders (84 wizard, 111 monk), 3 armoured
(87 viking, 96 and 97 knights) and 110 is a red-helmeted brute. **Women: 2** (99 young, 100 old). **Children: 0.
Elders: 4** (84, 86, 111 men; 100 woman). Tiny Town has **no characters at all**; Tiny Farm has 2 farmers (108,
109, both men) and animals (cows 120–121, chicken 122).

**Child / adult / elder × 2 sexes with tint + scale?** Yes: man TD 85/98/112, woman TD 99, old man TD 86, old woman
TD 100, children = the adult of their sex at 75 % (spike legend: readable as children at 2×, small but readable at
1.52×). The weak spot is women: one young body for half the town, so variety rests on tint. A palette-swap shader
on clothes/hair (design §A4) is worth doing in G2 rather than a whole-sprite `Modulate`, which also tints the skin.
*Built in G2 (D92):* the palette shader recolours hair and clothes per villager; the missing bowl is Tiny Farm's
loaf (TF 125); kneeling is a lower draw offset and riots a jitter, both procedural. The remaining people gaps
(emotes, the "!" mark) belong to G3.

**Can a temple be built from Tiny Town pieces?** Yes – a 3 × 3 stone chapel (gable roof 48/63/50, walls 76/90/79,
a tower stub 125) with Tiny Dungeon gravestones (65) beside it reads as a chapel in every shot.

**Do Tiny Farm crops have stages that map to the four seasons?** Yes, exactly: each crop has sprout → growing →
ripe → withered (wheat 64–67, corn 28–31, tomato 40–43, cabbage 52–55, turnip 16–19). Spring = sprout, summer =
growing, autumn = ripe, winter = withered. Carrot has three growing stages and a pulled carrot instead of a withered
one. Alternating crops per field column gives the bands colour without more sprites.

**Do the Emotes Pack pixel balloons read at 16 px?** The pixel balloons are 16 × 16 in 8 styles (`PNG/Pixel/Style 1–8`;
style 8 has no balloon). At 1.52× and above all of these read: **heart** (`heart`, `hearts`, `heartBroken`), **anger**,
**!** (`exclamation`, `exclamations`, `alert`), **?** (`question`), **zZz** (`sleep`, `sleeps`), **sad**
(`faceSad`, `drops` for tears), **music**. **Bread / food: MISSING** – the spike draws an empty balloon (`emote__`)
with Tiny Farm's wheat sheaf (TF 68) inside; it reads at 2× and is a blur at 1.52×. Better candidates for G3: a
produce icon (TF 44 tomato, TF 8 carrot) or `cash` ($) for greed / theft. Also useful: `dots1–3` ("…" gossip),
`swirl` (confusion), `idea`, `laugh`, `faceHappy`, `faceAngry`, `cloud`, `star(s)`.
*Built in G3 (D93):* eight balloons from Style 1 – `emote.alert` (exclamation), `emote.sad` (faceSad), `emote.anger`,
`emote.heart`, `emote.music`, `emote.sleep` (sleeps), `emote.question`, and `emote.food`, the empty balloon with
Tiny Farm's loaf (TF 125, the bowl stand-in from G2) at half scale inside – it reads at 2× and above. Nothing in the
Tiny family or the Emotes Pack is a lightning bolt, flame, smoke puff, sparkle, light beam, torch or selection
marker, so those tiles (16, and since I2 a 17th: the three dots of `emote.gossip`, drawn on the empty balloon) are generated pixel maps in the Tiny palette (`GeneratedArt` sheet `fx`, from
`godot/Scripts/Art/FxPixels.cs`), not drawn vectors. Still missing: crows for the lost town.

## Font note

The Kenney Fonts on OpenGameArt (`ken_fonts.zip`, 2011) are KenPixel / KenVector. `kenpixel.ttf` renders **upper
case only** (lower-case input comes out in capitals – see the rail sample in every Tiny shot). It looks right on a
Pixel UI panel but a whole HUD in capitals reads loud; G4 should try the newer Kenney font set from kenney.nl (mixed
case) if it can be downloaded, or keep the default font for body text and use KenPixel for titles and numbers.

**As built in G4 (D94):** the local Kenney Fonts folder (`C:\dev\spg-art-source\Kenney Fonts\`) has no mixed-case
face either – every font in it draws lowercase as capitals – so the default font stays for everything read as text
and KenPixel (16 px, 32 px for the Verdict title) draws numbers and short titles only.
