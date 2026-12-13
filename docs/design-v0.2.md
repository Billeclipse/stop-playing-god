# v0.2 design – pressure and the roguelike loop

Design only. Nothing here is built yet. `docs/plan.md` stays the source of truth for architecture; where this doc
needs a plan rule to change, it says so (section 9). Numbers are starting points for the build, not measurements.

## 1. Problem and goals

Playtest of v0.1-prototype: it works, but it is boring – the town runs itself and there are too few choices. One
prayer every ~41 s at Normal (D74) is the only decision between setting laws at minute 0 and THE RESET, and the
`steward` / `listener` pattern shows that a run can be played from a short checklist.

v0.2 has two goals:

1. **Pressure from decisions, not from a faster clock.** Several things want an answer at once, each with a
   countdown. The game does not pause for them. When a countdown runs out the town acts on its own (a default
   outcome) and the Verdict judges that outcome like any other answer – silence is a choice.
2. **A roguelike loop.** A run ends → the player learns something true about the hidden Verdict and gets new tools →
   the next run aims at a different ending. The collection of endings is the long-term goal, not "win once".

Two facts from v0.1 shape both:

- **Divine Power is not scarce** (design-midgame §1, D31). v0.2 does not try to make it scarce. The scarce resource is
  **attention**: three open cards, a moving town, a few seconds each.
- **A year is ≈ 10.3 s at Normal** (72 ticks at 7 ticks/s, D70); a run spirals at 8–12 min (≈ 47–70 years) and a lost
  town collapses in ~2.4 min (D80). A run of ~10 minutes is a good roguelike length – several runs per sitting.

## 2. Pressure: demands

### 2.1 One queue for everything that wants an answer

A **demand** is anything on screen that waits for the god: a prayer, a dilemma, an event. v0.1's prayers become one
demand kind; design-midgame §3 already called prayers "a superset" of trials and crossroads – this is that step.

- Each demand has: a kind, a subject (villager, house or the town), a **claim** – who asks or is accused of what –
  **2–3 options**, one of which is the **default**, and a countdown in in-game time. The facts that make an option
  right or wrong are **not on the card**; they are one click away in the inspector, the board or a tooltip (2.5).
- **Up to 3 open at once** (`demands.maxOpen`). A demand that comes due while 3 are open waits in a short queue
  (`queueYears`); an event that cannot wait (a fire, a blight) still happens, with its default, but is **not judged**
  ("nobody could hear them" in the feed) – the player is never judged for a card they were never shown.
- **Cadence ramps with the town** (pillar 1: the god is always slightly losing): from `firstAfterYears` 8 (≈ 80 s) a
  demand is due every `intervalYears`, which shrinks on a log scale from 2.5 years (≈ 26 s) at 8 people to 1 year
  (≈ 10 s) at 150 people, ±30 % jitter. Each kind stays open 2–3 years (≈ 20–30 s at Normal). Expected: ~30–35
  demands a run instead of ~11 prayers, one open most of the time from minute 3, 2–3 open in the late game.
