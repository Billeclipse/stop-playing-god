# v0.3 design – the look (free CC0 art) and a living town (villager interactions)

Design only. Nothing here is built yet. `docs/plan.md` stays the source of truth; section C lists the plan rules this
design needs to change. Numbers are starting points, not measurements.

Two parts that help each other:

- **Part A – graphics.** Replace the procedural placeholder art (`godot/Scripts/Art.cs`) with one consistent set of
  free CC0 pixel art. Presentation only: no Core change, so it can be built while v0.2 waits for its playtest.
- **Part B – villager interactions.** Today villagers never deal with each other one to one. Give them friends,
  grudges, gossip and influence, shown on the map with emotes, so the town feels like people and every act of the god
  ripples. This touches Core and the spiral balance, so it comes after the v0.2 playtest.

The emotes from Part A are how Part B becomes visible, so Part A's FX phase plans for them.

---

## Part A – Graphics

### A1. Goals

1. **Readable at 1280×720 with 400+ villagers** (the late spiral). Today's crowded screenshot is a wall of
   identical yellow figures; the art must make crowds, crowding, fire and riots readable at a glance.
2. **One consistent style.** Mixing packs from different artists looks cheap; pick one family and stay in it.
3. **CC0 only** – no attribution obligations, no "don't redistribute" clauses, safe if the repo ever goes public.
4. **Presentation only.** Core, its JSON, the Verdict and the reports do not change. The 20-seed verdict and spiral
   reports stay byte-identical (trivially – but run them once to prove it).
5. **Swappable.** Every "game thing → picture" mapping lives in one place, so changing pack later is one file.

### A2. What is drawn today

- `Art.cs` (344 lines) draws people, houses, temple, stockpile, trees, rocks and crops from primitives;
  `TownView.cs` draws the valley; `VillagersLayer.cs` / `Walker.cs` move little people between tiles;
  `FxLayer.cs`, `PrayerLights.cs`, `DayNight.cs` and `ScreenFx.cs` do effects; `TileMapping.cs` is the only place that
  knows the tile size.
- The valley is 28 × 22 tiles (fields in two vertical bands, houses on a 3-tile grid, temple and plaza in the middle,
  a river on the right, forest around). The map viewport is 980 × 536 above the demand rail (D87).
- Houses are one tile; a red number shows residents. People are ~10 px figures in two shirt colours.

### A3. Which art

Recommended: **Kenney's "Tiny" family**, all 16 × 16, all CC0, made to be used together.

