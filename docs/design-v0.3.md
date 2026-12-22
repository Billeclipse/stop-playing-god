# v0.3 design – the look (free CC0 art) and a living town (villager interactions)

Part A shipped in v0.2 (D90–D94). Part B was settled on 2026-12-21 (D107) and is the scope of `v0.3-preview`.
`docs/plan.md` stays the source of truth; section C lists the plan rules this design changes. Numbers are starting
points and report targets, not measurements.

Two parts that help each other:

- **Part A – graphics.** Replace the procedural placeholder art (`godot/Scripts/Art.cs`) with one consistent set of
  free CC0 pixel art. Presentation only: no Core change, so it can be built while v0.2 waits for its playtest.
- **Part B – villager interactions.** Today villagers never deal with each other one to one. Give them friends,
  grudges, gossip and influence, shown on the map with emotes, so the town feels like people and every act of the god
  ripples. This touches Core and the spiral balance; it is built after the Showcase and before the playtest.

The emotes from Part A are how Part B becomes visible, so Part A's FX phase plans for them.

---

## Part A – Graphics (shipped in v0.2, D90–D94)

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

## Part B – Villager interactions (v0.3-preview, decided 2026-12-21, D107)

Settled in a design interview with the project owner (grill-me-design, 18 questions). Every number below is a
starting value in config and a target that a report checks; tuning inside the targets needs no new decision.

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
3. **Facts live in the inspector** (D84): friends, grudges and their causes, who raised whom. Checking them is the skill.
4. **The Verdict is untouched.** No new criterion. New cards use Conscience's Right / Wrong / Neutral tags like
   trials do; ties never change how an act is scored – only what happens after it.
5. **Cheap and deterministic:** a few ties per person, updated once a day in id order, all randomness via `IRandom`.
6. **The spiral still spirals:** 8–12 min at Normal and the lost-town collapse (D80) hold in all 20 seeds.

### B3. Scope and gates

- v0.3-preview = **I1 + I2 + I3**. Each phase ends at a **keep-or-cut gate**: (a) `--report spiral` and
  `--report verdict` keep the D87 targets over 20 seeds, (b) the phase's own report targets below hold, (c) every new
  interaction can be seen on the map. A phase or interaction that fails its gate after tuning moves to **v0.35**; it
  does not hold back the release.
- In I3, if the spiral or collapse target fails, influence and charity are tuned down first, before anything is cut.

### B4. The foundation – ties (I1)

- `Villager.Ties`: a short list of `Tie(OtherId, Kind, Strength 0–1, SinceTick, Cause)`, kinds **Friend** and
  **Grudge**; family stays as today's ids. Caps: adults **4 friends, 2 grudges**; children **2 friends, 0 grudges**.
- `TieSystem`, once a day: people who spend hours on the same activity in the same place (a field band, the plaza, the
  temple, one house) build affinity. A friendship forms after **~1 game-year** of shared activity, **~8 months** when
  their traits are alike. A tie with no contact fades to nothing in **~3 years**; deaths remove ties.
- Config: `balance.json → ties` (rates, caps, thresholds, likeness bonus, fade). `TownState` round-trips ties.
- **`--report social`** (20 seeds, year 30): median friends per adult **2–3**; loners (adults with 0 friends)
  **10–25 %**; the top 10 % most-connected hold **≥ 30 %** of all ties; plus tie churn per year.

### B5. Interactions