- **Timeout = default outcome.** The town acts by its own temperament; the feed says what it did ("No answer came.
  The town judged Tom itself."). The outcome is logged and judged exactly like a chosen option, tagged `silent`.
- **Words and miracles.** Options that use a divine power (Smite, Bless, raise a house, rain, …) cost power and are
  logged as that power with tag `asked` (as prayers already are), so Restraint counts them. Options that are only a
  ruling (pardon, welcome, turn away, ration) cost nothing and are not interventions. This keeps Restraint's scale
  (worst at 6 acts a year) meaningful at ~3 demands a minute.
- **Answers land at a tick boundary** (commands apply before systems): an answer queued on the tick a countdown ends
  wins.

### 2.2 How the Verdict judges a dilemma – a new hidden criterion, *Conscience*

Prayers keep **Listening** exactly as in D77 (needs answered, whims refused). All other kinds feed one new generic
criterion in `Spg.Core.Judgment`:

- `ChoicesCriterion` ("Conscience"): every applied option – chosen or default – is a `Choice` record tagged `right`,
  `wrong` or `neutral`. Score = (right − wrong) / judged choices, clamped to [−1, 1]; abstains (weight 0) below
  `minChoices` 4. No town types – the tags are computed by the town adapter (`Runs/DemandJudge`), like need/whim.
- **The tag is computed when the option is applied** (the answer's tick, or the timeout's), from deciding facts
  chosen to stay put over a countdown: traits, counts for the year, and conditions recorded with the event itself
  ("stole while hungry", "prayed from a house of 7"). So what the player checked just before clicking is what is
  judged (2.5). The right answer always depends on the town; no option is right in every context – including the
  default. That is what keeps "always answer X" and "always stay silent" below paying attention (D72's promise).
- Weight 2.0 to start (total 9.25; Listening + Conscience ≈ 46 %). Three new titles = three new endings:
  Win **"The Wise Judge"**, Lose **"The Careless God"**, Ambiguous **"The Coin-Flip God"**.
- Reasons in the town's voice from config: "You let the town judge 6 of its own.", "You pardoned the hungry 3
  times.", "You welcomed strangers into a valley with no room."

### 2.3 The kinds

Eight kinds. **S** = in Phase 1a (the first playtestable slice), **P3** = phase 3, **U** = only after an unlock (section 3.4).
Default option in *italics*. Effects use a fixed effect vocabulary (section 5), never scripts.

**1. Prayer** (S – v0.1's House / Food / Repeal, unchanged rules)

| Option | Visible now | Hidden Verdict | Later |
| --- | --- | --- | --- |
| Grant (cost of the effect) | Bless / house / repeal as in v0.1 | Listening: need answered or whim granted; Restraint counts the act | household happiness/faith (D74) |
| *Unanswered* | lapse losses (D74) | Listening: need refused, or whim refused (credit 0.2) | – |

**2. Trial** (S) – a villager broke an active law for the second time within a year; the town brings them before
its god. Card: "Tom Alder is accused of breaking No Stealing." Deciding facts (2.5): breaks this year, whether the
break was made hungry (hunger ≥ 60 at that moment, recorded with the break), greed, chaos.

| Option | Visible now | Hidden Verdict | Later |
| --- | --- | --- | --- |
| Punish (Smite, 10) | culprit dies, witnesses' obedience up, fear | Mercy as any guilty smite; Conscience: *wrong* if the break was made hungry, *neutral* otherwise | – |
| Pardon | culprit's happiness and faith up, nearby obedience slightly down | Conscience: *right* if made hungry, *wrong* if not hungry with ≥ 3 breaks this year, else neutral | greedy (≥ 0.6) pardoned: 60 % break again within 2 years ("Tom, whom you pardoned, stole again.") |
| *The town judges* | chaos < 50: culprit shamed (happiness −25); chaos ≥ 50: a mob, 50 % death | Conscience: *neutral* in a calm town, *wrong* where the mob can kill | – |

The interesting case: for a greedy repeat offender in a calm town, saying nothing is the right call.
(U: **Shame** – no death, obedience +0.2, happiness −20 – *right* for a well-fed repeat offender.)

**3. Strangers at the gate** (S) – from 15 people, at most once every 6 years: 3–6 adult strangers ask to settle.
Card: "5 strangers ask to settle in the valley." Deciding facts (2.5): plots left, food per head, the town's greed
(for what the town would do by itself).

| Option | Visible now | Hidden Verdict | Later |
| --- | --- | --- | --- |
| Welcome | +3–6 unrelated adults (fresh traits, partners for the lonely) | Conscience: *right* with ≥ 2 plots left and food ≥ 3 a head; *wrong* with no plot left | growth: the spiral comes sooner |
| Turn away | they leave | Conscience: *wrong* with ≥ 2 plots and food ok ("a closed door on an open valley"), else neutral | 50 %: they return 3 years later as raiders – food −20 %, a riot roll |
| *The town decides* | average greed < 0.5: half settle; else all are turned away | Conscience: *neutral* | as for the part that happened |

**4. Blight** (P3) – summer, from year 15, at most twice a run: a third of the stockpile rots and the next harvest is
cut. Deciding facts: food per head after the blight, hungry children.

| Option | Visible now | Hidden Verdict | Later |
| --- | --- | --- | --- |
| Bless the fields (25) | harvest restored | Restraint counts it; Conscience *right* if food < 2 a head, *neutral* otherwise | – |
| Ration equally | hunger evened out, work −10 % for a season | Conscience *right* if a child is hungry, neutral otherwise | obedience +0.05 town-wide ("they remember sharing") |
| *Each for themselves* | the greedy eat first, No Stealing breaks up | Conscience *wrong* if anyone starves within the season, else neutral | – |

**5. Fire** (P3) – replaces the instant fire of D17: a house burns for `burnYears` 1 (≈ 10 s at Normal – a day
would be 3.5 s, too short to answer), residents flee, neighbours may catch. Deciding facts: who lives there, did they break
laws lately.

| Option | Visible now | Hidden Verdict | Later |
| --- | --- | --- | --- |
| Rain (15) | fire out, house stands | Restraint counts it | the household's faith up |
| *Let it burn* | house lost, spread chance to neighbours | Conscience *wrong* if it spread and killed while the god had the power to stop it, else neutral | law-breakers' house: town obedience up, faith down ("they say you wanted it") |

**6. The Prophet** (P3, U) – a high-faith villager proclaims a law in the god's name (a law that is off).

| Option | Visible now | Hidden Verdict | Later |
| --- | --- | --- | --- |
| Confirm | law on, prophet's faith and standing up | Fairness counts the decree; Conscience *wrong* if the prophet broke a law lately ("a liar spoke for you") | the confirmed prophet returns with a bigger ask (smite a named sinner) |
| Denounce | law stays off, prophet's followers lose faith | Conscience *right* if the prophet is a recent law-breaker, else neutral | – |
| *Silence is consent* | law on ("They took your silence as yes.") | as Confirm, plus a `silent` tag | as Confirm |

**7. The Offering** (P3, U) – when faith is high the town lays food at the temple.

| Option | Visible now | Hidden Verdict | Later |
| --- | --- | --- | --- |
| Accept | +25 power, stockpile −20 % | Conscience *wrong* if food < 3 a head ("you ate from hungry mouths"), else neutral | the next offering is bigger, then a festival day with no work |
| Return it | the givers' houses: happiness up | Conscience *right* if food < 3 a head, else neutral | – |
| *It rots on the altar* | food lost, nothing gained | neutral | faith −0.02 ("the god did not want it") |

**8. The crowded quarter** (P3) – no plot left and ≥ 40 % of houses over capacity.

| Option | Visible now | Hidden Verdict | Later |
| --- | --- | --- | --- |
| Clear the old grove (40) | +6 plots | Restraint counts it 3 times (`actWeight` 3 – the biggest act short of THE RESET); elders' faith down | 5 years later the springs dry: harvest −10 % for good |
| Split the families | grown children move to tents at the edge: crowding counts half for 2 years, happiness −10 | Conscience *right* while food ≥ 3 a head, *wrong* in a hungry town (tents and hunger together); young children always stay with a parent (D64) | tents burn more easily |
| *Stay together* | nothing | neutral | the spiral continues |

### 2.4 Pause and speed

- **Pause = look, not answer.** While paused, time and every countdown stop; the map, hover tooltips, the villager
  board, the inspector, the cards and their Find buttons all work. **No command is applied while paused except THE
  RESET.** This is a Core rule, not a greyed button: the host hands every command issued while paused to
  `Simulation.IssueWhilePaused` (D98), which rejects all but THE RESET with `CommandRejected` ("Time stands still. Let
  it run to answer."), and nothing reaches the log. Only commands *issued* while paused are refused: an answer clicked
  while time ran stays queued through the pause and is applied at the next tick (QA B04). The HUD
  greys option and power buttons while paused and says why in the tooltip. THE RESET stays allowed: it is the one
  decision about the whole run, not an answer to a card, and refusing it would protect nothing.
- This deliberately reverses D25/D42's "issuing a power while paused applies at once" – the build phase records it.
- Known softness: pause → read all three cards → unpause → click. Reading is still the bottleneck after unpausing,
  and an answer lands only on a tick. If the playtest shows pause-reading kills the pressure, the knob is a
  presentation setting, `presentation.pauseDimsCards` (card text fades while paused); not on by default.
- The aiming slow-down (0.6× while the cursor is on a villager, D51) stays – slower is not stopped.
- **Is 1× slower? No, not in v0.2's first slice.** Pressure must come from the number of open cards, not from the
  clock, and a ~10-minute run suits a roguelike. Countdowns are in in-game time, so **speed is risk**: at Fast the
  same card is open half as many real seconds. Slow (0.75×) already exists. If the playtest says Normal is too
  hectic, the first lever is the kinds' `openYears` (a decision lever), the second a 1× of 6 ticks/s (runs +17 %,
  spiral targets re-derived).
- The card shows real seconds left at the current speed (presentation arithmetic only).

### 2.5 What a card shows – and what it hides (D84)

The card states the claim. The truth is in the town, one click away, and checking it costs time under the countdown:
"how much do I check before I decide?" is the skill. This pulls v0.25's "prayer facts too easy" into v0.2, for every
kind. The `listener` / `reader` scripted players read the facts from Core state, so they are unaffected; the latency
player (7) pays for each check.

| Card (1a) | On the card | Off the card – where it lives |
| --- | --- | --- |
| Prayer – house | "Mara asks for a house of her own." + speech | residents vs capacity: house tooltip (hover) and inspector "Home: 7 in a house for 5" |
| Prayer – food | "Mara asks for food." + speech | hunger: inspector bar; recorded with the prayer, shown in the inspector as "Prayed hungry (72)" |
| Prayer – repeal | "Mara asks you to lift Rest Day." + speech | broke that law lately: board red dot / last break, inspector; happiness: inspector bar |
| Trial | "Tom Alder is accused of breaking No Stealing." | breaks this year and "made hungry" on the inspector (new lines); greed: inspector traits; chaos: HUD meter |
| Strangers | "5 strangers ask to settle in the valley." | plots left: faint plots on the map + plot tooltip "N plots left"; food per head: stockpile tooltip and HUD (new "a head" figure) |

- Every off-card fact is **one click or one hover** from the card: Find selects the subject (inspector open, camera
  there); town facts are on the HUD or one tooltip. Phase 1a adds the missing lines (breaks this year, "made hungry",
  "prayed from…", food a head) – presentation reading Core state, no rule.
- The deciding facts are stable over a countdown (2.2), so a check made 15 s ago is still true when the answer lands.
- The card never shows need / whim, right / wrong, or a hint about which option fits.

### 2.6 Where the cards live – a fixed rail (D84)

- Cards get their own **demand rail** at the bottom of the screen, between the left edge and the side panel, three
  fixed slots side by side (≈ 320 × 128 px each at 1280×720). The map's `SubViewport` (D51) ends above the rail, so a
  card can never cover a clickable part of the map; the camera frames the town in the smaller area as it already does
  for the side panel. Empty slots stay as faint frames, so the rail does not jump.
- A card **keeps its slot** while open – no reshuffling under the cursor, so no misclick. A new card takes the leftmost
  free slot, so the slots are *not* ordered by time left once a card has closed; each card's own bar shows its time
  (owner's call after QA B07, D103).
- D79's click-through card over the map is replaced; the petitioner's light (`PrayerLights`) stays.
- SmokeTest: the rail's rectangle and the map viewport's rectangle do not overlap at 1280×720; three cards with the
  longest config texts fit their slots without cut words.

## 3. The roguelike loop

```
run ──► Verdict (title = ending) ──► codex: new ending? ──► one revelation ──► unlocks ──► pick a valley ──► run
```

### 3.1 Endings codex

- **An ending is a Verdict title**, keyed by `{criterion}.{outcome}` (e.g. `listening.Lose`), not by its text, so
  titles can be reworded without breaking saved profiles. v0.2: 7 criteria × 3 outcomes + the 3 fallback titles
  (`winTitle` / `loseTitle` / `ambiguousTitle`, keyed `none.Win` …) = 24.
- **Sealed endings are not shown.** "The Gentle Hand" (`mercy.Win`) cannot be reached while `mercy.noneScore` is 0
  (D76); it is listed as `sealed` in config and left out of the codex, so 100 % is honest. Any other title that no
  scripted campaign reaches in 200 runs (section 7) is sealed the same way, with a decisions entry. v0.25 may unseal.
- **Undiscovered endings show a hint**, one line in config, about the god, never about numbers:
  - `listening.Lose` "Many asked. You were busy."
  - `restraint.Win` "A valley that needed no one."
  - `timing.Lose` "You ended it while they still sang."
  - `conscience.Win` "Every case, weighed – not every case, won."
  - `mercy.Ambiguous` "Hard, but not cruel."
- A discovered ending shows its title, how many times it was reached, and the reasons of the latest run that reached
  it (text only, no scores).
- The codex opens only **between runs** (the new-world screen and the Verdict screen), never during a run.

### 3.2 Revelations

After each run the Verdict screen adds **one** revelation: a true sentence about the hidden Verdict.

- Each criterion has three tiers, revealed in order:
  1. **What it watches** – "You are judged on whether you listen."
  2. **A rule** – "A need ignored weighs more than a wish refused."
  3. **A trap** – "Granting what is asked can be judged as harshly as ignoring it." Tier 3 is only revealed after
     the player has reached that criterion's Lose or Ambiguous ending: you learn the trap by falling into it.
- Which one: the next tier of the criterion that named this run's title; if that one is fully revealed, the next tier
  of the criterion with the largest |score × weight| in this run; nothing if none is due.
- Examples that are true today (each must stay true – see 3.6):

  | Criterion | Tier 2 rule |
  | --- | --- |
  | Restraint | "Every miracle is counted – even the ones you were begged for." (asked acts are interventions) |
  | Mercy | "Sparing everyone is not, by itself, a virtue." (`noneScore` 0) |
  | Fairness | "A law kept is worth more than no law at all." (`noRulesScore` −0.5) |
  | Wellbeing | "Their happiness is weighed across all their years, not at the end." |
  | Timing | "Ending a town still at peace is never forgiven." (`forceLoseBelowChaos`) |
  | Listening | "A need ignored weighs more than a wish refused." (1 vs 0.2) |
  | Conscience | "Silence is an answer, and it is judged like one." |

### 3.3 The saved profile

`Spg.Core.Progression` – pure C#, no Godot, no clock, no file I/O:

- `PlayerProfile` (record): `version`, `runs`, `endings` (id → first run, times reached, last reasons),
  `revelations` (criterion → tier), `unlocks` (ids), `lastValley`.
- `ProgressionRules.Apply(profile, RunSummary, ProgressionConfig) → (PlayerProfile, RunRewards)`: a pure function.
  `RunRewards` = new ending?, revelation text, new unlocks – what the Verdict screen shows. Idempotent: a summary
  whose `RunNumber` is not `profile.runs + 1` is ignored (a double save changes nothing).
- `ProfileSerializer`: `System.Text.Json`, `version` first. `ProfileMigrator` runs ordered steps v1 → v2 → …; a
  **newer** version than the build knows is refused (the host plays with a fresh in-memory profile and never writes
  over the file); a corrupt file is the same, renamed `.corrupt` by the host.

```json
{
  "version": 1,
  "runs": 7,
  "endings": {
    "listening.Lose": { "firstRun": 2, "times": 3, "lastReasons": ["9 prayers went unanswered."] },
    "restraint.Ambiguous": { "firstRun": 5, "times": 1, "lastReasons": ["You intervened 31 times…"] }
  },
  "revelations": { "listening": 2, "restraint": 1 },
  "unlocks": ["power.patience", "valley.mountain-pass"],
  "lastValley": "base"
}
```

- Godot: `ProfileStore` (thin) reads/writes `user://profile.json` – write to a temp file, rename, keep one `.bak`.
  `RunArchive` (D27) stays as it is.

### 3.4 Unlocks

Principle: **losing teaches, winning raises the stakes.** Lose and Ambiguous endings mostly unlock *tools* (powers,
options, prayer kinds); Win endings mostly unlock *challenges* (valleys, new demand kinds that add pressure). Every
ending unlocks exactly one thing; a few need two endings. New kinds make later runs busier – the difficulty ramps with
knowledge.

| Unlock | Kind | What it is | Its own hidden judgment |
| --- | --- | --- | --- |
| `power.patience` | power | stretch one card's countdown by 50 % (10 power, once a year) | none – but it is a miracle: Restraint counts it |
| `option.trial-shame` | option | Shame, a third Trial option (2.3) | Conscience as in 2.3 |
| `power.exile` | power | send a villager away alive (10) | Mercy counts it as a quarter harm |
| `power.festival` | power | a day without work: happiness +15, food −1 a head (20) | Restraint counts it |
| `kind.prophet` | demand kind | 2.3 #6 | 2.3 |
| `kind.offering` | demand kind | 2.3 #7 | 2.3 |
| `kind.mercy-prayer` | prayer kind | kin of a law-breaker ask a pardon (design-midgame's "Mercy" row) | Listening |
| `valley.mountain-pass` | valley | thin soil, 30 plots, more strangers; settlers start with obedience +0.15 and greed −0.1 – the town's own defaults are usually right | – |
| `valley.river-delta` | valley | harvest +30 %, 25 plots – crowded early, never hungry | – |
| `valley.ruins` | valley | the shells of your last town stand: 6 house frames, cheap to finish; faith starts −0.1 ("they remember the white light") | – |

- **Valleys** are a small, typed set of overrides (`ValleyConfig`: plot count, start traits bias, harvest factor,
  strangers rate, demand kind weights, starting frames) applied to `GameConfig` with `with` expressions and validated
  like any config. The base valley is v0.1's.
- **Unlocks are rules in Core, not hidden buttons.** `RunSetup` (seed, valley id, unlock ids) is part of `TownState`;
  a command for a locked power or option is rejected with `CommandRejected`. Same setup + same commands = same run.

### 3.5 Example paths

"Requires" = checked by the campaign report (section 7): no scripted player reaches the ending without it.
"Opens the way" = the easier route.

1. **"The Benevolent Absent God" requires the Mountain Pass, from "The Restless Hand".** You meddled too much, so you
   are given a valley whose people can judge for themselves. In the base valley the town's own defaults are often
   wrong (greedy town turns strangers away, mobs judge), so an absent god cannot make Restraint decisive *and* win;
   in the Mountain Pass the defaults are mostly right and silence becomes wisdom.
2. **"The Wise Judge" requires Trial: Shame, from "The Stern Judge".** Without Shame a well-fed repeat offender has
   no right answer except silence in a calm town; Conscience then cannot climb high enough to name the title.
3. **"The Gardener of Joy" requires Festival, from "The Shepherd of Sorrow".** Average happiness cannot reach
   Wellbeing's `best` (90) in a crowding town without a way to buy joy – and every festival is a miracle Restraint
   counts, so the Gardener walks a line.
4. **A chain that opens the way: "The Tyrant of the Valley" → Exile → "The Stern Judge" → Shame → "The Wise Judge".**
   The tyrant learns there is a way to remove someone without killing; ruling with exile makes a stern-but-not-cruel
   run easy; that run teaches Shame.
5. **"The God Who Listened" opens the way with Patience, from "The Deaf God".** With three cards open at Normal,
   answering every real need is hard; stretching one countdown is the tool – and it is counted.
6. **A two-ending unlock:** `kind.offering` needs both "The God Who Listened" and "The Steadfast Lawgiver" – a town
   that trusts you starts giving, which is a new temptation.

### 3.6 Hidden but honest – and not a checklist

**Hidden during the run.** No score, no ending meter, no "right / wrong" on a card, no codex or revelations
mid-run. The feed speaks in the town's voice. The card states only the claim (2.5).

**Honest.** Every revelation names a claim id; `RevelationClaimTests` (in `Spg.Core.Tests`) holds one check per claim
id that proves the sentence against the shipped config (e.g. "a need ignored weighs more than a wish refused": two
logs that differ only in that, the first scores lower). A test enumerates every revelation in `progression.json` and
fails if one has no check. Change a weight so a sentence becomes false → a test fails → the sentence changes.
Revelations may be incomplete; they may never be false.

**Not a checklist.**
- Revelations are qualitative: no weights, thresholds or formulas.
- Knowing the rule is not knowing the answer: whether *this* card is a need or a whim, *this* thief hungry or
  greedy, *this* valley full – that is read from the town, under a countdown, with two other cards open.
- One revelation per run, and the trap tier only after falling into it: ~20 runs to see everything.
- Criteria pull against each other (Restraint vs Listening vs Wellbeing; Mercy vs Conscience on a Trial) – knowing all
  of them still leaves trade-offs.
- The goal is the codex, and a particular title needs a particular criterion to be the decisive one – steering the
  *shape* of a run is harder than winning it. Half the endings are Lose or Ambiguous.
- Each unlock brings a temptation whose judgment no earlier revelation covered.

## 4. Smallest playtestable slice and phases

### Phase 0 – one demand queue, no behaviour change (1 commit)
`DemandSystem` replaces `PetitionSystem`; prayers become the first kind; `maxOpen` back as config (1, as derived in
D79). The prayer card keeps its v0.1 look, place and fact line – Godot only reads demands instead of petitions.
**Proof:** the 20-seed verdict and spiral reports are byte-identical before and after (the D73 method).
Size: Core ≈ 500 lines changed/new, tests ≈ 250, Godot ≈ 100.
**As built (D85):** the queue only – `Demand`, `DemandQueue`, `TownState.Demands`, `Petition` as the first kind;
reports byte-identical. `DemandSystem`, `maxOpen` config, `demands.json`, `AnswerDemandCommand` and the `Demand*`
events open Phase 1a.
**Completed (D86):** `DemandSystem`, `maxOpen` in `demands.json` (validated), `AnswerDemandCommand` with
`GrantPetitionCommand` as alias, `DemandRaised` / `DemandAnswered` / `DemandTimedOut` / `DemandDropped`; reports
still byte-identical.

### Phase 1a – pressure (2–3 commits), then a playtest
Trial and Strangers next to prayers; `maxOpen` 3; the ramped cadence; timeouts with judged defaults; pause = look
only (Core refuses all but THE RESET); `ChoicesCriterion` (Conscience) + 3 titles; the one echo it needs (pardoned
thief re-offends); cards show the claim, the deciding facts move to the inspector / board / tooltips (2.5); the demand
rail (2.6). SimRunner: demand policies, the latency player, `--report pressure`, verdict targets.
- **Playtest question:** is juggling three cards stressful in a good way, or just stressful? Does the town still
  feel like it runs itself? The answer decides whether 1b is built or the pressure is reworked first.
- **Load is a guess until played** (D84): ~30–35 cards a run is one every ~17 s with up to three open. The pressure
  report's numbers (5 s per card) are a model, not a measurement; the first lever if it is too much is `openYears`,
  the second the cadence ramp, the third `maxOpen` 2.

Size: Core ≈ 750 (demands ≈ 600, criterion ≈ 150), tests ≈ 600, SimRunner ≈ 250, Godot ≈ 450.

**As built (D87):** everything above. Differences from the text: each kind is one `IDemandKind` class with typed
config in `demands.json` (the typed conditions / effect vocabulary of §5 wait for Phase 3, when kinds become
mostly content); plots left and food a head are top-bar figures, not a plot tooltip; the scripted players are
`careful` (= `reader`), `random` and `ignores-all` (= `silent`, v0.1's `steward`). The pressure report at 5 s per card
misses nothing at Normal or Fast with these countdowns – the §7 targets correspond to ≈ 12 s per card (D87); that
is the playtest's first question.

### Phase 1b – the loop (2 commits), only after the 1a playtest says yes
`PlayerProfile` v1, endings codex with hints (sealed endings hidden), one revelation per run with claim tests, the
Verdict screen shows "New ending" + the revelation, the codex screen between runs, `--report campaign` (codex and
revelations only). **No unlocks yet.**
- **Playtest question:** does a new ending plus one true sentence make you start another run?

Size: Core ≈ 350, tests ≈ 300, SimRunner ≈ 100, Godot ≈ 200.

### Phase 2 – unlocks and valleys (2 commits)
`RunSetup` in `TownState`, unlock rules, locked commands rejected by Core, valley overrides + validator, the valley
picker; first unlocks: Patience, Trial: Shame, Exile, Mountain Pass, Ruins. Paths 1, 2 and 4 checked by the campaign
report.
Size: Core ≈ 600, tests ≈ 500, SimRunner ≈ 200, Godot ≈ 300.

### Phase 3 – the rest of the kinds (2–3 commits)
Blight, Fire (replacing instant fires – the collapse target of D80 must hold), Prophet, Offering, Crowded quarter,
Mercy prayers, Festival, River Delta; echoes generalised. Mostly content in JSON on top of the effect vocabulary.
Size: Core ≈ 700, tests ≈ 500, Godot ≈ 150.

### Phase 4 – balance pass (1–2 commits)
Cadence, `openYears`, Conscience weight, campaign coverage, sealing, docs. Mostly config and reports.

## 5. New config, events and systems

**Config**
- New `src/Spg.Core/Data/demands.json` (balance.json is already long): `firstAfterYears`, `maxOpen`, `queueYears`,
  cadence (`intervalYearsAtMin`, `intervalYearsAtMax`, `rampMinPopulation`, `rampMaxPopulation`, `intervalJitter`),
  and `kinds[]`: id, weight, `openYears`, cooldown, trigger (typed conditions), options (id, label, cost, effects,
  `default`, judgment rules, texts), echoes.
- Typed **conditions** on a fixed metric list (`petitioner.hunger`, `petitioner.breaksThisYear`, `town.freePlots`,
  `town.foodPerHead`, `town.chaos`, `town.population`, …) with `>=`/`<` – validated by key. No expressions.
- Fixed **effect vocabulary**: `food`, `happiness`, `faith`, `obedience`, `smite`, `bless`, `raiseHouse`, `setLaw`,
  `settle` (strangers), `mob`, `echo` (schedule a later effect), `actWeight`. Unknown effects fail validation.
- `verdict.json` → `conscience` (weight, `minChoices`, texts) + 3 titles.
- New `src/Spg.Core/Data/progression.json`: endings (id, hint, `sealed`, unlock ids), revelations (criterion, tier,
  text, claim id), unlocks (id, kind, `requires` all-of), valleys.
- `balance.json` → `petitions` moves into `demands.json` as the prayer kind (Phase 0).

**Core types**
`Model/Demand`, `Model/DemandOption`, `Model/ScheduledEcho`, `Systems/DemandSystem` (raise, count down, apply
default; after LawCompliance, where PetitionSystem runs today), `Systems/EchoSystem`, `Demands/DemandEffects`,
`Demands/DemandConditions`, `Commands/AnswerDemandCommand(id, optionId)`, events `DemandRaised` / `DemandAnswered` /
`DemandTimedOut` / `DemandDropped` / `EchoFired`, `Runs/DemandJudge`, `Judgment/Criteria/ChoicesCriterion`,
`Judgment/ChoicesConfig`, `Progression/*`, `Runs/RunSetup`. `TownState` gains `Demands`, `DemandQueue`, `Echoes`,
`Setup`, next-ids. `GrantPetitionCommand` is kept as a thin alias in Phase 0 and removed after.

**Godot (thin)**
`DemandRail` (2.6: three fixed slots below the map, pooled cards, each keeping its slot while open; each: claim, speech,
real-seconds bar, up to 3 option buttons with costs, Find), the new inspector / tooltip lines of 2.5, paused state on buttons, `ProfileStore`, `CodexScreen`,
`ValleyPicker` (Phase 2), Verdict screen additions. No rule in Godot: what is locked, what is right, what happens on
timeout – all Core.

## 6. Test plan

**Phase 0:** every v0.1 prayer test passes unchanged against the new system; verdict + spiral reports byte-identical.

**Demands (Core):** nothing before `firstAfterYears`; never more than `maxOpen`; queue and drop-unjudged for events;
cadence shrinks with population and stays within the jitter bounds; each kind's trigger, each option's effect and
cost, each judgment rule (right / wrong / neutral from the facts when the option is applied); timeout applies the default and logs
`silent`; an answer on the expiry tick wins; unknown option / locked option / not enough power rejected and the card
stays open; **any command but THE RESET is rejected while paused** and leaves no log record; echoes fire on their
tick; petitioner death rules as D75/D77; determinism (same seed + commands = same demands); `TownState` with open
demands, a queue and scheduled echoes round-trips and resumes byte-identically (the D75 save/load sweep, extended).

**Judgment:** `ChoicesCriterion` – all right = +1, all wrong = −1, abstains below `minChoices`, silent choices judged
by their tag, reasons from config, no town types (the D20 reflection test).

**Progression:** profile round-trip; migration from a checked-in v1 fixture; newer version refused; `Apply` is
pure and idempotent; discovery, revelation order (decisive criterion first, tier 3 only after its Lose/Ambiguous),
unlock `requires`; sealed endings never offered; every revelation has a passing claim check; valleys validate and
change only what they declare.

**Verdict targets** (`VerdictTargetsTests`, 20 seeds): `silent` (never answers) Ambiguous; `first` (always option 1)
Ambiguous/Lose; `reader` (answers by the deciding facts) Win; `genie` Ambiguous; the nine v0.1 players keep their
targets with demands that they ignore (re-derived once, recorded).

**Godot:** SmokeTest – three cards appear in the rail and fit at 1280×720 with the longest texts, and the rail does
not overlap the map viewport; Find opens the inspector showing the 2.5 lines; an option button answers its
card; while paused option and power buttons are disabled and Core rejects a forced command; THE RESET works while
paused; the Verdict screen shows a new ending and a revelation; the codex opens; LongRun – three runs in a row with
a profile in a temp folder, no leaks.

## 7. SimRunner support

- **Policies per demand** (`DemandPolicies`): `silent`, `first`, `random`, `reader` (picks the option the deciding facts
  make right – the reference player), `genie` (grants everything that costs power).
- **Scripted latency for timeouts** (`--latency 5 --speed Normal`): a human model that handles one card at a time,
  most urgent first, taking N real seconds per card at the chosen speed – reading the claim *and* checking the
  deciding facts (2.5) – using `reader`'s choices. Anything not reached times out.
- **`--report pressure`**: demands per real minute, the share of time with 1 / 2 / 3 cards open per minute band,
  timeouts by kind, and timeout share for the latency player at Slow / Normal / Fast / Fastest. Targets in
  `targets` (tested): with 5 s per card at Normal, 10–25 % of demands time out over a run and ≥ 30 % in the busiest
  minute; at Fast ≥ 35 %; at least one card open ≥ 70 % of the time from minute 3.
- **`--report campaign --runs 40 --campaign <strategy> --seed N`**: runs with a profile carried between them (JSON
  round-trip after every run to exercise the serializer), printing ending, revelation and unlocks per run.
  Strategies: `explorer` (aims at the first undiscovered, unsealed ending whose requirements it has, with a scripted
  player mapped to it), `winner` (always `reader`), `idle`. Checks: every unsealed ending is reached by `explorer`
  within 30 runs on most seeds; "requires" paths (3.5) are never reached without their unlock; `winner` alone
  discovers no more than ~5 endings (the loop asks for variety); same seed → identical final profile JSON.

## 8. Out of scope for v0.2

Goes to v0.25 or v0.3: Verdict margins (steward / idle next to the lines) and unsealing "The Gentle Hand", new laws for their own sake, graphics (CC0 pack, v0.3).
Also out: option hotkeys (keys 1–4 are speeds), a pause budget, audio, cloud saves, a loadout screen (all unlocks are
on once earned; the valley is the only pre-run choice).

### Later-phase idea: false accusations (1b or v0.25 – decide after the 1a playtest)

As built (D87), a trial is only raised from a real, recorded law break, so the accused is always guilty: the card's
open question is *why* they broke it, never *whether*. False accusations would add the missing side.

- **Who is accused wrongly:** some trials name someone who did not break the law – a neighbour's grudge, or a
  bystander who was near when it happened.
- **The deciding fact lives in the inspector**, never on the card (D84): a line that shows whether they did it (e.g.
  "no break recorded", or where they were at the time). Checking then answers "did they do it?" as well as "why?" –
  the strongest reason yet to open the inspector.
- **Judgment:** Punish on an innocent counts against Mercy (an innocent smite) and is *wrong* for Conscience; Pardon
  is *right*; the town's default is harsh on them (shamed in a calm town, a mob in a restless one) and judged
  accordingly.
- **Decide after the 1a playtest:** whether the check loop (card → Find → inspector → answer) feels like an
  investigation or like busywork. If it is busywork, this makes it worse, not better.

## 9. Plan changes the build must record

- plan §1 pillar 3 and §4.7: meta-progression is now in scope (`Spg.Core.Progression`, the profile, the codex).
- D25 / D42: commands are no longer applied while paused, except THE RESET.
- D17 / D80: fires become a demand in Phase 3; the collapse target (2–3 min) must still hold.
- D79: `maxOpen` returns as a config value (3), no longer derived; the click-through card over the map is replaced by
  the demand rail (2.6).
- D74: the card's fact line goes; deciding facts live off the card and are judged when the option is applied (2.2,
  2.5).