| Pack | Use it for | Files | License |
| --- | --- | --- | --- |
| [Tiny Town](https://kenney.nl/assets/tiny-town) | grass, paths, fences, trees, houses (walls, roofs, doors), wells, signs | 130 | CC0 |
| [Tiny Farm](https://opengameart.org/content/tiny-farm) (2026) | field soil, crops in growth stages, hay, crates, farm props | 130+ | CC0 |
| [Tiny Dungeon](https://opengameart.org/content/tiny-dungeon) | the characters (villagers, elders, a priest), small items (tools, food) | 130+ | CC0 |
| [Emotes Pack](https://opengameart.org/content/emotes-pack) | speech-balloon emotes over heads (heart, anger, !, ?, zZz, music, sad…) – pixel style included | 16 styles | CC0 |
| [Pixel UI pack](https://opengameart.org/content/pixel-ui-pack-750-assets) | panels, buttons, bars for HUD, cards and the Verdict screen | 750 | CC0 |
| Kenney Fonts | a pixel font for the HUD | – | CC0 |

Why this family: it is the closest fit to a small top-down valley, it is all CC0, the packs share one palette and
grid, and Tiny Farm (new in 2026) covers the fields, which are half the map.

**Fallback – [Ninja Adventure](https://pixel-boy.itch.io/ninja-adventure-asset-pack)** (CC0, 16 × 16): 45+
characters with 4-direction walk animations, tilesets, effects, UI, fonts. Richer animation, but a Japanese / ninja
theme. Use it *instead of* the Tiny family (not mixed) if the spike (G0) shows the Tiny characters are too few or too
static.

**Not recommended – Tiny Swords (Pixel Frog).** Beautiful animated pawns and buildings and free, but not CC0: its
license forbids redistributing the files even modified, which a public repo would do; and its 64 px grid is too big
for 400 people on a 28 × 22 valley.

Kenney packs are static sprites (no walk cycles). That is fine at this scale: a 2-frame bob/squash, facing flip and
small per-activity props read as "walking" and "working" at 16 px.

### A4. Art rules

- 16 × 16 source art, **nearest** filtering everywhere, Godot's "snap 2D transforms / vertices to pixel" on.
- **Variety by tint, not by more sprites:** per-villager hair/clothes tint from the id hash (as `Art.HairFor` does
  today), per-house roof tint (`Art.RoofFor`), applied with `Modulate` or a tiny palette-swap shader.
- Y-sort (people behind houses look right), a 1 px outline shader for the selected villager and for law-breakers'
  flash, and children drawn at ~75 % scale.
- Night: `DayNight`'s canvas tint stays; lit windows become a small overlay sprite per house.

### A5. Game thing → picture

| Game thing (Core state / event) | Picture |
| --- | --- |
| Grass, paths between plots, plaza | Tiny Town grass variants (seeded by tile, never random per frame), dirt path tiles, plaza stones |
| River, forest border, rocks | Tiny Town water/edge tiles, trees (2–3 kinds), rocks |
| Fields + season (`harvestSeasonAmplitude`) | Tiny Farm soil + crops: sprout (spring) → full (summer) → ripe/golden (autumn) → bare (winter) |
| House plot (empty) / construction site | faint outline / scaffold + stacked planks, progress shown by stage sprite |
| House – normal / crowded / burning / burned | 2 × 2-tile house sprite centred on its plot (the 3-tile grid leaves room); crowded: people sitting outside + the red count; burning: fire + smoke particles; burned: ruin sprite |
| Temple | a small chapel (Tiny Town building pieces); worshippers kneel around it |
| Stockpile + food level | crates/barrels/hay piles whose number tracks food per head |
| Villager – child / adult / elder, sex | Tiny Dungeon characters (3 bodies), tinted; elders with a grey tint or a cane prop |
| Activity | prop or pose: hoe (gather), hammer (build), bowl (eat), zZz emote (sleep), kneel (worship), hands up (riot) |
| Law broken (today's 2.5 s flash) | red outline flash + "!" emote |
| Smite / Bless / Inspire | lightning sprite + dust; golden sparkles; a light beam |
| Prayer waiting (`PrayerLights`) | soft light over the house + a "?" balloon |
| Riot, chaos ≥ thresholds | anger emotes in a cluster, torches, more smoke |
| Lost town (D80) | desaturated palette, ruins, crows |
| HUD, demand rail, Verdict | Pixel UI panels and buttons, pixel font; layout unchanged (D84 rail stays) |

### A6. Scale, camera and crowds

- Art at 16 px makes the valley 448 × 352 px; the map viewport is 980 × 536. Whole-valley view needs ~1.5×, which
  is not an integer. Two options, decided by screenshots in G0:
  1. **Fractional zoom with nearest filtering + pixel snapping** (whole valley visible, slight unevenness of pixels).
  2. **Integer zoom 2× / 3×** (crisp pixels, the valley is taller than the viewport at 2×, so you pan).
  Recommendation: default to option 1 for the god's overview, with integer steps available on the scroll wheel.
- **Crowds:** 400 people on two field bands become a solid ribbon. Rule to test in G2: draw at most `N` people per
  tile (≈ 6) and show a small "+12" badge on the tile when there are more; the inspector/board stay exact. This also
  makes clicking a person in a crowd possible again.

### A7. How it is built

- Files: `godot/assets/<pack>/…` holds **only the PNGs actually used**, plus each pack's own `License.txt`.
  `docs/credits.md` lists pack, author, version, URL and license. No zips in the repo. Budget: under 5 MB.
- **Getting the files:** the cloud sessions' network may not reach kenney.nl. You download the 5–6 zips (Kenney or
  OpenGameArt) into a local folder; the session picks the files it needs from there.
- `SpriteCatalog` (Godot side, one file + a small `godot/art/catalog.json`): the only place that maps a game concept
  (`house.burning`, `crop.summer`, `villager.elder`, `emote.anger`) to a texture region. Swapping packs = changing
  this file. `Art.cs` is retired; the legend draws from the catalog too.
- Terrain becomes a `TileMapLayer` built once from `Layout` (not redrawn per frame). Houses, temple and stockpile are
  sprites updated on events. `VillagersLayer` keeps its pooled walkers, drawing atlas regions instead of primitives –
  no per-frame allocation (CLAUDE.md rule).
- No Core change. Anything the art needs that Core doesn't expose (e.g. a crop growth stage) is computed in the
  presentation from what Core already publishes (season, tick), never as a new rule.

### A8. Phases

| Phase | What | Rough size |
| --- | --- | --- |
| **G0 – spike** | Pick packs from the downloaded zips, build one static scene of the valley with 50 and with 400 people, screenshots at 1280×720 and 1920×1080 for both zoom options; decisions entry. No game code changed. | ½ day |
| **G1 – the world** | Terrain tile layer, river/forest/rocks, fields with seasonal crops, houses by state, temple, stockpile, plaza; `SpriteCatalog`, credits, licenses. | Godot ≈ 500 lines |
| **G2 – the people** | Villager sprites (stage, sex, tint), bob/facing, activity props, selection outline, law-break flash, the crowd cap + badge. | Godot ≈ 350 |
| **G3 – effects and emotes** | Smite/bless/inspire, fire/smoke, prayer light, riot, lost-town palette; an **emote layer** with a budget (≈ 20 on screen, highest priority first) driven by today's events: hungry, law broken, couple formed, death nearby, sleeping, riot. | Godot ≈ 300 |
| **G4 – UI skin** | Pixel UI panels/buttons, pixel font for HUD, demand rail cards, board, Verdict screen; README screenshots redone. | Godot ≈ 250 |

### A9. Tests

- SmokeTest: every catalog entry loads (a missing texture is a failure, not a pink square); the rail and map still
  don't overlap; the legend draws from the catalog.
- `Screenshot.tscn`: renders the five README scenes (crowded, lost, prayer, board, verdict) for review in each phase.
- LongRun: three full runs, no leaks, no `ERROR:` lines; a frame-time check at 400+ villagers in a rendered (not
  headless) run, reported in the decisions entry.
- Core proof: verdict + spiral reports byte-identical before/after (Core is not touched).

---

## Part B – Villager interactions

### B1. The problem

Villagers today relate to each other only through partnering (`HousingSystem`) and family ids. `Socialise` is a solo
happiness gain at the plaza; defiance spreads to the whole town at once (`ChaosEventSystem` → `DefianceSpread`);
stealing takes from the shared stockpile with no victim and no witness. So:

- the town is a crowd, not people – nobody has a friend, an enemy or a reason;
- the god's acts have no social ripple – smiting a loved elder and a loner cost the same;
- v0.2's cards need facts worth checking (D84), and today there are few: hunger, breaks, greed.

### B2. Principles

1. **Visible.** Every interaction shows on the map (an emote, a line between two people when one is selected) and in
   the feed. No hidden soap opera.
2. **It creates choices for the god:** whom to bless, inspire or smite, and new demand cards.
3. **Facts live in the inspector** (D84): friends, grudges, who raised whom. Checking them is part of the skill.
4. **The Verdict is untouched.** It still judges only the god's acts. Interactions change the town, which changes
   what the god faces. New dilemmas use Conscience's right/wrong/neutral tags like trials do.
5. **Cheap and deterministic:** at most a few ties per person, updated once a day, all randomness through `IRandom`.
6. **The spiral still spirals:** 8–12 min at Normal and the lost-town collapse (D80) must hold.

### B3. The foundation – ties

- `Villager.Ties`: a short list of `Tie(OtherId, Kind, Strength 0–1, SinceTick)`, kinds **Friend** and **Grudge**
  (family stays as today's ids). Caps: 4 friends, 2 grudges.
- `TieSystem` (once a day): people who spent hours on the same activity in the same place (a field band, the plaza,
  the temple, one house) build affinity, faster when their traits are alike; past a threshold they become friends.
  Ties fade without contact; deaths remove them.
- Config in `balance.json → ties` (rates, caps, thresholds). `TownState` round-trips with ties.
- Performance: 500 people × 6 ties, daily – trivial.

### B4. Interactions

| # | Interaction | When | What happens | What you see | Why it matters to the god |
| --- | --- | --- | --- | --- | --- |
| 1 | **Friendship and chatter** | friends meet at the plaza, field or temple | both gain a little happiness | a pair with music / heart emotes; selecting one draws lines to friends | a town of friends holds together longer; smiting someone hurts their friends (5) |
| 2 | **Influence** | daily, between friends | obedience, faith and greed drift a little toward friends' average | the inspector shows "Influenced by: Tom (defiant), Mara (devout)" | hubs matter: inspiring or blessing a well-connected villager moves a whole circle – and so does a defiant one |
| 3 | **Witnesses and gossip** | a theft at the stockpile, a law broken in sight, or a god's act (smite, bless, trial ruling) | people nearby see it and tell their friends next day: theft → grudge against the thief; smite of someone they loved → resentment (faith down, obedience down); a smite of a stranger → fear (obedience up) | "!" over witnesses; "…" spreading along friend lines; feed: "The tale of Tom's death spreads." | the same smite is cheap or costly depending on who was smitten; makes Find + inspector worth it before acting |
| 4 | **Grudges and feuds** | a grudge (from 3) meets its target | quarrel (anger emotes, happiness down); with greed and chaos high it becomes a fight (energy down, small injury chance); two families with crossed grudges become a **feud** | anger balloons, a scuffle puff | feuds raise chaos locally and feed trials – including **false accusations** (design-v0.2 §8): a man with a grudge accuses the one he hates |
| 5 | **Mourning** | a partner, child, parent or friend dies | grief: happiness and work down for a while; a violent death (smite, mob) adds resentment toward the god among the mourners | sad emotes at the house, mourners at the temple | death is no longer anonymous – a town full of mourners after a purge is a different town |
| 6 | **Charity** | a devout, low-greed villager sees a hungry friend or neighbour | gives a meal (their own hunger rises) | bread emote, both people highlighted | the quiet good the town does by itself; fewer thefts – a reason *not* to intervene |
| 7 | **Upbringing** | a child grows up (`AgingSystem` → adult) | obedience, faith and greed start near the parents' (and a friend-elder's) instead of pure random | the inspector: "Raised by Tom & Ana (both law-breakers)" | laws and smites become generational: a family of breakers raises breakers; a pardoned thief who reforms raises honest kids |
| 8 | **Ringleaders and cliques** | defiance spreads | instead of the whole town turning at once, defiance travels from low-obedience hubs along friend ties over days; riots start where a clique gathers | a ringleader marker on the board; anger emotes moving through a group | gives the god a target and a dilemma: smite the ringleader (martyr – resentment spreads, 3), inspire them (convert the clique), or leave it |

Lighter optional extras if the core eight feel good: **courtship** made visible (hearts before pairing, no
jealousy plots) and **peacemakers** (high-obedience elders calm quarrels nearby).

### B5. New demand cards from interactions

They plug into v0.2's demand queue (claim on the card, facts in the inspector, timeout = default, Conscience tags):

| Card | Claim | Options (default in *italics*) | Deciding facts (inspector) |
| --- | --- | --- | --- |
| **Feud** | "The Alders and the Fallows are at each other's throats." | Side with the Alders / Side with the Fallows / Make peace (costs power, both happiness up) / *Let them fight* | who stole from whom, who struck first – the grudges and their sources |
| **Plea** | "Mara begs you to spare her friend Tom." (appears next to a trial) | Heed her (Tom pardoned) / Refuse / *Ignore* | how close they are, whether Tom was hungry |
| **Justice** | "Bram asks you to punish the thief who robbed him." | Punish / Refuse / *Unanswered* | was there a theft, was it Bram who was robbed (a grudge can lie) |
| **Orphan** | "Little Ivo has no one left." | Give him to the Alders / to the temple / *the nearest house takes him* | which household is kind, which is full, who are law-breakers (7) |
| **Ringleader** | "Tom stirs the young ones against your laws." | Smite / Inspire him / *Let it burn out* | his friends, their obedience, how far it has spread |

### B6. What the player sees

- **Selecting a villager** draws thin lines to their ties (green friends, red grudges, gold family) – the quickest
  "check" there is.
- **Inspector → "Ties"** section: friends, grudges (with their cause: "saw Tom steal, year 31"), raised by,
  influenced by, mourning.
- **Board:** a "ties" column (friends / grudges count) and a ringleader marker.
- **Emotes** with a screen budget (≈ 20, the most important first: violence > grief > anger > love > chatter), so a
  400-person town doesn't become noise.
- **Feed** lines for things that spread ("The tale of Tom's death spreads.") – never numbers.

### B7. Verdict, balance and risks

- Verdict: no new criterion. The new cards use Conscience tags; "Make peace" and "Inspire the ringleader" cost power
  and count for Restraint like other miracles. Ties never change how an act is scored – only what happens after.
- **Balance risk:** influence and charity could calm the town until it stops spiralling; cliques could make it
  explode early. Each phase re-runs `--report spiral` and `--report verdict` and must keep the D87 targets; tuning
  lives in `balance.json → ties`.
- **Determinism:** ties are updated in a fixed order by id with `IRandom`; save/load round-trip includes ties.
- **Noise risk:** too many emotes or lines – the budget and "lines only for the selected villager" rule handle it.
- **Scope risk:** eight interactions are a lot. They are phased so that each one can stop if it doesn't add fun.

### B8. Phases

| Phase | What | Rough size |
| --- | --- | --- |
| **I1 – ties you can see** | `Tie` model, `TieSystem` (friendship), friendship chatter (1), mourning (5), inspector Ties section, selection lines, emotes from G3 wired to ties; `--report social` (friends per person, isolated people, tie churn). | Core ≈ 400, tests ≈ 300, Godot ≈ 250 |
| **I2 – the god's acts ripple** | witnesses and gossip (3), grudges and feuds (4), Feud / Justice / Plea cards, false accusations from grudges. | Core ≈ 600, tests ≈ 450, Godot ≈ 150 |
| **I3 – the town shapes itself** | influence (2), charity (6), upbringing (7), ringleaders and cliques (8) replacing the town-wide defiance spread, Orphan / Ringleader cards; full spiral re-tune. | Core ≈ 700, tests ≈ 500, Godot ≈ 150 |

Tests per phase: tie formation/fading/caps, each interaction's trigger and effect, determinism, `TownState`
round-trip with ties, each new card's options/default/tags, `--report social` targets, and the verdict + spiral
targets unchanged in kind.

### B9. Fits with ideas already on the roadmap

- **Single-person Bless / Inspire** (roadmap idea): ties make it meaningful – inspire one ringleader and the clique
  follows (2, 8); bless one mourner and the house heals.
- **False accusations** (design-v0.2 §8): grudges (4) are where they come from, and the inspector shows the grudge.
- **The roguelike loop (v0.2 1b):** a valley type or unlock could start with old feuds, or a "peaceful folk" start.

---

## C. Order and plan changes

**Suggested order:** G0 → G1 → G2 → G3 → G4 can start now (presentation only, no conflict with v0.2 work).
I1 → I3 after the v0.2 1a playtest decides the pressure, because interactions change what the cards are about.

**Plan rules this design changes (record in decisions when built):**
- CLAUDE.md / plan "no binary art, placeholder visuals only" → "CC0 art only, under `godot/assets`, each pack with
  its license file and listed in `docs/credits.md`; nothing paid or non-CC0; under 5 MB".
- Today's town-wide `DefianceSpread` (`ChaosEventSystem`) → spread along ties (I3), only if the spiral and collapse
  targets still hold.

**Out of scope for v0.3:** audio and music, hand-made animation frames beyond the bob, a bigger map, isometric view,
new laws.