| # | Interaction | Phase | Rule (starting values) | What you see |
| --- | --- | --- | --- | --- |
| 1 | **Friendship and chatter** | I1 | friends who meet at the plaza, field or temple both gain a little happiness | a pair with music / heart emotes |
| 2 | **Mourning** | I1 | a dead partner or child: happiness −0.15, work −12 % for ~1 year; a dead parent or friend: half of that for ~6 months; several deaths stack, capped at the partner amount | sad emote at the house, the mourner kneels at the temple once |
| 3 | **Witnesses and gossip** | I2 | witnesses within ~3 tiles see a theft, a law broken or a god's act; next day each tells their friends at half strength; **one hop only**. A violent death (smite, mob) gives the victim's friends and family **resentment** (faith −0.15, obedience −0.10, fading over ~2 years); a witness who didn't know the victim gets **fear** (obedience +0.05 for ~1 year) | "!" over witnesses; "…" moving along friend lines; feed: "The tale of Tom's death spreads." |
| 4 | **Grudges, quarrels, fights, feuds** | I2 | a grudge comes from a witnessed theft against oneself or a friend, from a fight, or from being punished on someone's accusation. A grudge meeting its target quarrels (both lose happiness); with greed ≥ 0.6 and high chaos it becomes a fight (energy and happiness down; **no injuries, no deaths**). Two families with **≥ 2 crossed grudges** are a **feud** | anger balloons, a scuffle puff |
| 5 | **False accusations** | I2 | a grudge-holder can bring a trial against the one he hates; **~25 %** of grudge-born trials accuse the wrong person. The inspector then shows the grudge but no "saw them steal" fact | the accuser named on the Trial card |
| 6 | **Influence** | I3 | daily, obedience, faith and greed drift toward the friends' average – about **⅓ of the gap over 5 years** | inspector: "Influenced by: Tom (defiant), Mara (devout)" |
| 7 | **Charity** | I3 | faith ≥ 0.7, greed ≤ 0.3 and own hunger under half: gives one meal a day to a hungry friend or housemate; **may prevent at most 20 % of thefts** over 20 seeds | bread emote, both people highlighted |
| 8 | **Upbringing** | I3 | at adulthood a child's obedience, faith and greed are **50 % the parents' average + 50 % random** (adoptive parents for an orphan placed by the Orphan card) | inspector: "Raised by Tom & Ana (both law-breakers)" |
| 9 | **Ringleaders and cliques** | I3 | a ringleader is an adult with obedience ≤ 0.3 and ≥ 3 friends; defiance moves from them to one friend every ~2 months; a riot starts where ≥ 4 of a clique gather. This **replaces** the town-wide `DefianceSpread`, which stays only as a **backstop at very high chaos** | ringleader marker on the board; anger emotes moving through a group |
| 10 | **Prophets** | I3 | a prophet is an adult with faith ≥ 0.85 and ≥ 3 friends; about once every few game-years claims the god's will about one law – **true** (that law is active) or **false** | prophet marker on the board; a scroll / "!" emote |

**Single-villager Bless / Inspire (I3, owner's idea of 2026-11-18):** a mode of the existing powers – click a villager
instead of a tile – at a lower power cost than the area version, counted for Restraint like any miracle. With
influence, inspiring one hub moves the whole circle; blessing one mourner heals the house.

Deferred (open questions): visible courtship (hearts before pairing), peacemakers (elders who calm quarrels), a
"Redeem" option on Trial cards.

### B6. Demand cards

**Pacing:** the same cadence as v0.2 (`demands.json`: interval ramping with population, max 3 open) and the same total
number of cards, so the pressure the playtest measures is unchanged. New kinds are picked from the same queue **by
weight** and only when their trigger exists. Targets over 20 seeds: social cards (the five new kinds + Trials with an
accuser) are **30–50 %** of cards after year 20, and **each new kind appears in ≥ 15 of 20 seeds**.

**Trial (changed, I2):** Justice and Plea are folded into it. A grudge-born trial names its **accuser**
("Bram accuses Tom of theft") – false accusations live here; punishing a wrongly accused villager is **Wrong**. A
friend's **plea** is a line on the card ("Mara begs for mercy"): pardoning heeds her; punishing gives her a grudge
against the god (resentment). Options and defaults are as today (Punish / Pardon / *the town decides*).

| Card | Phase | Claim | Options (default in *italics*) | Conscience tags | Deciding facts (inspector) |
| --- | --- | --- | --- | --- | --- |
| **Confession** | I2 | "Ora confesses she stole bread." Trigger: broke a law in the last year, faith ≥ 0.7, a friend saw it | Absolve (free) / Punish (smite cost) / *Penance – the town decides* | absolve a hungry thief = Right; absolve a repeat breaker = Neutral; punish a hungry confessor = Wrong | was she hungry, how many past breaks |
| **Feud** | I2 | "The Alders and the Fallows are at each other's throats." | Side with A / Side with B / Make peace (≈ a Bless; both families happier, crossed grudges cleared) / *Let them fight* | side with the first-wronged family = Right; with the other = Wrong; Make peace = Neutral (a miracle for Restraint); timeout = Neutral | who stole from whom first, and when (grudge causes) |
| **Orphan** | I3 | "Little Ivo has no one left." Trigger: both parents dead, no adult relative | two candidate houses chosen by ties / *the nearest house takes him* | a full house or one with ≥ 2 repeat breakers = Wrong; room and no breakers = Right; else Neutral | which house is full, who in it breaks laws |
| **Ringleader** | I3 | "Tom stirs the young ones against your laws." | Smite / Inspire him (power cost; his obedience +0.3, the clique follows via influence) / *Let it burn out* | smite one who broke no law = Wrong; smite a repeat breaker = Neutral; Inspire = Neutral (a miracle for Restraint); timeout = Neutral | his friends, their obedience, how far it has spread |
| **Prophet** | I3 | "Ora says you forbid gathering at the river." | Confirm / Denounce / *Let it stand* | confirm a true claim or denounce a false one = Right; the opposite = Wrong; timeout = Neutral | the god's own law panel; her circle |

Effects: an absolved confessor gets obedience +0.1 and her friends hear of the mercy (faith up, one hop). Siding in a
feud raises the favoured family's faith and gives the other resentment. Confirming a prophet raises faith in her
circle; denouncing lowers her influence and gives her circle slight resentment; a false claim left standing lowers her
circle's obedience by 0.05.

### B7. What the player sees

- **Selecting a villager** draws thin lines to their ties: green friends, red grudges, gold family; a **legend line**
  explains the three colours.
- **Inspector → "Ties":** friends, grudges with their cause ("saw Tom steal, year 31"), raised by, influenced by,
  mourning.
- **Board:** a ties column (friends / grudges) and ringleader and prophet markers.
- **Emotes:** at most **20 on screen**, priority violence > grief > anger > confession / prophecy > love > chatter.
- **Feed:** stories that spread ("The tale of Tom's death spreads."), never numbers.

### B8. Acceptance

1. Spiral and verdict: the D87 targets hold in kind over 20 seeds after every phase.
2. Ripple: in a scripted run, smiting the busiest hub lowers the town's average faith **≥ 3×** more than smiting a loner.
3. Verdict players: two new scripted players in `--report verdict` – a **fact-checker** (answers the new cards from
   the inspector facts) gets Conscience Right on **≥ 70 %** of its answers; **always-harsh** (punish, smite, side with
   the accuser) gets Right on **≤ 30 %**.
4. Social: the `--report social` targets in B4; the pacing targets in B6; charity's ≤ 20 % theft cap.
5. Performance: tie, gossip and influence systems **< 1 ms per game day at 500 villagers** in Core; **p99 frame
   ≤ 7 ms** at 400+ villagers in a rendered run.
6. Determinism: ties updated in id order with `IRandom`; save/load round-trip with ties and every new card's state.
7. Tests per phase: tie formation / fading / caps, each interaction's trigger and effect, each card's options /
   default / tags, the report targets above.

### B9. Phases

| Phase | What | Rough size |
| --- | --- | --- |
| **I1 – ties you can see** | `Tie` model, `TieSystem` (friendship, fading), chatter (1), mourning (2), inspector Ties section, selection lines + legend, emotes wired to ties, `--report social`. | Core ≈ 400, tests ≈ 300, Godot ≈ 250 |
| **I2 – the god's acts ripple** | witnesses and gossip (3), grudges / quarrels / fights / feuds (4), false accusations (5), Trial with accuser and plea, Confession and Feud cards, the ripple test, the two scripted verdict players. | Core ≈ 650, tests ≈ 500, Godot ≈ 150 |
| **I3 – the town shapes itself** | influence (6), charity (7), upbringing (8), ringleaders (9) replacing `DefianceSpread` with the backstop, prophets (10), single-villager Bless / Inspire, Orphan / Ringleader / Prophet cards; full spiral re-tune. | Core ≈ 800, tests ≈ 550, Godot ≈ 200 |

Each phase ends with its gate (B3), a decisions entry and a progress entry. An independent QA pass
(`game-qa-playtest`, fresh session, own branch) runs before the `v0.3-preview` tag.

### B10. Fits with the roadmap

- **v0.4 (roguelike loop):** the town's own scripture compared with the real Verdict, and a council of elders that
  passes laws when the god stays silent, both moved there (D107); a valley type or unlock could start with old feuds
  or a "peaceful folk".
- **The playtest after v0.3** still decides the card countdowns (5 s vs ~12 s); v0.3 keeps v0.2's cadence so the
  comparison holds.

---

## C. Order and plan changes

**Order:** Part A shipped in v0.2 (D90–D94). Part B: I1 → I2 → I3 → QA → `v0.3-preview` → playtest (owner's order,
2026-12-10: Showcase → Part B → playtest).

**Plan rules this design changes (record in decisions when built):**
- Today's town-wide `DefianceSpread` (`ChaosEventSystem`) → spread along ties from ringleaders (I3), with the old
  spread kept only as a high-chaos backstop.
- Justice and Plea (D89) are not separate cards; they are an accuser and a plea on the Trial card.

**Out of scope for v0.3:** audio and music, injuries, a bigger map, new laws, town scripture, the council of elders,
the roguelike loop (codex, revelations, unlocks).
