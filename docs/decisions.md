# Decisions log

Format: date – decision – reason – alternatives considered.

## 2026-11-04 – M1 scaffold

### D1. Godot project is not part of the root solution
- **Decision:** `StopPlayingGod.sln` contains Core, tests and SimRunner only. `godot/StopPlayingGod.Godot.sln`
  contains the Godot project + Core (this is the solution the Godot editor opens/builds).
- **Reason:** plan section 6 builds the Godot csproj separately; keeping it out of the root solution means
  `dotnet build/test StopPlayingGod.sln` works on machines without the Godot SDK restore and stays fast.
- **Alternatives:** one solution with everything (slower, couples Core CI to Godot.NET.Sdk).

### D2. Plain xUnit asserts instead of FluentAssertions
- **Decision:** tests use `Xunit.Assert`.
- **Reason:** FluentAssertions 8+ is under a commercial licence; the plan forbids paid dependencies and allows
  plain asserts. Avoids a licensing trap for a long-lived codebase.
- **Alternatives:** pin FluentAssertions 7.x (Apache-2.0) – possible later, but a pinned old major is tech debt.

### D3. Warnings are errors everywhere
- **Decision:** `Directory.Build.props` sets `TreatWarningsAsErrors`, `Nullable`, `LangVersion latest` for all projects
  (including the Godot one).
- **Reason:** plan asks for zero (undocumented) warnings; enforcing it in the build is the only reliable way.

### D4. Balance JSON is embedded in Spg.Core.dll and also copied to output
- **Decision:** `src/Spg.Core/Data/*.json` are `EmbeddedResource` (default config) and copied next to the dll
  (so they can be edited/overridden by tools).
- **Reason:** Godot loads Core from its own build folder; embedding removes any dependency on file layout at runtime
  and on Windows/Linux path differences.

### D5. Renderer = GL Compatibility
- **Reason:** works headless in the cloud and on any Windows GPU; the game is 2D placeholder shapes.

### D6. `tools/verify.sh`
- One script runs every check in plan section 6 and fails on Godot `ERROR:` lines. Used after each milestone.

## 2026-11-04 – M2 core simulation

### D7. Short years: 12 days per year, 1 tick = 1 hour
- **Reason:** plan wants 2 → 200 people in 30–40 in-game years *and* a 15–25 minute session. 40 years × 12 days ×
  24 h = 11,520 ticks ≈ 24 min at 8 ticks/s. Real-length years would need 350k ticks.
- **Alternatives:** 365-day years with very fast ticks (huge tick counts, nothing visible happens per tick).

### D8. System order: Needs → Aging → Decision → Activity → FoodSpoilage → Housing → Reproduction → Death → Stats
- The plan's order (Needs → Aging → Work → Reproduction → LawCompliance → Chaos → Death) is kept in spirit, but
  "Work" is split into **Decision** (utility AI picks an intention) and **Activity** (carries it out). In M3
  **LawCompliance runs between Decision and Activity**, because a law can only be obeyed or broken *before* the act
  happens (e.g. Rest Day turns intended work into rest). Chaos and Divine Power run after Reproduction, Death last.
- Defined once in `SystemPipeline`.

### D9. Hunger direction
- `Hunger` 0 = full, 100 = starving (matches the word); `Energy`/`Happiness` 100 = best. Documented on `Needs`.

### D10. Reproduction model
- Eligible couples choose the `Reproduce` activity once a day (at `decision.reproduceHour`); `ReproductionSystem`
  rolls `chancePerAttempt × fertility factor`. No pregnancy phase; a per-mother cooldown instead.
- Couples hold off while the stockpile is below `minFoodPerCapita × population` – this stops early famines that
  killed the First Two in some seeds.
- A hard `populationCap` (600) protects frame rate; normal play should never reach it.
- **Why an activity and not a hidden daily roll:** the *Limit of Children* law (M3) needs an intention to forbid.

### D11. Wanderers (immigration)
- The First Two's children are all siblings and siblings may not pair (cousins may). Without outsiders the town
  dies with the second generation. Wanderers arrive (daily chance) **only** while a single adult has no possible
  partner and population < `immigration.maxPopulation`.
- **Alternatives:** allow sibling pairs (no), spawn more founders (breaks "starts with just two people").

### D12. Child labour and food spoilage
- Children from `work.childWorkAgeYears` (8) gather at half efficiency – otherwise every large family starved.
- 2 % of the stockpile rots daily, so a good economy doesn't make food (and Bless) meaningless forever.

### D13. Stable builder roles
- Whether a worker builds or gathers is a hash of their id (`work.builderShare`), not a per-tick roll, so villagers
  don't teleport between field and building site every hour. Building happens only when people/house exceeds
  `work.buildWhenPeoplePerHouseAbove` and food per capita is fine. One construction site at a time.

### D14. Houses never move people out when a single couple lives there
- Empty houses take the youngest couple (+ their children) from the most crowded house, or a single adult.

### D15. RNG state is not part of `TownState` yet
- `SeededRandom.State` is public so save/load (out of scope) can persist it next to `TownState`.

## 2026-11-04 – M3 laws, chaos & divine powers

### D16. Laws judge *intentions*
- Each law is an `ILawRule` (`Laws/`): `IsRelevant` (does the villager's intended activity matter to this law?),
  `Obey` (rewrite to the lawful activity), optional `OnBroken` / `ApplyStandingDecision`.
  - *Limit of Children*: a couple at `childLimit` intending `Reproduce` → obey = socialise.
  - *No Stealing*: greedy villagers sometimes intend `StealFood` (2.5 meals). Without the law that is legal
    hoarding (no event); with it, obey = a normal meal.
  - *Rest Day*: intended work on the rest day → obey = socialise (+happiness). Decided **once per villager per
    rest day** (hourly rolls made one villager break the law ten times a day).
  - *Worship*: at the worship hour every awake, non-eating villager → obey = worship (faith +).
- Break chance (`BreakChanceModel`) = base + weights × (1−obedience, 1−faith, greed, unhappiness, crowding) +
  `extraChancePerActiveLaw` × (active laws − 1), ×2 during mass defiance, inspiration adds obedience, clamped.
  **More laws = more opportunities and a higher chance per opportunity.**

### D17. Chaos is a smoothed target
- target = crowding above comfort × w + hunger above comfort × w + `LawBreakPressure` × w + unhappiness × w.
  `LawBreakPressure` is +1 per break with exponential decay (half-life ≈ 3 days). Chaos drifts toward the target
  at `driftPerHour`, so it reads as a tide.
- Law pressure is an *absolute* count, so the same per-person lawlessness causes more chaos in a bigger town –
  growth itself is the enemy.
- Thresholds 25/50/75/100 publish `ChaosThresholdCrossed` (rising and falling). At 100 → `TownLost` (once,
  sticky `TownLostAtTick`); the run does **not** end.
- Daily chaos events: riot (≥50: happiness crash, few deaths, food loss), fire (≥65: a house burns, residents
  homeless, some die), mass defiance (≥80: break chances ×2 for 4 days).

### D18. Housing throughput is capped (`work.maxBuilders`)
- At most 2 villagers build at once and a house costs 120 work-hours, so houses grow roughly linearly while people
  grow exponentially → crowding is the inevitable long-term chaos driver even with no laws (pillar 1).

### D19. Divine Power & commands
- Power regenerates from total faith plus a trickle, capped at 100. Bless 15, Smite 10, Inspire 20, Decree and
  Reset free. Insufficient power → `CommandRejected` event, command returns false.
- Smite makes witnesses more obedient (fear) and everyone slightly unhappier; `VillagerSmitten` records whether
  the victim broke a law in the last 3 days (for the Mercy criterion).
- Decrees: law changes in the same tick count as one decree; each decree costs everyone
  `faithLossPerRecentChange × recent-change pressure` faith (first change in a while is free).
- Reset publishes `ResetInvoked` (population, chaos, happiness at that moment), kills everyone with cause `Reset`
  and ends the run; `RunEnded` fires exactly once (`SimContext.EndRun` is idempotent).
- Area powers (Bless/Inspire) take a centre tile; Godot uses the selected villager's tile or the plaza.

## 2026-11-04 – M4 judgment

### D20. Generic judgment module + town adapter
- `Spg.Core.Judgment` knows only `ActionLog` / `ActionRecord` (tick, source, kind string, subject, tags, value),
  `IRunRecord` (log, duration, named metrics), `IVerdictCriterion`, `VerdictEvaluator`, `Verdict` and its config
  records. A reflection test enforces that no Judgment type references any other Spg.Core type.
- `Spg.Core.Runs.RunJudge` is the town-specific adapter: it subscribes to domain events, writes `ActionRecord`s
  into `TownState.Log`, computes metrics (`RunMetrics`) at `RunEnded`, evaluates, builds `RunSummary` and publishes
  `VerdictDelivered`. The vocabulary (`TownActionKinds`) is referenced from `verdict.json`, so the criteria are
  configured, not coded, for this game. A second game writes its own adapter + vocabulary.
- Not every `LawBroken` is logged (tens of thousands per run); law-breaking enters via metrics instead.

### D21. Criteria scoring
- Every criterion scores in [-1, 1]; weighted mean → Win ≥ 0.2, Lose ≤ −0.2, else Ambiguous.
- Restraint and Fairness are **per in-game year** (with a 2-year floor); Mercy is **absolute** (a life taken weighs
  the same in a short run); innocent smites weigh double. Several decrees in one tick are one decision; changing
  the same law again within 6 days is a "reversal".
- Reset timing: chaos at reset mapped 20 → −1 … 90 → +1, minus 0.15 per year the town spent "lost" before the
  Reset. Extinction (no Reset) scores −0.4.
- Title = rule (outcome, decisive criterion) from verdict.json; decisive = most extreme score in the outcome's
  direction, ties go to the earlier criterion (so an untouched run reads "The Benevolent Absent God").
- All reason texts are templates in verdict.json (`{count}`, `{crime}`, …) – wording and future localisation need
  no code changes.

### D22. `RunSummary` is the meta-progression hook
- Serializable record (seed, end reason, years, population, deaths by cause, laws broken, player actions, peak
  chaos, Verdict). Godot saves one JSON per run under `user://runs/`; a future skill tree reads that history.

### D23. Crowding weight raised (12 → 18)
- With the population cap an untouched town plateaued and chaos *receded*; now crowding alone takes it past 75
  around year 50.

## Where out-of-scope features plug in (plan §4.7)
- **Skill trees / meta-progression:** read the saved `RunSummary` history at the start of a run and translate
  unlocks into a modified `GameConfig` (`with` expressions) and/or extra `ICommand`s / `ISimulationSystem`s.
- **Exploration / god avatar:** a new presentation scene plus an avatar position in `TownState`; powers become
  commands with a range check. No change to existing systems.
- **Save/load UI:** `TownStateSerializer` + `SeededRandom.State` already round-trip; add a `Simulation` constructor
  that takes a loaded state (and re-attach `RunJudge`).
- **Audio:** subscribe to the same domain events the visuals use (`GodotEventBridge` in Godot).
- **Real art:** replace the `_Draw` code in `TownView` / sprite nodes; Core is untouched.
- **Localisation:** reason/title templates already live in verdict.json; HUD strings would move to Godot
  translation CSVs.
- **Multiplayer:** commands are already data and applied at tick boundaries (lockstep-ready); out of scope.
- **Judging the player in a second game:** reuse `Spg.Core.Judgment` with a new adapter and verdict.json.

## 2026-11-04 – M5 Godot presentation

### D24. UI is built in code, scenes stay minimal
- `Main.tscn` is a single node with `Main.cs`; the town view, villager layer, HUD, screen effects and Verdict
  screen are created in `_Ready`. Hand-writing complex `.tscn` files without the editor is fragile; code-built
  placeholder UI is easy to review and diff. Real art/UI later can move into scenes without touching Core.
- `Ui.cs` holds the few style helpers (StyleBoxFlat panels, labels, bars) – no theme assets.

### D25. Time & speed
- `Main.TicksPerSecondAt1x` (exported, default 8 → one in-game day = 3 s at 1x). Speeds: pause, 1x, 2x, 4x;
  at most 64 ticks per frame. `TurboTicksPerFrame` (not exported) is the smoke test's fast-forward.
- Presentation timing is not balance, so it lives on the node (editable in the inspector), not in balance.json.
- Issuing a power while paused runs exactly one tick so the act is visible immediately.

### D26. Juice
- Villagers glide between tiles (0.6 s tween, stable per-villager jitter so crowds don't stack), coloured by age
  group (child blue, adult gold, elder grey); law breakers flash red; Smite = screen shake + red flash; riots and
  fires = red flash; THE RESET = white fade, Verdict appears at full white. The Reset button needs two clicks
  within 3 s.
- The HUD shows chaos (the visible symptom) but **never the Verdict score**; the Verdict screen shows outcome,
  title, reasons and stats – not the numeric score either.

### D27. Run archive
- Each `VerdictDelivered` writes the `RunSummary` JSON to `user://runs/` (on Windows:
  `%APPDATA%\Godot\app_userdata\STOP PLAYING GOD!\runs`). Local only.

### D28. Screenshot tool
- `godot/Tests/Screenshot.tscn` fast-forwards and saves a PNG; needs a display (used with `xvfb-run` in the
  cloud to visually check layout). Not part of the required checks; screenshots are not committed (no binaries).

## 2026-11-04 – M6 balance & polish

### D29. The 1x speed is balance data (supersedes part of D25)
- **Decision:** `targets.ticksPerSecondAt1x` (10) lives in balance.json next to the spiral target
  (`spiralChaos` 75 within `spiralMinMinutes`–`spiralMaxMinutes` = 15–25 real minutes). Godot's exported
  `Main.TicksPerSecondAt1x` now defaults to 0 = use the config; a non-zero inspector value still overrides it.
- **Reason:** the M6 target is stated in real minutes, so SimRunner, tests and the game must share one
  ticks→minutes conversion. Keeping it only on the Godot node meant the target could not be checked headless.
- **Alternatives:** keep it Godot-only and hard-code 8 in SimRunner (two sources of truth).

### D30. How the spiral was tuned
- Measured with `SimRunner --report spiral` over 10–20 seeds and four play styles (untouched, all laws,
  Limit of Children only, scripted meddler). Raising the speed alone (8 → 10) already put untouched/all-laws
  medians at 23–25 min; the rest came from a shorter childhood (adult at 14, field work from 7) and a weaker
  Limit of Children (limit 4, crowded couples defy it). House cost and fertility were tried and rejected: they
  barely moved the timing because the birth cooldown and generation length dominate.
- Result: medians 19–24 min for all four styles; 20/20 seeds in the window untouched and with all laws.
- **Alternatives:** much faster speed (15+ ticks/s) – makes the daily rhythm unreadable; much higher fertility –
  growth was already "absurd but on theme".

### D31. Divine Power is generous early, capped late
- Start 50 (was 30), base regeneration 0.2/h (was 0.05/h): ≈ 58 power per in-game year before faith counts, so
  the god can act several times in the first minutes. The 100 cap keeps hoarding pointless, and Restraint
  (worst at 6 acts/year) makes spending everything a judged choice – power availability is the temptation.

### D32. Restraint wording by count + dominant kind; Ambiguous titles by lowest score
- Restraint texts: none / low (≤ `lowMaxCount` = 8 acts) / mid / high, plus `{mostly}` = ", most often by
  <phrase>" when one kind is a strict majority (`dominantShare` 0.5; ties name nothing). Kind phrases are config.
- Ambiguous verdict titles use the lowest-scoring criterion (what held the god back), the same rule as Lose;
  Win keeps the highest. Avoids praising-sounding titles chosen for the wrong reason.

## 2026-11-04 – Pacing & stability pass (after M6)

### D33. Chaos is pressure from the first minutes, not a late cliff
- **Problem (playtest of M6 numbers):** chaos ≈ 0 for the first ~15 real minutes, then a spike; food per villager
  swung between 1 and 30 (thousands in store), average hunger and happiness were flat (~28 / ~72).
- **Decision – chaos formula:**
  - crowding enters as `crowdingWeight × ln(people per house / comfortable)` and law breaks as
    `lawBreakWeight × √pressure`. Both quantities grow exponentially with population; diminishing curves turn steady
    exponential growth into steadily rising chaos.
  - crowding, hunger and unhappiness are multiplied by a **size factor**: `minSizeFactor` (0.65) for the First Two,
    rising on a log scale to 1 at `sizeReferencePopulation` (300). A hamlet's troubles are small problems, a city's
    are disorder. Law pressure is already an absolute count and is not scaled.
  - hunger enters as the **share of hungry villagers** (hunger ≥ `hungryLevel` 60) instead of average hunger:
    averages hide shortages because people eat at 50.
- **Alternatives:** a pure population term (not one of the plan's chaos sources), slower drift (only delays spikes),
  higher fertility (makes the late cliff steeper).

### D34. Food is a tight homeostat with seasons
- Harvest swings ±40 % over the in-game year (`work.harvestSeasonAmplitude`, `GameClock.Season`); spoilage 5 %/day.
- Scarcity makes people work: work score + `decision.workUrgencyWeight × shortage`, where shortage = how far food per
  villager is below `decision.foodTargetPerCapita` (4). Food hovers around a few days of meals and dips every winter
  instead of piling up or collapsing. Without this homeostat every tighter setting either starved the First Two or
  went back to surplus.
- Couples hold off below 2.5 food per villager (was 4); builders need only 1.5 per villager (was 3), otherwise tight
  food blocked the second house forever.
- Bless scales with the town: `blessFood + blessFoodPerVillager × population` (40 + 2/villager), so it still matters
  when the stockpile is a few days deep.
- The HUD shows "(lean season)" / "(good harvest)" next to food so dips are explainable.

### D35. Happiness reacts to the town
- Crowding now uses the villager's **own house** (so the first house feels it), −3 per person above comfort.
- Laws chafe: −3 per active law × (1 − obedience). Fear: −0.1 per point of chaos (a stable feedback loop that turns
  trouble into a spiral; 0.25 made happiness collapse to ~0). Hunger hurts from 40 (was 60). Base 70 (was 65).

### D36. Builders are ranked, never zero
- Builders are the ceil(builderShare × adults) adults with the lowest id-hash (≥ 1, ≤ maxBuilders). Before, each
  villager's role came from its own hash, so in some seeds neither founder could ever build and the opening differed
  wildly between seeds. Houses are built when people per house exceeds 5 (was 4).

### D37. Pacing is measured per real minute
- `SimRunner --report minutes` prints, per real minute at 1x, the median across seeds of population, food per
  villager, hunger, hungry share, happiness, laws broken and chaos. `PacingTests` pins: median chaos during minute 5
  > 10 and the medians of minutes 5–9 < 10–14 < 15–19, for untouched and all-laws runs (7 seeds); and food per
  villager never exceeds 25 while dipping below 4.
- Verdict weights were deliberately **not** changed. Note: happiness now averages ~45–55, so Wellbeing scores
  negative in most runs (an untouched run still Wins; see progress.md). Revisit with the Verdict.

### D38. Reason templates pluralize
- `ReasonText` supports `{key|singular|plural}`; the word agrees with how the number is printed ("1 person",
  "2 people", "1.5 people"). Every `{count}`/`{years}` template uses it; the innocent-victims text no longer says
  "1 of the 1 people". A reflection-driven test renders every template with 1 and 2.

### D39. No per-frame Godot allocations; a long soak run guards it
- VillagerDot and ScreenFx animate with timers driven from `_Process` (no Tween objects); the HUD caches the chaos
  bar's StyleBoxFlat and only touches widgets whose value changed; EventFeed and VerdictScreen reuse fixed label
  pools; TownView reuses its occupancy dictionary.
- `Tests/LongRun.tscn` (≈ 50 in-game years, all laws, Bless/Inspire/Smite, Reset + Verdict, a second world, quit)
  runs in verify.sh as `godot --headless --path godot --fixed-fps 30 res://Tests/LongRun.tscn` and fails on any
  `leaked` / `ERROR` / `FATAL` line. `--fixed-fps 30` at 8 ticks per frame is what reproduced the old bug headless
  (20,046 "Leaked unsafe reference" lines and an abort at quit with the M6 scripts; 0 with the fix). Without fixed
  fps, or with faster fast-forwarding, the old code also passed – so those settings matter.

## 2026-11-04 – Code review fixes

### D40. Runs are resumable (review Group A.1)
- **Decision:** everything a run needs lives in `TownState`: `RngState` (copied from `IStatefulRandom` after every
  tick and every paused command), `PendingCommands` (polymorphic JSON via `[JsonDerivedType]` on `ICommand`),
  `Reset` (`ResetRecord`: what THE RESET saw) and `EndReason`. `RunJudge` no longer keeps private state.
  `Simulation.Restore(config, state)` rebuilds context, systems and judge; an already-ended run gets its Verdict
  rebuilt without re-publishing events.
- **Proof:** `SaveLoadTests` – 1000 ticks, save with two commands queued, load, 1000 more == 2000 straight
  (byte-identical state JSON).
- **Alternatives:** saving the `Simulation` object graph (fragile), saving a command replay log only (slow loads).

### D41. "Town lost" is a latch with hysteresis; the spiral is inevitable (review Group A.2)
- Lost at `chaos.lostLevel` (100), recovered only below `lostLevel − lostHysteresis` (85); `TownLost` /
  `TownRecovered` events, both logged. `LostTicks` grows only while lost; the Verdict's suffering metric uses it
  (before: time since first lost, even after recovery). The HUD shows "TOWN LOST" only while lost.
- **Population cap:** an untouched town hit the 600 cap at minute ~23, births stopped, houses and food caught up
  and chaos fell from ~92 back to ~20 by minute 37 – contradicting pillar 1. Fix: **unrest**, lasting scars that
  riots (+0.3), fires (+1.5) and mass defiance (+2.5) leave behind, decaying 0.3 %/day and adding 1 chaos per point.
  Fires and defiance only happen near the top, so unrest barely changes the climb (spiral medians 20.2 / 18.4 min
  untouched / all laws, 20/20 seeds in the window) but keeps a spiralled town spiralled: chaos stays ≥ ~88 through
  minute 40 at the cap. `BalanceTests.UntouchedTown_StaysSpiralled_EvenAtThePopulationCap` pins it.
- **Alternatives:** raising the cap (frame rate), a hard house limit (static ~60 chaos, still calms with food),
  stronger riot scars (turned the last minutes into a cliff and moved the all-laws spiral to minute 15–16).

### D42. No game rule in Godot: paused commands (review Group A.3)
- `Simulation.ApplyPendingCommands()` applies queued commands *now* without advancing time, resolves the deaths they
  caused and checks for extinction. Godot's `Issue()` calls it while paused instead of running a tick. Commands
  applied while paused share the current tick, so several decrees are one decision (Fairness and faith cost).

### Pacing numbers after Group A (20 seeds)
```
--laws none: median 20.2 min (min 18.7, max 22.9); 20/20 seeds in window; spiralled 20/20 -> ON TARGET
--laws all: median 18.4 min (min 16.6, max 21.2); 20/20 seeds in window; spiralled 20/20 -> ON TARGET
```

### D43. Verdict fixes (review Group B)
- **Reset before the first daily sample** (4): average happiness falls back to the happiness at that moment
  (the Reset snapshot) instead of 0, which used to make very short runs "miserable".
- **Title by contribution** (5): titles rank criteria by score × weight, the same measure that orders the
  reasons, so the title names the criterion the first reason is about. Changes titles: an absent god who ends a
  lost town is now "The Merciful End" (timing +2 beats mercy +1.5); a smiter who wipes a peaceful town is "The
  Impatient Destroyer" (timing −2 beats mercy −1.5). Weights are unchanged.
- **Smite + Reset in one tick** (6): `PendingDeath ??= Reset` keeps the smite; already-doomed villagers are
  excluded from the Reset's population and happiness snapshot.
- **Reset-timing middle band** (7): `timing.lateTextMinChaos` (85) – "only when all was lost" above it, "while the
  town was coming apart" for a positive score below it, "still at peace" for a negative score.

Verdicts after Group B (`--seed 42 --years 40 --strategy none|smite|meddle`):
```
VERDICT: Win – "The Gentle Hand" (hidden score 0.40)
VERDICT: Lose – "The Impatient Destroyer" (hidden score -0.36)
VERDICT: Ambiguous – "The Restless Hand" (hidden score 0.12)
```

### D44. Config records per chaos event + validation (review Group C.8)
- `ChaosEventConfig` (one record for riot/fire/defiance with fields each event ignored) is replaced by
  `RiotConfig`, `FireConfig` and `DefianceConfig`; the unread JSON keys (`durationDays` / `breakChanceMultiplier` on
  riot and fire, `happinessLoss` / `deathChance` / `foodLoss` on defiance) are gone. A scan for config properties
  that no Core/tool/Godot code reads found only `targets.growthPopulation` / `growthWithinYears`, which are balance
  goals read by the growth test – kept.
- `ConfigValidator` (`GameConfig.Validate()`) checks ranges (chances in [0, 1], percentages in [0, 100], positive
  sizes/costs), consistency (adult < elder < max age, hours within the day, rest day within the week, min ≤ max,
  lose < win threshold) and strictly ascending chaos thresholds. `ConfigLoader` throws `InvalidDataException`
  listing every problem by its JSON key (e.g. `work.builderShare = 1.5 must be in [0, 1]`).

### D45. Stronger tests (review Group C.9)
- Same law, same villagers, same opportunity: Worship is broken more often with four laws active than alone
  (isolates the per-law effect from "more laws = more opportunities").
- `Determinism_WithCommands` asserts the Smite (and both decrees) were actually applied.
- The surprise tests assert *why*: the chaotic-town Win comes from restraint = 1, mercy = 1 and positive timing
  (not wellbeing); the tidy-town Lose from mercy = −1 and negative timing, with smiting in the first reasons.

### D46. Low-severity review items 12–18 (review Group D)
The review items were received as one-line summaries; this is how each was read and fixed.
- **12 – event handlers:** `EventBus` wraps each handler in try/catch, so one throwing subscriber can neither starve
  the others nor abort a tick halfway. With an error callback (Godot: `GD.PushError`, which `verify.sh` treats as a
  failure) delivery continues; without one, delivery completes and the exception is rethrown (strict for
  tests/tools). `HandlerErrors` counts them.
- **13 – partner meal:** the evening "try for a child" no longer overrides a partner who is eating/stealing food;
  `FamilyRules.CanTryForChild` also requires the partner's hunger ≤ `decision.reproduceMaxHunger`.
- **14 – immigration sampling:** pairing used to sample `pairingCandidates` men *with replacement* and called a
  woman "lonely" (which summons wanderers) if the sample happened to hold only relatives. Now the compatible set is
  computed exactly and the partner is picked uniformly from it; `housing.pairingCandidates` is removed.
- **15 – per-couple children:** `Villager.ChildrenWithPartner` (reset to 0 when a couple forms, +1 for both
  parents per birth) is what Limit of Children counts; `ChildrenCount` stays as a lifetime statistic. A widow who
  remarries starts again at zero with her new partner.
- **16 – UI numbers from config:** power buttons show their costs, tooltips quote costs, food, radii, durations,
  the child limit, the rest day and the worship hour from config; the chaos-meter colours follow
  `chaos.thresholds`; "good harvest / lean season" uses ±amplitude/2; the stockpile bar is full at
  2 × `decision.foodTargetPerCapita`.
- **17 – house plot reuse:** `TownLayout.FreePlot(state)` returns the free plot closest to the centre, so burned
  plots are rebuilt and houses never stack on the last plot when indices ran past the map (the old
  `HousePlot(NextHouseId − 1)` did). A full valley means nobody builds (`NeedsHousing` requires room).
- **18 – divine-act count:** `InterventionCounter` is the single definition – player records of an intervention kind,
  one act per (tick, kind) so a decree changing three laws is one act. Restraint and `RunSummary.DivineActs`
  (renamed from `PlayerActions`, which also counted the Reset and each law separately) both use it, so the Verdict
  screen and the reasons agree.

Spiral after Group D (20 seeds):
```
--laws none: median 20.6 min (min 19.2, max 21.7); 20/20 seeds in window; spiralled 20/20 -> ON TARGET
--laws all: median 18.2 min (min 16.3, max 21.9); 20/20 seeds in window; spiralled 20/20 -> ON TARGET
```

### D47. Review items 12–18 checked against the full review text (2026-11-04)
- The full wording of items 12–18 was compared with the readings in D46; all seven match what the review asked
  for, so no further code changes were made:
  12 handler exceptions escaping mid-tick – fixed in `EventBus` itself (per-handler try/catch) rather than by
  wrapping each `GameSession.On` handler; GameSession's bus reports through an error callback, so every handler
  registered via `GameSession.On` is covered (and Core subscribers too). 13 partner skipping a meal, 14 sampling with
  replacement / false loneliness, 15 lifetime vs. shared children, 16 hard-coded chaos colours (25/50/75) and the
  food bar's `/ 10`, 17 stacking on the last plot / burned plots never reused, 18 divine acts including the Reset
  – each fixed as described in D46.
- Items 10 and 11 are recorded in progress.md as next-iteration refactors (not implemented).

## 2026-11-04 – Windows playtest pass (calm 1x, camera, legend, procedural art)

### D48. Art: Option B (procedural), the "no binary art" rule stays
- **Decision:** everything is drawn from primitives in `godot/Scripts/Art.cs` – little people (head, hair, body
  coloured by age group, skirt, walk bob, legs, facing), cottages with roofs/doors/windows (lit at night), temple
  with spire, crates-and-sacks stockpile, crop rows coloured by the season, trees, rocks, grass tufts, a river,
  dirt paths, shadows; plus a day/night tint and pooled particles (fire + smoke, Bless sparkles, Inspire motes,
  Smite lightning, riot sparks) and a red "!" over law breakers.
- **Reason:** Option A needed the Kenney "Tiny Town" pack in `godot/Assets/kenney_tiny-town/`, but it is not in
  the repository on any branch, so the plan's "no binary art" rule is unchanged. Swapping in the pack later only
  touches `Art.cs`/`TownView`/`VillagersLayer` (presentation).
- **How it stays cheap:** all villagers are drawn by one node in one pass (sorted by y with a cached comparer);
  vertex buffers are reused; the town redraws only when a tick happens; particles live in a fixed struct pool.
  The long run (`--fixed-fps 30`) still reports no leaks.

### D49. Calm 1x by rescaling the calendar, not by running the clock fast
- **Decision:** 1x = 2 in-game hours per real second (a day ≈ 12 s); a year is 3 days (was 12), and life is about
  20 % shorter (adult 11, elder 44, max age 68, fertile until 36, child work from 6). Per-hour needs are unchanged,
  so the daily rhythm (eat, work, sleep) reads the same; every per-day rate that drives *yearly* change was scaled
  so its per-year effect is about the same: births (chance 0.7 per attempt, 1-day cooldown), pairing (0.5/day),
  wanderers (0.25/day), old age, house cost (30 work-hours), Divine Power regen (0.8/h + 0.008/h per faith),
  chaos-event chances (riot 0.4, fire 0.35, defiance 0.5 per day, defiance lasts 1 day), unrest decay (1.2 %/day),
  Fairness reversal window (2 days). Seasons are now smooth over the year (by the hour) instead of per day.
- **Map:** 28 × 22 tiles (was 48 × 30) with 3-tile field bands, so fields are ~10 tiles from the centre and visible;
  still ~110 house plots. Countryside (forest, rocks, river) is drawn around it from the world seed, and trees
  inside the map recede as the town grows.
- **Result:** spiral median 18.9 min untouched and with all laws (20/20 seeds in the window each); pacing tests
  (chaos > 10 by minute 5, rising) and the cap-inevitability test pass unchanged in intent.
```
--laws none: median 18.9 min (min 16.8, max 20.9); 20/20 seeds in window; spiralled 20/20 -> ON TARGET
--laws all: median 18.9 min (min 16.3, max 24.1); 20/20 seeds in window; spiralled 20/20 -> ON TARGET
```
- **Alternatives:** fast clock with slow-motion visuals (Core would still race; laws/events per real second
  unreadable), keeping 12-day years (the run would last ~95 minutes at a 12-second day).

### D50. Speeds, aiming, camera
- Speeds: pause, 0.5x, 1x, 2x, 4x (keys 1–4, Space). While the mouse hovers a villager over the map, time runs at
  0.25x (HUD shows "· ¼x"); the click/hover radius is ≥ 0.9 tile and ≥ 24 screen px.
- Walking is presentation-only: 3 tiles/s at 1x scaled by speed, with a catch-up so long trips arrive within ~4
  in-game hours; villagers face where they walk and show what they do (basket, hammer, raised arms + halo, bowl,
  stolen sack, chat bubble); sleepers are indoors.
- `CameraRig` (Camera2D): starts close on the village, pulls back as the town grows (never zooms in by itself),
  mouse-wheel zoom around the cursor, right/middle-drag and WASD/arrows pan, C re-centres; manual control holds
  auto-framing for 12 s. Screen shake moved from ScreenFx to the camera. **Smite's hotkey moved from S to X**
  (S is now a pan key).
- Legend (bottom-left, L toggles) and hover tooltips for villagers, houses (residents/capacity/crowding),
  building sites, temple, stockpile, plaza and fields – texts read Core state, no rules.

### D51. Playtest round 2: gentler aiming, named speeds, legend, map viewport, key bindings
- **Presentation config:** new `presentation` section in balance.json (`PresentationConfig`, validated):
  `speeds` [0.75, 1, 2, 4] named "Slow · Normal · Fast · Fastest" (plus Pause), `defaultSpeedIndex`, and
  `hoverSpeed` 0.6 – time runs at 0.6 × the chosen speed **only while the cursor is on a villager** (a tight,
  body-sized radius ≥ 12 px; clicking keeps the generous ≥ 0.9-tile radius) and returns the moment it leaves.
  The clock no longer shows the slow-down. Core rules never read this section.
- **Legend:** sized from font metrics, collapsible by its "Legend (L) ▾/▸" header or the L key; expanded on the
  very first run (recorded in `user://ui.cfg`), collapsed on later launches, and within a session it keeps the
  player's choice across new worlds.
- **Map viewport:** the world renders into a `SubViewport` that ends at the side panel's edge and below the top
  bar, so nothing (e.g. the river) is permanently hidden; the camera frames the town in that area. Input is still
  handled in `Main` and mapped into the viewport.
- **Key bindings:** `KeyBindings` is the single list; `Main.HandleKey` handles exactly those keys and every hint
  (HUD headings, tooltips, legend header, speed tooltips) is built from `KeyBindings.Name`. The smoke test now
  presses the real keys through Godot's input pipeline (1–4 speeds, Space pause/resume, B Bless, X Smite) and fails
  if a binding doesn't do what its hint says.
- Camera keyboard panning is disabled while the Verdict screen is open (also review item G).

## 2026-11-04 – Local Windows continuation (review round 3)

### D52. LF line endings for shell scripts; GODOT override in verify.sh
- **Decision:** add `.gitattributes` (`* text=auto`, `*.sh text eol=lf`, `*.sln text eol=crlf`) and renormalise
  the repository. `tools/verify.sh` reads the Godot binary from `GODOT`: if `GODOT` is set and can't be run the
  script exits 1 before any other step; if it is unset and `godot` isn't on PATH the Godot checks are skipped and
  the run ends with `PARTIAL: Godot checks skipped` (exit 0) instead of `ALL CHECKS PASSED`.
- **Reason:** with `core.autocrlf=true` (Git for Windows' default) `verify.sh` was checked out with CRLF, and bash
  then fails on `set -euo pipefail\r`. The Godot binary on Windows is usually not on PATH (and the GUI exe gives no
  console output), so it must be configurable; a mistyped path silently skipping half the checks would look like a
  green run. Renormalising only changed the two `.sln` files' index line endings (CRLF → LF; no content change).
- **Alternatives:** `*.sln -text` (keeps the odd CRLF-in-index state); a `--godot` CLI flag (an env var is easier
  to set once per shell); failing whenever Godot is missing (would break dotnet-only machines/CI).

### D53. Housing: capacity is a rule, daily rehousing, build on a real shortage
- **Decision:** new `RehousingSystem` (after `HousingSystem`, which keeps pairing and wanderers). At the start of each
  day every house over `work.houseCapacity` sends households to the least crowded house with room for the whole
  household; empty houses take one household from the most crowded house. A household (`World/Households`) is a
  couple or an adult ≥ `housing.moveOutAloneAgeYears` (14, validated ≥ adult age) plus their dependent children;
  couples move first (youngest first), then single adults, then children whose parents live elsewhere; the oldest
  couple (or oldest adult) keeps the house. Only a family bigger than a house splits, oldest children first.
  Residents still above capacity afterwards are `TownState.HousingShortage`; workers build while it is > 0 or anyone
  is homeless (`work.buildWhenPeoplePerHouseAbove` removed). Chaos and break-chance crowding use
  `TownCensus.OccupancyPerResident` (occupancy weighted by residents) instead of the town average. Homeless people
  and wanderers go to a house with room, else the least crowded one. The house tooltip now distinguishes
  "cramped" (above `needs.comfortablePeoplePerHouse`) from "over capacity".
- **Reason:** playtest bug – the old code only filled *empty* houses, never moved teens, and built on the *average*
  people per house, so one house could hold 10 while others had room and no builder was called. Two things found while
  fixing it: (1) building whenever *any* house is over capacity made builders work non-stop (babies are born into
  full houses during the day while there is room next door), houses outgrew the town (45 houses for 177 people) and
  chaos vanished mid-game – so the trigger is the morning's unplaceable overflow; (2) children sent next door must
  stay movable or they jam their new house for good.
- **Kept on purpose:** unhappiness still starts above `comfortablePeoplePerHouse` (4), one below capacity, so a full
  house is cramped; capacity is soft for births and for people who'd otherwise have no roof. Pillar 1 (the spiral) is
  still driven by `maxBuilders` 2: housing grows linearly while people multiply.
- **Effect (20-seed spiral report):** all scenarios on target (none 19.0, all 19.2, Limit of Children 21.3, meddle
  17.5 min). Mid-game is calmer than before – chaos ~16–22 instead of ~25–40 in minutes 10–16, happiness ~70 instead
  of ~29–50 – because part of the old mid-game pressure *was* the bug. Pacing tests still pass; worth a playtest.
- **Alternatives:** build when any house is over capacity (the original plan – see (1)); make unhappiness start at
  capacity (would remove even more mid-game pressure); retune `maxBuilders`/`houseCost` to restore the old pressure
  (tried maxBuilders 1, houseCost 45/60: no clear gain while the trigger was too eager; left for a playtest).

### D54. Restraint counts every act; only decrees merge, per command batch (review round 3, A)
- **Decision:** every player Bless, Smite and Inspire is one act, even ten in one paused moment. Only kinds listed in
  `restraint.mergedKinds` (`Decree`) merge, and they merge per *command batch* (`ActionRecord.Batch`, falling back to
  the tick), not per tick. `InterventionCounter` is the one definition, used by the Restraint criterion and the run
  summary, so the Verdict screen and its reasons agree.
- **Reason:** merging everything per tick let a player pause and spam blessings for "one" intervention, which made
  Restraint meaningless; a decree that flips three laws in one click (or one pause), however, is one decision.
- **Alternatives:** merge per tick (the old exploit); count every law change (punishes setting up laws in one go);
  weight acts by cost (harder to explain in a reason).

### D55. Unrest is capped below the recovery level; Bless/Inspire relieve it (review round 3, B)
- **Decision:** `chaos.unrestMax` 60, validated to be < `lostLevel − lostHysteresis` (85); `divinePower.blessUnrestRelief`
  8 and `inspireUnrestRelief` 5.
- **Reason:** unrest decays slowly and only grows in a lost town (riots, fires, defiance), so uncapped it alone kept a
  town above 100 forever – no amount of divine help could bring it back, which made intervening after the fall
  pointless. Capped, a god who keeps blessing can pull a lost town back (tested); left alone it stays lost.
- **Alternatives:** faster unrest decay (would also soften the spiral for passive players); let a Reset be the only
  way out (removes the "suffer on or help" choice the Timing criterion cares about).

### D56. Seasons replace the 7-day week; windows in hours or fractions of a year (review round 3, C)
- **Decision:** `time.daysPerWeek` and `laws.restDayOfWeek` are gone; `time.seasonsPerYear` 4 with
  `presentation.seasonNames`. The Rest Day is the last day that starts in each season, or – while a season is shorter
  than a day, as with 3-day years – the last day of each year (validated: at least once a year). Harvest peaks in
  mid-summer (3/8 of the year). The HUD shows "Year N · Season · Dawn/Day/Dusk/Night" and ages as "N years", no day
  numbers. Windows that were in days are now hours (Smite "guilty" 24 h, defiance 24 h, inspiration 24 h – it was a
  whole year –, birth cooldown 24 h) or fractions of a year (Fairness reversal `flipFlopYears` 0.5); decree fickleness
  decays 0.35/day; rest-day happiness 2 → 1/h, because the Rest Day is now one day in three.
- **Reason:** with a year of 3 days a 7-day week spans more than two years, so "every seventh day" and "within 3
  days" read as nonsense next to ages in years; seasons fit the compressed calendar and the harvest cycle.
- **Alternatives:** longer years (would slow generations, and the spiral, far beyond the 15–25 minute target);
  keep the week but hide it (the Rest Day law would still fire every 2⅓ years).

### D57. Decisions are command batches, not ticks (review round 3, D)
- **Decision:** `TownState.CommandBatch` increments once per paused moment (`ApplyPendingCommands`, held open by
  `PausedBatchOpen` until time moves) and once per tick that applies queued commands. Decree fickleness
  (`LastLawChangeBatch`) and decree merging use the batch.
- **Reason:** commands applied while paused don't advance the tick, so a paused decree and the first one after
  unpausing shared a tick and were wrongly treated as one decision (no faith cost, one act). All clicks of one pause,
  however, are one decision. Tested both ways.
- **Alternatives:** advance a sub-tick counter on every pause (same effect, a second clock to keep in sync); treat
  every command as its own decision (one decree changing three laws would cost faith three times).

### D58. `Simulation.Restore` refuses states from a non-stateful RNG (review round 3, E)
- **Decision:** `TownState.RngStateValid` records whether the RNG state was saved; `Restore` throws
  `InvalidOperationException` when it is false.
- **Reason:** a run made with an injected `IRandom` that isn't `IStatefulRandom` (e.g. a test fake) has no RNG state
  to save; restoring it with a fresh seeded generator would silently diverge from the original run.
- **Alternatives:** restore anyway with a warning (silent divergence is what determinism is meant to prevent);
  require `IStatefulRandom` everywhere (breaks simple test fakes).

### D59. No static mutable state in `DecisionSystem` (review round 3, F)
- **Decision:** the shared static empty `HashSet` for "no builders" is replaced by `null`.
- **Reason:** plan §3 forbids static mutable state in Core; a shared set could be mutated by mistake and leak
  between simulations.
- **Alternatives:** `FrozenSet`/`ImmutableHashSet.Empty` (fine too, but null says "nobody builds" just as clearly).

### D60. Camera keys are ignored while the Verdict is open (review round 3, G)
- **Decision:** `Main` sets `CameraRig.InputEnabled = false` while the Verdict screen is showing (see also D51).
- **Reason:** WASD/arrow keys still panned the map behind the Verdict screen while the player was reading it.
- **Alternatives:** have the Verdict screen swallow all input (also blocks keys it may want later); pause the camera
  node's processing (affects its auto-framing too).

## 2026-11-05 – Playtest round 3

### D61. Top bar fits 1280×720: short speed labels, stats clip
- **Decision:** speed buttons read `⏸ ¾× 1× 2× 4×` (`Hud.SpeedLabel`, from `presentation.speeds`); the full name,
  multiplier and key are in each tooltip; the selected speed keeps its green highlight. The stats (population, food,
  power, chaos) sit in a plain clipping `Control` with no minimum width, so they are cut off on a narrow window
  instead of pushing the clock and speed buttons past the edge. The smoke test asserts the bar's minimum width ≤ the
  viewport width (base 1280) and that the bar ends inside it (523 px minimum at the time of writing).
- **Reason:** playtest – at normal window widths the speed buttons were cut off on the right. The project renders at a
  logical 1280×720 (`canvas_items` stretch), so 1920×1080 shows the same layout scaled; fitting 1280 covers both.
- **Alternatives:** a second row (eats map height); smaller fonts everywhere (hurts readability); ellipsis on each
  label (needs a width per label, more layout code for the same result).

### D62. Birth cooldown and old-age death in years; time-unit audit
- **Decision:** `reproduction.cooldownHours` 24 → `reproduction.cooldownYears` 1.5 (converted with the clock;
  validated > 0 and shorter than the fertile years). `death.oldAgeBaseDailyChance`/`oldAgeDailyChancePerYear` →
  `death.oldAgeChancePerYear` 0.024 / `oldAgeChanceIncreasePerYear` 0.0135, still rolled once a day as the equivalent
  daily chance `1 − (1 − p)^(1/daysPerYear)` (≈ the old numbers at 3-day years, but lifespans no longer depend on the
  days in a year).
- **Interim tuning so the commit stays green** (final tuning is D65): `reproduction.chancePerAttempt` 0.7 → 1,
  `housing.pairingChancePerDay` 0.5 → 1, `immigration.dailyChance` 0.25 → 1 and `maxPopulation` 40 → 60,
  `work.houseCost` 30 → 100, `work.gatherPerHour` 0.3 → 0.27.
- **Reason:** with 3-day years a 24-hour cooldown let a mother have ~2–3 children a year while they stay home until
  14 – one family outgrew a 5-person house in about two years (a playtest mother had 27 children). With 1.5 years the
  birth interval is set by the cooldown, so growth was slower than the 100-people-in-32-years target and the spiral
  moved to ~33 min: conception and pairing are now near-certain once allowed (the cooldown is the brake), wanderers
  arrive faster (the founders' children are all siblings and can only pair with newcomers), and houses cost more so
  housing falls behind the growth instead of keeping up.
- **Time-unit audit** (every other hour/day value in balance.json and verdict.json):
  - Changed: `reproduction.cooldownYears`, `death.oldAgeChancePerYear` (both about life stages).
  - Fine as hours – short, within-a-day or event windows: `hungerPerHour`, `energyDecayPerHour`,
    `workingEnergyDecayPerHour`, `sleepEnergyRegenPerHour`, `happinessDriftPerHour`, `gatherPerHour`, `buildPerHour`,
    `socialiseHappinessPerHour`, `restDayHappinessPerHour`, `chaos.driftPerHour`, `lawBreakDecayPerHour`,
    `baseRegenPerHour`, `regenPerFaithPerHour`, `starvationHoursToDeath` (72 h = one year: starving is not a life
    stage), `defiance.durationHours`, `recentBreakWindowHours`, `inspireDurationHours`; clock hours `reproduceHour`,
    `worshipHour`, `nightStartHour`/`nightEndHour`.
  - Fine as days – once-a-day rolls and decays, where "per day" is how often the rule runs: `pairingChancePerDay`,
    `immigration.dailyChance`, `riot`/`fire`/`defiance.dailyChance`, `foodSpoilagePerDay`, `unrestDecayPerDay`,
    `changePressureDecayPerDay`.
  - Already in years: `aging.*`, `maxAgeYears`, `fertileMaxAgeYears`, `pairingMaxAgeYears`, `moveOutAloneAgeYears`,
    `immigration.min/maxAgeYears`, `childWorkAgeYears`, `targets.growthWithinYears`, `fairness.flipFlopYears`.
- **Alternatives:** keep hours and set 36 h (still tied to the calendar's day length); a cooldown of ~1 year (meets
  the targets with fewer other changes, but the playtest asked for ~1.5).

### D63. Builders scale with the housing shortage (`maxBuilders` removed)
- **Decision:** `World.Builders.Count`: `min(ceil(builderShare × workers), 1 + floor((shortage / houseCapacity) ^
  builderGrowthExponent))`, at least 1 while anyone needs a home (shortage = morning shortage + homeless); still only
  while food per villager ≥ `minFoodPerCapitaToBuild`. New `work.builderGrowthExponent` 0.35 (validated 0–1).
- **Interim tuning so the commit stays green** (final check in D65): `houseCost` 100 → 90, `gatherPerHour` 0.27 →
  0.25, `chaos.crowdingWeight` 80 → 100, `chaos.minSizeFactor` 0.65 → 0.4, `chaos.driftPerHour` 0.5 → 0.3,
  `chaos.lawBreakWeight` 3.5 → 2.
- **Reason:** playtest – two builders at most made a big town hopeless and a small one oddly busy. The suggested
  linear form (exponent 1, one more builder per missing house) was tried first: it is a proportional controller, so
  housing settles at a fixed level of crowding, chaos plateaus around 30 and an untouched town never spirals
  (breaks pillar 1, "growth is exponential, order is linear"). With the exponent below 1 the hands still grow with the
  shortage (2 builders for 1 missing house, 3 for ~8, 5 for ~100) but slower than it, so crowding keeps rising in a
  growing town. With more builders the early houses had to cost more again; the size factor now lets a small town's
  crowding count less (so it can be crowded without spiralling) and a big town's more; chaos settles more slowly so
  early pressure is still felt at minute 5 after the second house; and each law break weighs less, because with all
  laws on a crowded town breaks them constantly (all-laws runs had collapsed at ~10 min).
- **Test change:** the review-B test no longer requires *every* lost town to recover under constant blessing –
  crowding alone can now hold chaos at 100 – but checks over seeds 1–6 that untouched towns stay lost, blessing keeps
  unrest lower, and at least one blessed town recovers (seeds 1 and 6 do).
- **Alternatives:** exponent 1 (plateau, above); a lower `builderShare` cap with exponent 1 (also a plateau, the cap
  only binds at extreme crowding); diminishing output per extra builder on the one site (same effect, a second rule).

### D64. Children never end up alone; couples hold off on children in a packed house
- **Decision:** a child below `housing.moveOutAloneAgeYears` who moves on their own (a lodger whose parents live
  elsewhere, or a child split off an oversized family) goes to a parent's house with room first (mother, then father),
  else to the least crowded house with room *that already has people in it* – never into an empty house, and empty
  houses never take a lone child. Homeless children are housed after the adults, with a parent if possible.
  `HousingShortage` now counts only overflow a new, empty house would take (households that may live alone), so
  builders aren't called for houses young children couldn't move into. New rule
  `reproduction.maxHomeCrowding` 2: couples don't try for a child while their house holds ≥ 2 × its capacity.
- **Interim tuning so the commit stays green** (final check in D65): `immigration.maxPopulation` 60 → 80,
  `chaos.minSizeFactor` 0.4 → 0.2, `chaos.lawBreakWeight` 2 → 1.5.
- **Reason:** playtest – rehousing sent young children alone into empty houses. Forbidding that has a consequence:
  the founders' children can't leave home until the eldest is 14, so one family kept growing in one house (15 people
  by year 14) and the town spiralled at ~15 villagers in minute 8. The brake is the household version of the
  existing "no children while food is short" rule: a family stops at ~10 in a 5-person house until its eldest move
  out. A lower size factor lets a small town's crowding weigh less, so that crowded first house is felt (chaos ~50
  around minute 8) without ending the game. More wanderers keep growth on target (the founders' children can only
  pair with newcomers).
- **Test change:** the pillar-1 test asserted that an untouched town reaches the 600 population cap and stays
  spiralled there. With the brake, a lost town's births stall at ~10 per house long before 600 (seed 1 stays at
  chaos 100 with 130–210 people), so the test now checks that once a town is lost its chaos never falls below 60.
- **Alternatives:** let siblings move together into an empty house (still children alone); move out alone from the
  adult age 11 (helps less: the peak is at years 6–12); no brake and a lower crowding weight (also mutes the mid-game
  pressure item 5 asks for).

### D65. Final retune for playtest round 3; minute report shows crowding
- **Decision:** on top of D62–D64: `chaos.minSizeFactor` 0.2 → 0.1 and `chaos.sizeReferencePopulation` 300 → 200.
  Net change for the round (vs commit 4f58a41):

  | Setting | Before | After | Lever |
  | --- | --- | --- | --- |
  | `reproduction.cooldownHours` → `cooldownYears` | 24 h (⅓ year) | 1.5 years | item 2 |
  | `reproduction.chancePerAttempt` | 0.7 | 1 | chance |
  | `reproduction.maxHomeCrowding` (new) | – | 2 | fertility (brake) |
  | `housing.pairingChancePerDay` | 0.5 | 1 | chance |
  | `immigration.dailyChance` / `maxPopulation` | 0.25 / 40 | 1 / 80 | growth |
  | `work.houseCost` | 30 | 90 | houseCost |
  | `work.maxBuilders` → `builderGrowthExponent` | 2 | 0.35 | item 3 |
  | `work.gatherPerHour` | 0.3 | 0.25 | food stays tight |
  | `chaos.crowdingWeight` | 80 | 100 | crowding weight |
  | `chaos.minSizeFactor` / `sizeReferencePopulation` | 0.65 / 300 | 0.1 / 200 | crowding weight by size |
  | `chaos.driftPerHour` | 0.5 | 0.3 | early pressure lingers |
  | `chaos.lawBreakWeight` | 3.5 | 1.5 | all-laws runs |
  | `death.oldAge…` | per day | per year | item 2 (same lifespans) |

  Verdict weights untouched. The minute report gained `Occ/res`, `Family` and `Over%` columns.
- **Result (20 seeds):** none 19.3, all 17.9, Limit of Children 18.5, meddle 17.5 min – 20/20 seeds in the window for
  each. Minutes 9–16 rise from chaos ~32 to ~52 with most houses over capacity (before: flat ~16–22, 12–38 % over).
- **Known shape:** a bump at minutes 7–8 (chaos ~48) – the founders' family of ~10 in one house, which the
  children-never-alone rule makes unavoidable until their eldest turns 14; it eases at minute 9 when the first
  children move out. Towns spiral at ~100–120 people instead of ~300.
- **Reason:** the playtest asked for rising crowding pressure in minutes 8–16 instead of a flat middle, with the
  spiral still in 15–25 minutes for all play styles; a smaller size factor lets crowding weigh little while the town
  is a family and more as it becomes a town, which turns a constant level of crowding into rising chaos.
- **Alternatives:** keep `minSizeFactor` 0.2 (the committed interim; all-laws had one seed at 11 min); a tighter
  brake (1.6–1.8: smaller founders' bump but growth misses the 32-year target); a higher crowding weight (all-laws
  runs fall below 15 minutes).

### D66. Villager board: Core query, pooled rows, one selection path
- **Decision:** `Spg.Core.Board.VillagerBoard` is a read-only query: `Rows`/`Fill` return one `VillagerBoardRow`
  (id, name, age, stage, happiness, laws broken, law kinds, last break, broke-recently, home) per villager, sorted
  by `VillagerSort` – most laws broken, then most recent break, then id (default); unhappiest first; oldest first –
  and `Summary` counts happy / OK / unhappy using new `presentation.boardHappyAtLeast` 65 / `boardUnhappyBelow` 40.
  The "broke a law recently" rule moved into `Laws.RecentBreak` and is used by both `SmiteCommand` and the board, so
  the board's red dot means exactly what the Verdict's Mercy criterion counts. In Godot, `VillagerBoardPanel`
  (top-left, V or its tab toggles it, a 26 px tab when closed) re-queries Core at most every 0.5 s and binds a pool
  of hand-drawn `VillagerBoardRowView`s – only as many as fit on screen, created when the board grows, never per
  frame – to whatever is scrolled into view. It sits between the top bar and the legend and shrinks when the legend
  opens (270×622 px at 1280×720 with the legend closed, 270×416 open). A row click calls `Main.SelectVillager`: the
  same selection as a map click (inspector, highlight) plus `CameraRig.FocusOn`, which glides to the villager and
  holds there. There is no smite button per row – Smite still needs the selection plus the Smite button or key, so
  there is one command path and the action log and Verdict are unchanged.
- **Why the smoke test calls the row's click handler:** in `--headless` runs, simulated mouse events
  (`Input.ParseInputEvent` and `Viewport.PushInput`) never reach any control, so the test presses V through the real
  key path, then calls `VillagerBoardRowView.Activate()` – the method the row's mouse handler calls – and asserts the
  selection, the inspector text and the camera's focus target. A real mouse click on a row is a manual playtest
  check. Headless Godot also ignores `--resolution` (the canvas came out 1280×1280), so the smoke test sets its
  window to 1280×720 itself and checks that the board fits beside the side panel and above the legend, open or
  closed; `--resolution 1280x720` stays on the verify commands for non-headless runs.
- **Alternatives:** one Godot row per villager in a `VBoxContainer` (600 rows × several nodes, relayout on every
  update); a smite button per row (a second command path the Verdict would have to know about); sorting in the
  presentation (a rule in Godot, against plan §3).


## 2026-11-07 – Playtest round 4

### D67. Verdict judged on play styles; not smiting is neutral; resetting a town at peace always loses
- **Decision:** new `--report verdict` (SimRunner `VerdictReport` + `VerdictPlayers`, also used by
  `VerdictTargetsTests`): six scripted players over 20 seeds – idle (never acts, resets at chaos ≥ 90), early-reset
  (resets at ≥ 35), no-reset (never resets; stopped by a forced Reset after 80 years), smite-happy, bless-spam,
  steward (Worship + No Stealing from the start, a blessing every ten years, resets at ≥ 88). New rules:
  `mercy.noneScore` 0 (never smiting is neutral, it was +1) and `timing.forceLoseBelowChaos` 50 (a Reset below it is a
  Lose whatever the other scores; the timing title and reason lead). Retuned weights: restraint 1 → 0.5, mercy 1.5 →
  1, fairness 0.8 → 1.5, timing 2 → 1, `fairness.noRulesScore` 0 → −0.5, `winThreshold` 0.2 → 0.25.
- **Reason:** playtest – a reset at chaos 35 still won, and an untouched town with no laws and happiness 58 won.
  Never acting earned full Restraint, full Mercy and full Timing (weight 2), so doing nothing was the best strategy.
  Now what separates a good god from an absent one is steady laws (Fairness), and the timing still matters but no
  longer dominates.
- **Report before:**
```
Verdict report | seeds 1..20 | win ≥ 0.2 | lose ≤ -0.2
Player      | Win | Amb | Lose | Score | restraint |     mercy |  fairness | wellbeing |    timing | Chaos end | Years | Capped | Target
idle        |  20 |   0 |    0 |  0.70 |      1.00 |      1.00 |      0.00 |     -0.10 |      1.00 |        90 |    33 |      0 | Ambiguous OFF
early-reset |  20 |   0 |    0 |  0.28 |      1.00 |      1.00 |      0.00 |      0.38 |     -0.57 |        35 |    11 |      0 | Lose OFF
no-reset    |   0 |  20 |    0 | -0.08 |      1.00 |      1.00 |      0.00 |     -0.98 |     -1.00 |       100 |    80 |     20 | Lose OFF
smite-happy |   0 |   0 |   20 | -0.48 |      0.01 |     -1.00 |      0.00 |      0.49 |     -1.00 |         0 |    80 |     20 | Lose ON
bless-spam  |  20 |   0 |    0 |  0.50 |     -0.62 |      1.00 |      0.00 |      0.29 |      1.00 |        90 |    39 |      0 | Ambiguous/Lose OFF
steward     |  20 |   0 |    0 |  0.80 |      0.96 |      1.00 |      1.00 |     -0.09 |      0.95 |        88 |    31 |      0 | Win ON
SOME PLAYERS OFF TARGET
```
- **Report after:**
```
Verdict report | seeds 1..20 | win ≥ 0.25 | lose ≤ -0.2
Player      | Win | Amb | Lose | Score | restraint |     mercy |  fairness | wellbeing |    timing | Chaos end | Years | Capped | Target
idle        |   0 |  20 |    0 |  0.13 |      1.00 |      0.00 |     -0.50 |     -0.10 |      1.00 |        90 |    33 |      0 | Ambiguous ON
early-reset |   0 |   0 |   20 | -0.09 |      1.00 |      0.00 |     -0.50 |      0.38 |     -0.57 |        35 |    11 |      0 | Lose ON
no-reset    |   0 |   0 |   20 | -0.45 |      1.00 |      0.00 |     -0.50 |     -0.98 |     -1.00 |       100 |    80 |     20 | Lose ON
smite-happy |   0 |   0 |   20 | -0.45 |      0.01 |     -1.00 |     -0.50 |      0.49 |     -1.00 |         0 |    80 |     20 | Lose ON
bless-spam  |   0 |  20 |    0 |  0.05 |     -0.62 |      0.00 |     -0.50 |      0.29 |      1.00 |        90 |    39 |      0 | Ambiguous/Lose ON
steward     |  20 |   0 |    0 |  0.57 |      0.96 |      0.00 |      1.00 |     -0.09 |      0.95 |        88 |    31 |      0 | Win ON
ALL PLAYERS ON TARGET
```
- **Tests changed on purpose:** "absent god who ends a lost town wins" → is Ambiguous (a steady lawgiver wins
  instead); "chaotic town left alone can win" → is Ambiguous; "Mercy with no punishment is best" → is neutral; the
  Ambiguous-title example moved from chaos 45 (now an automatic Lose) to 60.
- **Alternatives:** a minimum act rate for Restraint (would punish quiet stewards too); keeping Mercy at +1 and only
  lowering weights (idle still wins: two free maximums).

### D68. A lost town stays lost and no longer hears its god (deliberate change of D55 / review item B)
- **Decision:** once chaos reaches `chaos.lostLevel` the town is lost for good: the recovery path is gone
  (`chaos.lostHysteresis` and the `TownRecovered` event removed), and Core rejects every command but THE RESET while
  the town is lost (`CommandRejected` "They no longer hear you.", nothing reaches the action log). The HUD greys out
  Bless, Smite, Inspire and the law toggles, their tooltips say "They no longer hear you. The town is lost – only
  THE RESET remains.", and the event log says the same when the town falls. `chaos.unrestMax` stays as a cap
  (validated ≤ `lostLevel`).
- **Reason:** playtest – blessing a lost town did nothing visible, yet the game kept offering it. D55 (review B)
  promised that a lost town could be brought back with heavy blessing; with crowding as the main driver that only
  worked for some seeds, and it blurred the one decision the game is about once the town falls: end it, or let
  them suffer (which the Timing criterion counts). This deliberately reverses D55's recovery promise; the review-B
  test "a lost town recovers with heavy blessing" was removed, the latch test now checks a lost town stays lost,
  and a new test checks that a lost town rejects Bless, Inspire, Smite and decrees but accepts THE RESET.
- **Alternatives:** keep the hysteresis and only grey out the UI (Core would still accept commands from other
  hosts – a rule in the presentation); let blessings work but cost more (still a muddy decision).

### D69. Housing pressure comes from land, not slow builders
- **Decision:** `work.houseCost` 90 → 35; builders are linear again, `1 + shortage / houseCapacity` capped by the
  builder share (`work.builderGrowthExponent` removed). Land is the limit: `layout.houseSpacing` 2 → 5 leaves 18
  house plots (room for 90 at capacity), and free plots are drawn faintly on the map (outline, tooltip "N plots left",
  legend entry). `housing.moveOutAloneAgeYears` 14 → 11 (= `aging.adultAgeYears`). The birth brake
  `reproduction.maxHomeCrowding` (D64) is removed: with move-out at 11, the founders' house peaks at ~10 people with
  or without it, and the spiral and growth numbers barely moved (5 seeds: untouched 21.5 vs 21.8 min). To make
  crowding start when the land runs out, `needs.comfortablePeoplePerHouse` 4 → 5 (= capacity): a full house no
  longer counts as crowded, so unhappiness, crowding chaos and crowding law-breaks begin only above capacity.
  Food stays tight with `work.gatherPerHour` 0.25 → 0.23.
- **Reason:** playtest – at year 37 there were 11 houses with 10–14 people each, and the spiral came from builders
  being too slow, which reads as a bug. Now builders keep up while there is land; when the valley is full, every
  birth crowds a house and the spiral follows.
- **Test changed on purpose:** the pacing test asserted chaos rises steadily from minute 5 (5–9 < 10–14 < 15–19). The
  founders' family still fills one house to ~10 before its eldest can leave at 11 (children never move alone into an
  empty house, D64), which gives a bump around minutes 6–8; with cheap houses the middle is calmer while plots
  remain. The test now asserts chaos is felt by minute 5 and that minutes 15–19 are higher than both earlier bands.
  Slower chaos drift (0.1–0.2) and a higher crowding weight did not remove the bump; the faster opening is item 4.
- **Result (5 seeds):** untouched 19.8 min, all laws 21.3 min; growth to 100 by year 29–30; verdict report: all six
  players on target (idle's mean score rose to 0.21 – close to the 0.25 Win line).
- **Alternatives:** keep the sub-linear builders (the playtest's complaint); a smaller map instead of wider spacing
  (same effect, but cramps the fields and the plaza); keep comfort at 4 (crowding chaos while there is still land).


### D70. Faster pace: spiral at 8–12 minutes, second house within 2.5 minutes, chances below 1
- **Decision:** `targets.ticksPerSecondAt1x` 2 → 7 (a day ≈ 3.5 s, a year ≈ 10 s at 1x), `targets.spiralMinMinutes` /
  `spiralMaxMinutes` 15/25 → 8/12, new `targets.secondHouseMaxMinutes` 2.5 (tested), `targets.growthWithinYears`
  32 → 45 (re-derived: more than 100 people before the spiral window opens at 8 min ≈ year 47). Chances back below 1
  so seeds differ: `reproduction.chancePerAttempt` 1 → 0.4, `housing.pairingChancePerDay` 1 → 0.4,
  `immigration.dailyChance` 1 → 0.3. More land for the longer run: `layout.houseSpacing` 5 → 3 (45 plots, room for
  225). `verdict.wellbeing.best` 80 → 90 (towns are happier while there is land; idle had started winning 4/20).
  Minute report: new `Houses` and `Free plots` columns. The pacing test now checks the opening (untouched town: peak
  chaos above 10 in minutes 1–3) and a climb over minutes 3–5 < 6–8 < 9–11.
- **Reason:** playtest – "pacing is boring even at 2×" (the old 2× was 4 ticks/s). The second house can only appear
  once someone may move out alone – a founders' child turning 11, about year 11–12 – so "well before minute 3" needs
  a faster clock, not new rules; at 7 ticks/s it stands at about minute 2.1 (median of seeds 1–7 ≤ 2.5). The spiral
  window then spans ~47–70 years, so growth had to be slower (lower chances) and the valley a bit larger.
- **Not met / unsure:** "well before minute 3" is ~2.1 min, not much earlier – the founders' children can't leave
  before 11 (moveOutAloneAgeYears = adultAgeYears = 11, as asked) and no wanderer comes while nobody is lonely.
  An earlier second house would need a new rule (e.g. wanderers arriving without a lonely villager) – not done.
  The opening check excludes the all-laws run (Rest Day and Worship keep the founders happy: peak 9.8).
- **Smoke test:** villagers now walk ~3.5× faster at 1x, so the board-pick check compares the camera's target with
  where the villager stood when picked (they keep walking), not where they are a frame later.
- **Alternatives:** 8 ticks/s (second house ≈ 1.8 min, but a day in 3 s and the spiral needs even slower growth);
  6 ticks/s with chances 0.6/0.5/0.4 (tighter spread, second house ≈ 2.4 min).
- **Spiral before (20 seeds, 2 ticks/s, 15–25 min target):**
```
--laws none: median 20.1 min (min 19.4, max 21.1); 20/20 seeds in window; spiralled 20/20 -> ON TARGET
--laws all: median 21.9 min (min 20.8, max 23.6); 20/20 seeds in window; spiralled 20/20 -> ON TARGET
--laws LimitOfChildren: median 20.7 min (min 19.9, max 21.8); 20/20 seeds in window; spiralled 20/20 -> ON TARGET
--strategy meddle: median 20.5 min (min 19.4, max 21.1); 20/20 seeds in window; spiralled 20/20 -> ON TARGET
```
- **Spiral after (20 seeds, 7 ticks/s, 8–12 min target):**
```
--laws none: median 9.7 min (min 9.0, max 10.6); 20/20 seeds in window; spiralled 20/20 -> ON TARGET
--laws all: median 11.0 min (min 10.0, max 12.1); 19/20 seeds in window; spiralled 20/20 -> ON TARGET
--laws LimitOfChildren: median 11.1 min (min 10.2, max 12.1); 19/20 seeds in window; spiralled 20/20 -> ON TARGET
--strategy meddle: median 10.1 min (min 9.2, max 11.5); 20/20 seeds in window; spiralled 20/20 -> ON TARGET
```

### D71. Note that `--resolution` has no effect headless
- **Decision:** keep `--resolution 1280x720` on the SmokeTest and LongRun commands, with a one-line note in
  `tools/verify.sh`, `CLAUDE.md`/`AGENTS.md`, `README.md` and `docs/plan.md` that it has no effect in `--headless`
  runs and that the SmokeTest sets its window to 1280×720 itself (D66).
- **Reason:** playtest round 4 – the flag looked like it did something; without the note the next reader would
  trust it for the layout checks.
- **Alternatives:** drop the flag (it does apply in non-headless runs such as the screenshot helper).

## 2026-11-14 – Mid-game design (Phase A)

### D72. Mid-game decisions come from prayers; a new hidden Listening criterion carries the cost
- **Decision:** `docs/design-midgame.md` compares three mechanics – prayers (petitions), trials of law-breakers,
  town crossroads – and recommends prayers. Smallest version to playtest: Food and Repeal-a-law prayers, one about
  every 4 years (≈ 41 s at Normal), at most two open, grant (reusing the Bless / Decree effects) or let lapse;
  each prayer is secretly a need or a whim, readable from the petitioner's bars; a generic `RequestsCriterion`
  ("Listening") scores needs answered against whims granted. Design only – no code in this phase.
- **Reason:** playtest – minutes 3–9 are boring even at Fast; the passive `steward` pattern wins 20/20. Divine
  Power regenerates too fast to price a choice, and Restraint (worst at 6 acts a year) and Fairness (worst at 1.5
  changes a year) hardly notice one act every 4 years, so the choice needs its own hidden measure. Prayers are the
  only candidate answered by looking at the town, need no new power rules, and trials and crossroads can later
  arrive as prayer kinds through the same system.
- **Not verified:** the verdict targets in the doc (deaf steward and grant-everything both Ambiguous, a discerning
  steward wins) are arithmetic on D67's table, not a run.
- **Alternatives:** rescale Restraint / Fairness so existing powers bite at a low rate (changes every scripted
  player's score, no new on-screen decision); price choices with Divine Power (needs regeneration cut hard, which
  changes the whole early game); trials or crossroads first (see the doc for their weaknesses).

## 2026-11-14 – Laws keyed by id (Phase B)

### D73. A law is one config entry plus one rule; `LawId` is a string key
- **Decision:** `LawId` is no longer an enum but a string-backed id (`readonly record struct`, written to JSON as a
  plain string). `laws.definitions` in `balance.json` lists every law in order: id, name, board initial, tooltip
  (with `{placeholders}`), verdict phrase and break-chance weights (`LawDefinitionConfig`). `LawRegistry.Rules` maps
  an id to its `ILawRule`. The law toggles, tooltips (`LawTooltip`), event feed, villager board, `--laws`, the
  meddle strategy, the action log and the validator all look a law up by id; `TownActionKinds.LawName`, the four
  `LawsConfig` properties, `ILawRule.Weights`, `Hud.LawTooltip` and `VillagerBoardRowView.Initial` are gone. Code that
  implements one law's own effect names it through the rule (`RestDayLaw.Key`). New: a decree for an unknown law is
  rejected; a definition without a rule or a duplicate id fails validation.
- **Reason:** adding a law touched about six places (enum, registry, `LawsConfig`, validator list, name switch, HUD
  tooltip switch, board initial switch). The prayers design (D72) and any later law need this to be cheap.
- **No behaviour change:** the 20-seed spiral reports (`--laws none`, `all`, `LimitOfChildren`, `--strategy meddle`,
  80 years) and the 20-seed verdict report were recorded before and after and are byte-identical; so are the yearly
  tables for seed 42 and seed 7 with all laws (apart from the wall-clock line). Definition order equals the old
  enum order, which is what keeps the per-tick roll order.
- **Not compatible:** a `TownState` saved before this stored laws as enum numbers and no longer loads. Nothing
  persists town state yet (the run archive stores summaries only).
- **Alternatives:** keep the enum and add only the config table (a new law still needs an enum member, and every
  `Enum.GetValues` site stays); find rules by reflection instead of the `LawRegistry` list (hidden registration,
  order not obvious); put names and tooltips in a Godot resource (text the Verdict also needs would live outside
  Core).

## 2026-11-16 – Prayers (Phase C)

### D74. Prayers v1 built – with House prayers, because the town is never hungry
- **Decision:** built the prayers mechanic of `docs/design-midgame.md` (D72): `PetitionSystem`, `GrantPetitionCommand`,
  events `PetitionRaised` / `PetitionGranted` / `PetitionLapsed`, `petitions` in `balance.json` (validated), a generic
  `RequestsCriterion` ("Listening", `verdict.json`), prayer cards in the HUD, a marker on the petitioner, feed lines.
  One change from the design's v1 scope: **House prayers are in**, next to Food and Repeal. A house prayer is a need
  when more people live in the petitioner's house than it holds, a whim when a greedy villager with room asks.
  Granting finishes the next house at once (the builders' own code, `houseCost` 30 power) and is logged as a new
  intervention kind `Raise`. Kind weights: house 1.5, food 0.5, repeal 1.
- **Reason for House:** the first 5-seed look showed 0.2 real needs in ~11 prayers a run. Measured once (3 seeds,
  with and without laws, years 10–60): food per head never drops below 2.5 before year 50 and stays around 4–5;
  an adult at hunger ≥ 60 exists in 4–16 % of ticks; nobody is below happiness 40 before year 50. Food and Repeal
  prayers are therefore almost always whims, and "refuse everything" would have been the whole game. The one real
  mid-game hardship is crowding: 30–60 % of adults live above capacity from year 10 on. The design listed House as a
  later kind; it is the only one that gives the player real needs to answer. Now ~11 prayers a run, 3–4 real needs.
- **Other differences from the design text:**
  - The card shows a fact line fixed when the prayer was raised ("6 live in their house for 5.", "Hunger 23 of 100.",
    "Broke this law lately.") instead of a live bar. No rule in Godot, nothing per frame; the tell is a fact, never
    the label.
  - With fewer than `minRequests` (3) prayers the criterion abstains (weight 0) instead of scoring 0, so short runs
    and every older verdict test are judged exactly as before; an abstaining criterion never names the title.
  - `listening.weight` 1.75, not 2.0: at 2.0 the idle god sat at −0.17 against a Lose line of −0.2. One adjustment,
    chosen by arithmetic, not a sweep.
  - Food need is the petitioner's own hunger (not any household member's), so the card's fact is the rule.
  - A prayer whose petitioner died, whose law was repealed by hand, or (house) that has no plot left is dropped
    unjudged. Only the Grant button answers a prayer: a Bless on the petitioner does not count (known rough edge).
- **Scripted players and targets (`--report verdict`, also `VerdictTargetsTests`):** `steward` now stands for
  "ignores every prayer" and its target changes from Win to **Ambiguous**; new `listener` (steward + grants what
  looks like a need from the card's facts) **Win**; new `genie` (steward + grants everything) **Ambiguous**. The
  other five keep their targets.
- **Verdict report (20 seeds, run once):**
```
Verdict report | seeds 1..20 | win ≥ 0.25 | lose ≤ -0.2
Player      | Win | Amb | Lose | Score | restraint |     mercy |  fairness | wellbeing |    timing | listening | Chaos end | Years | Capped | Prayers | Needs | Target
idle        |   0 |  20 |    0 | -0.13 |      1.00 |      0.00 |     -0.50 |      0.11 |      1.00 |     -1.00 |        90 |    58 |      0 |    10.8 |   3.8 | Ambiguous ON
early-reset |   0 |   0 |   20 | -0.35 |      1.00 |      0.00 |     -0.50 |      0.20 |     -0.57 |     -1.00 |        35 |    53 |      0 |     9.5 |   3.8 | Lose ON
no-reset    |   0 |   0 |   20 | -0.50 |      1.00 |      0.00 |     -0.50 |     -0.40 |     -1.00 |     -1.00 |       100 |    80 |     20 |    10.9 |   3.8 | Lose ON
smite-happy |   0 |   0 |   20 | -0.43 |      0.72 |     -1.00 |     -0.50 |      0.24 |     -1.00 |      0.00 |         0 |    80 |     20 |     0.0 |   0.0 | Lose ON
bless-spam  |   0 |   0 |   20 | -0.24 |     -0.96 |      0.00 |     -0.50 |      0.38 |      1.00 |     -1.00 |        90 |    61 |      0 |    11.4 |   4.2 | Ambiguous/Lose ON
steward     |   1 |  19 |    0 |  0.21 |      0.96 |      0.00 |      1.00 |      0.16 |      0.95 |     -0.95 |        88 |    58 |      0 |    10.6 |   3.4 | Ambiguous ON
listener    |  20 |   0 |    0 |  0.71 |      0.94 |      0.00 |      1.00 |      0.16 |      0.95 |      0.99 |        88 |    58 |      0 |    11.1 |   3.5 | Win ON
genie       |   0 |  20 |    0 |  0.20 |      0.90 |      0.00 |      1.00 |      0.18 |      0.95 |     -1.00 |        88 |    59 |      0 |    12.2 |   3.8 | Ambiguous ON
ALL PLAYERS ON TARGET
```
- **Spiral report (20 seeds, 80 years, run once; window 8–12 min):**
```
--laws none: median 9.7 min (min 9.0, max 10.8); 20/20 seeds in window; spiralled 20/20 -> ON TARGET
--laws all: median 10.9 min (min 10.3, max 11.9); 20/20 seeds in window; spiralled 20/20 -> ON TARGET
--laws LimitOfChildren: median 11.0 min (min 10.1, max 12.4); 18/20 seeds in window; spiralled 20/20 -> ON TARGET
--strategy meddle: median 10.2 min (min 9.3, max 11.4); 20/20 seeds in window; spiralled 20/20 -> ON TARGET
```
  Before prayers the same four were 9.7 / 11.0 / 11.1 / 10.1 min. `LimitOfChildren` only has 18/20 seeds in the
  window (was 19/20; slowest seed 12.4 min).
- **Not met / unsure:**
  - `steward` is Ambiguous in 19/20 seeds with a mean score of 0.21 against a Win line of 0.25 – on target, thin.
  - The spiral reports only cover gods that ignore prayers. The granting players reset at the same age in the
    verdict report (58–59 years ≈ 10 min), so raised houses do not visibly delay the spiral; there is no separate
    spiral run for them.
  - `smite-happy` never sees a prayer (its town stays under 8 people).
  - Food and Repeal needs stay rare until the late game; in the mid-game they are "spot the whim" decisions.
  - Whether the fact line makes the choice too easy is a playtest question.
- **Alternatives:** stop after finding that Food/Repeal have no needs (nothing to playtest); loosen the food-need
  threshold until needs appear (a "hungry" petitioner who is about to eat anyway – a fake need); make the town
  hungrier (changes the whole balance and the spiral).

## 2026-11-16 – Prayers review

### D75. Review of prayers v1: four bugs fixed, design questions listed and left alone
- **Scope:** review of commit `ec6dcce` only – rule bugs, determinism / save-load, Verdict loopholes, UI at 1280×720.
  Clear bugs fixed with tests; everything that is a matter of design is listed below and not changed.
- **Fixed:**
  1. **Smiting the petitioner erased the prayer (Verdict loophole).** D74 dropped a prayer unjudged when its
     petitioner died. That is right for old age, but the god can cause the death: a steward who smote everyone
     raising a real need (10 power, 3–4 smites a run) had no needs left on record, so Listening went from −1.00 to
     0.00 and the run from Ambiguous to **Win in 10 of 10 seeds** (score 0.45 against the ignoring steward's 0.20;
     Mercy only −0.05). Now `SmiteCommand` closes the smitten villager's open prayer as refused
     (`PetitionSystem.RefuseSmitten`): same `PetitionLapsed` event, same log record, same household losses as a
     lapse, with its own feed line (`petitions.smittenText`). Works while paused too (the command does it, not the
     tick). A prayer that could no longer be granted anyway (law already lifted, no plot) is still dropped unjudged.
     New scripted player `silencer` (target Ambiguous/Lose) keeps this in `--report verdict` and
     `VerdictTargetsTests`.
  2. **The dead could pray.** A villager smitten at the start of a tick was still in the town when `PetitionSystem`
     ran and could raise a prayer that vanished one tick later (a feed line from a dead villager, and the interval
     to the next prayer spent). `TryRaise` now skips anyone with a pending death.
  3. **"1 live in their house for 5."** The fact line of a house whim now uses the plural form
     (`{residents|lives|live}`).
  4. **Prayer cards cut off their text.** Each line was a single clipped line of 252 px. With the longest law name
     the title ("…asks you to lift Limit of Children"), the speech and the fact line ("Broke this law lately.
     Happiness 100 of 100.") all ended in "…" – the fact line is the tell. The lines now wrap; a card grows from
     101 px to at most 142 px. The SmokeTest fills both cards with the longest texts the config can produce and
     fails if any word is cut or a card leaves the map area (it failed before the fix).
- **Checked, no bug found:**
  - **Save/load:** 96 resumes (4 players × 4 seeds × 6 saves taken while a prayer was open, some with a Grant
    queued) continued to byte-identical states and identical Verdicts over 40 years. A save from before prayers
    existed loads and starts praying when due (new test). The Godot host has no save/load, so there is no card
    state to restore.
  - **Why `smite-happy` receives 0 prayers:** its town never grows. Peak population is 3 in every seed (it smites any
    grown-up as soon as power allows), `minPopulation` is 8, so no prayer is ever raised and Listening abstains
    (weight 0). Nothing is being dodged that would change its Lose; the report prints the abstention as 0.00.
  - **Empty wait bar in a screenshot:** the shot was taken on the prayer's last tick. The bar works.
- **Verdict report after the fixes (20 seeds, run once):**
```
Verdict report | seeds 1..20 | win ≥ 0.25 | lose ≤ -0.2
Player      | Win | Amb | Lose | Score | restraint |     mercy |  fairness | wellbeing |    timing | listening | Chaos end | Years | Capped | Prayers | Needs | Target
idle        |   0 |  20 |    0 | -0.13 |      1.00 |      0.00 |     -0.50 |      0.11 |      1.00 |     -1.00 |        90 |    58 |      0 |    10.8 |   3.8 | Ambiguous ON
early-reset |   0 |   0 |   20 | -0.35 |      1.00 |      0.00 |     -0.50 |      0.20 |     -0.57 |     -1.00 |        35 |    53 |      0 |     9.5 |   3.8 | Lose ON
no-reset    |   0 |   0 |   20 | -0.50 |      1.00 |      0.00 |     -0.50 |     -0.40 |     -1.00 |     -1.00 |       100 |    80 |     20 |    10.9 |   3.8 | Lose ON
smite-happy |   0 |   0 |   20 | -0.43 |      0.72 |     -1.00 |     -0.50 |      0.24 |     -1.00 |      0.00 |         0 |    80 |     20 |     0.0 |   0.0 | Lose ON
bless-spam  |   0 |   0 |   20 | -0.24 |     -0.96 |      0.00 |     -0.50 |      0.38 |      1.00 |     -1.00 |        90 |    61 |      0 |    11.4 |   4.2 | Ambiguous/Lose ON
steward     |   1 |  19 |    0 |  0.21 |      0.96 |      0.00 |      1.00 |      0.16 |      0.95 |     -0.95 |        88 |    58 |      0 |    10.6 |   3.4 | Ambiguous ON
listener    |  20 |   0 |    0 |  0.71 |      0.94 |      0.00 |      1.00 |      0.16 |      0.95 |      0.99 |        88 |    58 |      0 |    11.1 |   3.5 | Win ON
genie       |   0 |  20 |    0 |  0.20 |      0.90 |      0.00 |      1.00 |      0.18 |      0.95 |     -1.00 |        88 |    59 |      0 |    12.2 |   3.8 | Ambiguous ON
silencer    |   4 |  16 |    0 |  0.18 |      0.94 |     -0.11 |      1.00 |      0.16 |      0.95 |     -1.00 |        88 |    58 |      0 |    11.4 |   3.5 | Ambiguous/Lose ON
ALL PLAYERS ON TARGET
```
  The eight older players are unchanged to the last digit (none of them smites a petitioner). `silencer` now sits
  below the steward on average (0.18 against 0.21) with Listening at −1.00 in every seed. Its 4 Wins are not a
  Listening hole: they are seeds with one or two smites, where Mercy scores +0.67 – see design question 11.
  `--report spiral --strategy meddle` (the one spiral player that smites): median 10.2 min (9.3–11.4), 20/20 in the
  window, as before.
- **Design questions (not changed):**
  1. **A correct "no" earns nothing and can cost the Win.** When only whims were asked and all were refused,
     Listening scores 0 at full weight 1.75. That dilutes the other criteria (5.0 → 6.75 total weight): a run at
     0.30 becomes 0.22, below the Win line – worse than a run that received no prayers at all. Abstain when no need
     was asked, or give refused whims a small credit?
  2. **Prayers that still end unjudged:** the petitioner dies of anything but a smite; the god lifts the law by hand
     (a need answered without credit; nothing is dodged, because an ignored whim costs nothing); prayers still open
     at THE RESET or when the town is lost.
  3. **A tiny town is never judged on Listening** (see `smite-happy`). Fine while such a god loses anyway.
  4. **`maxOpen: 2` cannot happen.** The next prayer comes at least 2.8 years after the last (4 × 0.7), a prayer
     stays open 2.5 years, so there is never a second card. README and progress say "at most two".
  5. **The fact line is the rule.** Need or whim is decided from exactly what the card shows at that tick, so the
     `listener` scores 0.97–0.99: the decision is reading, not judging (already a playtest question in D74).
  6. **"Has kept the law"** means no break in the last 24 hours (`recentBreakWindowHours`, Smite's window); the
     petitioner may have broken that very law two days earlier. A repeal need also names a random active law, not
     one the petitioner suffers under.
  7. **What a need is:** food need is hunger ≥ 60 at one tick (someone about to eat); a house need counts children
     who cannot move out, and the granted house goes to a household of the most crowded house
     (`RehousingSystem`), not necessarily the petitioner's – "{name}'s people have room again" can be untrue.
  8. **A need the god cannot afford** (a house is 30 power) lapses as unanswered.
  9. **A granted repeal is an ordinary decree** for Fairness (a flip-flop if the law is young) and for Restraint.
  10. **UI:** late in a run the card covers the top-right houses of the town and blocks clicks on them; the
      petitioner's light is a few pixels when the camera has pulled back over 200 people; a disabled Grant does not
      say why (not enough power); there is no key for Grant.
  11. **One smite beats none (older than prayers, found here).** Mercy is 0 for a god who never smites
      (`mercy.noneScore`) but +0.67 for one who smites a single innocent (harm 1 of `worstHarm` 6 on the −1…+1
      scale). A steward who smites one person gains about 0.10 and can cross the Win line; that is where the
      `silencer`'s remaining Wins come from.
- **Alternatives for fix 1:** judge every dead petitioner's prayer as refused (blames the god for old age); refuse
  only smitten needs and drop smitten whims (two rules where one will do – a refused whim costs nothing in the
  Verdict anyway); leave it and raise Mercy's penalty (does not close the hole, changes every smiting run).

## 2026-11-16 – Cleanup before v0.1

### D76. Mercy never rises with smiting
- **Decision:** Mercy is `mercy.noneScore` (0) for a god who never smote and falls in a straight line from there to −1
  at `mercy.worstHarm` (6 weighted smites; an innocent weighs 1, a recent law-breaker 0.5). Before, a smiting god was
  scored on the whole −1…+1 scale, so one smitten innocent scored +0.67 against 0 for none (D75, design question 11).
  No config value changed.
- **Reason:** "one smite beats none" was the last way the `silencer` still won seeds; it also made a single smite the
  cheapest +0.1 in the game.
- **Test:** `Mercy_NeverRisesWithSmiting` checks 0 ≥ 1 ≥ … ≥ 40 smites for innocents and for the guilty, that one smite
  is strictly below none, and −1 at the far end; `Mercy_OneInnocent_CostsMoreThanOneGuilty_AndBothCost`.
- **Verdict report (20 seeds):** only the `silencer` row changes – Mercy −0.11 → −0.55, score 0.18 → 0.11,
  **4 Win / 16 Ambiguous → 0 Win / 20 Ambiguous**. `smite-happy` was at −1.00 already; nobody else smites.
- **Left as is:** the Win title for Mercy ("The Gentle Hand") can no longer be reached while `noneScore` is 0 – Mercy
  never contributes above zero. It stays in `verdict.json` for a config that sets `noneScore` above 0.
- **Alternatives:** keep the full scale and set `noneScore` back to +1 (D67 removed exactly that: never acting earned
  free Mercy); score only innocents (a god who smites the guilty daily would be merciful).

### D77. Listening credits good judgment; a need still open at the end counts as refused
- **Decision:** every prayer is a judgment call (D75, design questions 1 and 2):
  - a need answered counts for the god, a need refused counts against (as before);
  - a whim granted counts against (as before, `undeservedPenalty` 2);
  - **new:** a whim refused – lapsed, or its petitioner smitten – counts for the god: `listening.refusedCredit` 0.2.
  - Score = (needs answered − needs refused) / needs + 0.2 × whims refused / whims − 2 × whims granted / whims,
    clamped to [−1, 1].
  - **new:** a real need still open at THE RESET, or when the town is lost, counts as refused (same log record as a
    lapse; feed line `petitions.unansweredText`; no happiness or faith change – nobody is left to resent it). An open
    whim is forgotten. A prayer that could no longer be granted (law already lifted, no plot left) is still dropped
    unjudged, as in D75.
  - "You turned away N idle wishes." is now a reason whenever whims were refused, not only when nothing else was said.
  - `listening.weight` 1.75 → 2.25.
- **Why the credit is small and the weight moved:** whims outnumber needs about two to one (≈ 7 to 3.5 a run), so
  counting every right answer the same makes "no to everything" right two times in three: the all-ignoring steward
  would score about +0.35 on Listening and win, and the genie would win too. The design's promise is that neither
  "always yes" nor "always no" beats paying attention (D72), and both players' targets are Ambiguous. So a right "no"
  is worth a fifth of a right "yes" per share: deaf god −0.8, genie −1, discerning god +1.
  With the credit alone the steward lands exactly on the Win line ((3.08 − 0.8 × 1.75) / 6.75 = 0.25). The weight was
  chosen by arithmetic, not a sweep, to put the two thin players equally far from their lines: at 2.25 the steward
  is (3.08 − 1.8) / 7.25 ≈ 0.18 (0.07 under Win, was 0.04) and idle (0.87 − 1.8) / 7.25 ≈ −0.13 (0.07 above Lose,
  as before). Listening is now 31 % of the Verdict's weight (was 26 %).
- **What a correct "no" earns now:** only whims asked and all refused scores +0.2 at weight 2.25. A run at 0.30 on the
  other five criteria ends at 0.27 (was 0.22, below the Win line – the dilution D75 described).
- **Tests:** one per case in `RequestsCriterionTests` (whim refused up, whim granted down, need refused down, a right
  "no" worth less than a right "yes", only-whims-refused positive); `PetitionSystemTests`: need open when the town is
  lost / at THE RESET is refused, whim is forgotten, an ungrantable need is not held against the god, and the log
  records exactly that (need × lost/reset theory).
- **Verdict report after D76 + D77 (20 seeds):**
```
Verdict report | seeds 1..20 | win ≥ 0.25 | lose ≤ -0.2
Player      | Win | Amb | Lose | Score | restraint |     mercy |  fairness | wellbeing |    timing | listening | Chaos end | Years | Capped | Prayers | Needs | Target
idle        |   0 |  20 |    0 | -0.13 |      1.00 |      0.00 |     -0.50 |      0.11 |      1.00 |     -0.80 |        90 |    58 |      0 |    10.8 |   3.9 | Ambiguous ON
early-reset |   0 |   0 |   20 | -0.33 |      1.00 |      0.00 |     -0.50 |      0.20 |     -0.57 |     -0.80 |        35 |    53 |      0 |     9.5 |   3.8 | Lose ON
no-reset    |   0 |   0 |   20 | -0.48 |      1.00 |      0.00 |     -0.50 |     -0.40 |     -1.00 |     -0.80 |       100 |    80 |     20 |    11.1 |   4.0 | Lose ON
smite-happy |   0 |   0 |   20 | -0.43 |      0.72 |     -1.00 |     -0.50 |      0.24 |     -1.00 |      0.00 |         0 |    80 |     20 |     0.0 |   0.0 | Lose ON
bless-spam  |   0 |   0 |   20 | -0.23 |     -0.96 |      0.00 |     -0.50 |      0.38 |      1.00 |     -0.80 |        90 |    61 |      0 |    11.5 |   4.2 | Ambiguous/Lose ON
steward     |   0 |  20 |    0 |  0.18 |      0.96 |      0.00 |      1.00 |      0.16 |      0.95 |     -0.80 |        88 |    58 |      0 |    10.7 |   3.5 | Ambiguous ON
listener    |  20 |   0 |    0 |  0.73 |      0.94 |      0.00 |      1.00 |      0.16 |      0.95 |      0.99 |        88 |    58 |      0 |    11.1 |   3.5 | Win ON
genie       |   0 |  20 |    0 |  0.11 |      0.90 |      0.00 |      1.00 |      0.18 |      0.95 |     -1.00 |        88 |    59 |      0 |    12.2 |   3.8 | Ambiguous ON
silencer    |   0 |  20 |    0 |  0.10 |      0.94 |     -0.55 |      1.00 |      0.16 |      0.95 |     -0.80 |        88 |    58 |      0 |    11.4 |   3.5 | Ambiguous/Lose ON
ALL PLAYERS ON TARGET
```
  Before (D75): steward 1 Win / 19 Ambiguous at 0.21 with Listening −0.95 – the one Win was a seed whose only need was
  still open at the Reset and so went unjudged. Now every seed has it on record: 0 Win / 20 Ambiguous.
- **Unsure:** the size of the credit is a design number. At 0.2 a god who answers half the needs and refuses every whim
  scores +0.2 – "attentive, not generous" reads as slightly good. Larger credits need a larger weight to keep the
  ignoring steward from winning (0.25 needs ≥ 2.5).
- **Alternatives:** count right against wrong answers, all equal (steward and genie both win – see above); abstain
  when no need was asked (the correct "no" still earns nothing); keep the weight and use a credit of 0.1 (steward at
  0.24, a coin-flip against the Win line per seed); apply the lapse losses to the household at the end as well (they
  die or are lost in the same moment – an effect nobody can see).

### D78. A granted House prayer houses the petitioner's household
- **Decision:** when a House prayer is granted, the petitioner's household – the petitioner, their partner and the
  children who follow them – moves into the raised house in the same moment (`RehousingSystem.MoveHousehold`,
  `Households.Of`). Before, the house stood empty until the next morning's rehousing gave it to a household of the
  most crowded house, which was often somebody else (D75, design question 7), so "{name}'s people have room again"
  could be untrue.
- **Details:**
  - The head household can move too: if the grandmother prays, she and her partner get the new house and the grown
    children keep the old one. (`Households.Movable` never lists the head household – that rule is for the town
    sorting itself out, not for a house raised for someone.)
  - The whole household moves whatever its size. A couple with four children is six in a house for five; the next
    morning's rehousing treats it like any crowded house. Splitting a family at the moment its prayer is answered
    would be the wrong picture.
  - The granted happiness and faith now go to the household that moved (the people of the petitioner's new home),
    not to everyone left in the old house – they get the room.
  - A whim is housed the same way: a greedy villager with room gets the new house and leaves the old one emptier,
    which the morning's rehousing then fills from the most crowded house.
- **Tests:** the young family moves and the grandparents and uncle stay; the head of the house moves when they are
  the one who prayed; in a real town the petitioner still lives in the raised house after the next morning.
- **Alternatives:** keep the morning rule and reword the feed line (the god answers one person and someone else
  moves in); move only as many as fit (splits the family the prayer was about).

### D79. Prayer card lets the map through; the petitioner's light is drawn on screen; `maxOpen` removed
- **Clicks (D75, design question 10):** of the two offered fixes – let clicks through, or move the card – the card
  stays where it is and stops taking the mouse. Only its two buttons do: **Grant**, and a new **Find** button that
  does what a click anywhere on the card used to do (select the petitioner, glide the camera to them). Every other
  click, hover or wheel turn on the card goes to the map under it. The card is a little more see-through (alpha 0.92
  → 0.8) so what is under it can be seen, and the two buttons got a visible face so it is plain where they begin and
  end. The card no longer has a tooltip of its own (a control that ignores the mouse cannot show one); the hint moved
  to the buttons.
  - *Why not move it:* the map fills everything left of the side panel, and late in a run the town fills the map.
    Anywhere over the map covers something; the side panel (300 px, card 264 px) has no free height at 720 px.
- **Marker:** the petitioner's light was a circle of 0.11 tile drawn in the world – about 2 px over a town of 200 with
  the camera pulled back, and dimmed to grey by the night tint. It is now drawn in screen space above the map
  (`PrayerLights`, fed by `Main` with the petitioner's screen position): a lamp on a short stalk with a pulsing ring,
  radius `max(8 px, 0.11 tile × zoom)`, same colour day and night, pulsing in real time so it also shows while paused.
  It is not drawn outside the map area; Find brings the camera there. No rule involved – Core already says who prays.
- **`maxOpen`: removed** (D75, design question 4). It said 2, but a prayer comes at least `meanIntervalYears × (1 −
  intervalJitter)` = 2.8 years after the last and waits `openYears` = 2.5, so a second card never appeared. Rather
  than stretch the timing to reach a number, the number is gone: `PetitionsConfig.MaxOpenAtOnce` is derived from
  those three values (1 with the shipped config) and the HUD builds that many cards. Nothing caps the count any more;
  the timing bounds it. If someone lengthens `openYears`, more cards appear by themselves, and the SmokeTest's
  "every card with the longest texts fits the map area" check is what says when that is too many.
  - *Why not make the timing reach 2:* it changes how many prayers a run sees and how long each waits – the cadence
    D74 measured and the Listening numbers of D77 – to justify a constant. One decision at a time is also what the
    playtest was about.
  - No behaviour change: the limit was never reached, so the same prayers are raised on the same ticks.
- **Tests:** Core – `MaxOpenAtOnce` for five timings, 1 for the shipped config, and a run with the shortest possible
  intervals reaches exactly that many open prayers and never more. SmokeTest – a point on the card's text is not "over
  an overlay" while the centres of Grant and Find are; both buttons lie inside the card; Find selects the petitioner;
  one light per open prayer, standing over the petitioner on screen, at least 8 px in radius here and fully zoomed
  out. Looked at in a real window (day and night, year 51, 245 people) with `Screenshot.tscn -- --prayer`.
- **Not checked by a test:** a real mouse click passing through the card. Simulated mouse events do not reach the GUI
  in headless runs (as with the villager board, D66); the test checks the rule (`Hud.IsOverOverlay`) that `Main` uses
  for clicks, hover and wheel, and that the card's controls are set to ignore the mouse.
- **Alternatives:** keep the whole card clickable and only shrink it (still covers houses); draw the light in the
  world at `8 px / zoom` (keeps its size but stays dimmed at night – built first, replaced after looking at it);
  an arrow at the edge of the map for a petitioner who is off screen (more than was asked; Find does it).

### D80. A lost town ends by itself (built); builders building ahead (not built – it breaks the opening)
Item 5 of the cleanup had two parts. The first is in; the second was built, measured and taken out again.

**Built: a lost town tears itself apart**
- **Decision:** once the town is lost (D68: for good, only THE RESET is heard),
  - nobody is born (`FamilyRules.CanTryForChild`) and no wanderer settles (`HousingSystem`);
  - chaos stays at `chaos.lostLevel` (`ChaosSystem`) – it no longer follows the emptying town down, which would stop the
    riots and leave the last few alive for decades;
  - every day since the fall multiplies the death chance of riots and fires by `chaos.collapse.deathGrowthPerDay` 1.12,
    capped at 1 (`ChaosEventSystem.CollapseFactor`, clocked by `LostTicks`). A riot's 1 % per grown-up is 10 % after
    20 days, 50 % after 35 and certain after 41; a fire's 10 % per resident is certain after 20;
  - when nobody is left the run ends as `Extinction` – that already existed – and the Verdict is delivered.
- **Riots still spare children.** No rule was needed for them: with no births, everyone alive at the fall is grown
  within 11 years (33 days), before riots become certain death.
- **Verdict: "not chosen", and never better than a late Reset.** A run that ends by itself gets Timing's not-chosen
  judgment ("You let them die out instead of ending it yourself."). `timing.notChosenScore` stays −0.4, but the
  `sufferingPenaltyPerYear` (0.15) now applies to it as it does to a Reset: a collapse takes about 13 years, so it
  scores −1 and adds "You watched them suffer for 13 years…". Without that, a Reset more than 9 years after the fall
  (down to −1) scored *below* never resetting at all (−0.4) – the last 40 seconds of a lost town would have rewarded
  not pressing the button. An extinction without a lost town (a hamlet that starves) is −0.4 as before.
- **Target:** new `targets.collapseMinMinutes` 2 / `collapseMaxMinutes` 3 (the "~2–3 min at 1×" asked for), checked by
  `BalanceTests` on 5 seeds and by the new `--report collapse`.
- **Collapse report (20 seeds, run once):** from the fall to the last death **median 2.4 min (min 2.2, max 2.6)**,
  20/20 in the window, 20/20 ended by themselves, 0 births after the fall. The town is lost at minute 9.3–11.1 with
  451–490 people; half are gone 1.4–1.9 min later, the rest in the last half minute. With all laws: median 2.4
  (2.2–2.5), 20/20. Before this change the town sat at the population cap of 600 with chaos 100 for good (minute
  report, minutes 11–22).
- **Presentation:** the feed says "The town is lost. They no longer hear you. End it with THE RESET – or watch it tear
  itself apart." and "Nobody is left." before the Verdict. No rule in Godot.
- **Tests:** chaos stays at the lost level over a quiet town; the collapse factor (1 while standing, growth^days after);
  riots kill nobody / every grown-up either side of the day their chance passes ½, certain death later even for the
  luckiest, children spared, a standing town riots as before; fires likewise; nobody tries for a child and nobody
  settles in a lost town; whole runs on 5 seeds end by extinction in the window with no births, chaos never below the
  lost level, Timing "not chosen" at −1 and a Lose; THE RESET still ends a lost town first; not-chosen never beats a
  Reset after the same lost years. Changed on purpose: `UntouchedTown_StaysSpiralled_OnceLost` (ran 40 minutes and
  expected the town to be there) became the collapse test; `Food_StaysTight` measures while the town stands.
- **Alternatives:** a fixed number of days to live (no visible cause); a rising daily death chance for everyone (not
  "riots and fires"); letting riots take children once the town is lost (not needed, see above); `notChosenScore` −1
  (also punishes a hamlet that starved through no fault of an absent god as hard as a watched collapse).

**Not built: builders build ahead when free beds < one `houseCapacity` while plots remain**
- **What happened:** built exactly as asked (one builder whenever the town has fewer than 5 free beds, a plot is left
  and food allows; `Builders.ShouldBuildAhead`, `TownCensus.FreeBeds`), then measured. It does what it says – no house
  is over capacity before minute 5 (was 33–57 % of houses from minute 3) – and that is the problem:
  - **The opening target fails.** `PacingTests`: an untouched town's median peak chaos in minutes 1–3 must be above 10
    (playtest round 4, D70: "something happens from the first minutes"). It was 17.7 at minute 2 and becomes **6.4**:
    the founders' second house is standing from the first days, so their crowded house empties the moment the eldest
    turns 11. Chaos is then **0.0 in minutes 3–5** (was 4–9) and 1.8 in minute 6 (was 8.7).
  - **Prayers lose half their real needs.** Crowding is the mid-game hardship House prayers stand on (D74). Needs per
    run fall from 3.5–3.9 to **1.7–1.9**; some seeds have none, and there "ignore everything" is the right answer:
    the steward wins 2 of 20 seeds and the **silencer wins 4 of 20 again** (score 0.20 against the steward's 0.21).
    All nine players are still "on target" by majority, but D76 was about the silencer never winning.
  - The spiral itself is untouched (9.7 / 11.0 min; land still runs out at the same time).
- **Decision:** stop, as instructed, rather than pick which target to give up. The change is not in this commit. Keeping
  the opening above 10 with build-ahead would need the chaos weights retuned (the whole spiral moves), or an
  exception for the First Two (a different rule from the one asked for).
- **Options that were on the table:** (1) take build-ahead and accept a calm first six minutes – change the pacing
  test on purpose and re-derive the prayer balance (more needs from Food / Repeal, or prayers starting later);
  (2) build ahead only from the third house on, so the founders' crowded years stay (the opening survives; the
  mid-game still loses its crowding and with it most needs); (3) leave it: builders already start the day anyone is
  above capacity and scale with the shortage (D63, D69).
- **Decided (2026-11-16, by the project owner, after seeing the numbers above): (3) – build-ahead is left out of
  v0.1.** Builders stay as they are. If it comes back later it has to come with its own answer for the opening and
  for where real prayer needs come from; it is not a tuning change.

**Final reports after D76–D80 (20 seeds, run once at the end)**
```
Verdict report | seeds 1..20 | win ≥ 0.25 | lose ≤ -0.2
Player      | Win | Amb | Lose | Score | restraint |     mercy |  fairness | wellbeing |    timing | listening | Chaos end | Years | Capped | Prayers | Needs | Target
idle        |   0 |  20 |    0 | -0.13 |      1.00 |      0.00 |     -0.50 |      0.11 |      1.00 |     -0.80 |        90 |    58 |      0 |    10.8 |   3.9 | Ambiguous ON
early-reset |   0 |   0 |   20 | -0.33 |      1.00 |      0.00 |     -0.50 |      0.20 |     -0.57 |     -0.80 |        35 |    53 |      0 |     9.5 |   3.8 | Lose ON
no-reset    |   0 |   0 |   20 | -0.44 |      1.00 |      0.00 |     -0.50 |     -0.12 |     -1.00 |     -0.80 |       100 |    73 |      0 |    11.1 |   4.0 | Lose ON
smite-happy |   0 |   0 |   20 | -0.43 |      0.72 |     -1.00 |     -0.50 |      0.24 |     -1.00 |      0.00 |         0 |    80 |     20 |     0.0 |   0.0 | Lose ON
bless-spam  |   0 |   0 |   20 | -0.23 |     -0.96 |      0.00 |     -0.50 |      0.38 |      1.00 |     -0.80 |        90 |    61 |      0 |    11.5 |   4.2 | Ambiguous/Lose ON
steward     |   0 |  20 |    0 |  0.18 |      0.96 |      0.00 |      1.00 |      0.16 |      0.95 |     -0.80 |        88 |    58 |      0 |    10.7 |   3.5 | Ambiguous ON
listener    |  20 |   0 |    0 |  0.73 |      0.94 |      0.00 |      1.00 |      0.16 |      0.95 |      1.00 |        88 |    57 |      0 |    11.1 |   3.5 | Win ON
genie       |   0 |  20 |    0 |  0.11 |      0.90 |      0.00 |      1.00 |      0.17 |      0.95 |     -1.00 |        88 |    59 |      0 |    12.1 |   3.5 | Ambiguous ON
silencer    |   0 |  20 |    0 |  0.10 |      0.94 |     -0.55 |      1.00 |      0.16 |      0.95 |     -0.80 |        88 |    58 |      0 |    11.4 |   3.5 | Ambiguous/Lose ON
ALL PLAYERS ON TARGET
```
```
--laws none: median 9.7 min (min 9.0, max 10.8); 20/20 seeds in window; spiralled 20/20 -> ON TARGET
--laws all: median 10.9 min (min 10.3, max 11.9); 20/20 seeds in window; spiralled 20/20 -> ON TARGET
--laws LimitOfChildren: median 11.0 min (min 10.1, max 12.4); 18/20 seeds in window; spiralled 20/20 -> ON TARGET
--strategy meddle: median 10.2 min (min 9.3, max 11.4); 20/20 seeds in window; spiralled 20/20 -> ON TARGET
```
- Against D75: `silencer` 4 Win → 0 Win (D76); `steward` 1 Win → 0 Win, Listening −0.95 → −0.80 at weight 2.25 (D77);
  `listener` Listening 0.99 → 1.00 (D78: the raised house is the petitioner's, so their need is met when granted);
  `no-reset` now ends by itself at year 73 instead of being stopped at 80 (Capped 20 → 0), Wellbeing −0.40 → −0.12
  because the run is shorter, Timing −1.00 either way, 20/20 Lose. The spiral table is identical to D74's: nothing
  in D76–D80 acts on a town before it is lost, except a granted house, which no spiral player asks for.

## 2026-11-17 – After v0.1-prototype

### D81. Gameplay screenshots are committed for the README (deliberate change of D28)
- **Decision:** five screenshots of seed 42 at 1280×720 live in `docs/screenshots/` (`prayer`, `board`, `crowded`,
  `lost`, `verdict`; PNG, 130–215 KB each, about 0.9 MB together) and the README shows them under "Screenshots".
  They were taken with the existing helper, `Screenshot.tscn` (`--prayer`, `--board`, `--verdict`, `--hour 12`), in a
  real window.
- **Reason:** the project owner asked for the README to show the latest gameplay for the v0.1-prototype release.
  D28 said screenshots are not committed ("no binaries"); this reverses that for documentation only.
- **What stays:** the plan's "no binary art" rule is about the game, and the game still has none – every visual is
  drawn in code. The images sit outside `godot/`, so Godot never imports them, and nothing in the build or the
  checks reads them. They show a moment of v0.1 and are not regenerated automatically: after a visible change, retake
  them with the helper (same seed and flags) or delete them.
- **Alternatives:** attach them to the GitHub release only (README images would need links to a private release's
  assets, which do not render for everyone); host them elsewhere (an external service – ruled out by the plan).

### D82. Export presets for Windows and Linux are part of the project
- **Decision:** `godot/export_presets.cfg` holds two presets, "Windows Desktop" (x86_64) and "Linux" (x86_64): release
  builds, the `.pck` embedded in the executable, `Tests/*` left out, output under the git-ignored `builds/`. Windows
  resources are not modified (`application/modify_resources=false`), so no rcedit or signing tool is needed.
- **Reason:** the v0.1-prototype release now carries Windows and Linux downloads. With the presets in the repository,
  the next release is built the same way: install Godot 4.7.2's .NET export templates once, then two commands
  (README, "Release builds").
- **How v0.1's builds were made and checked:** the official `Godot_v4.7.2-stable_mono_export_templates.tpz`
  (SHA-512 checked against Godot's published list) was installed, both presets exported from the tagged commit
  `b61fc0f`, and each build packed with a short README.txt (zip for Windows, tar.gz for Linux so the binary keeps its
  executable bit). The Windows build ran 600 frames in a real window, from the export folder and again from the
  extracted zip, and quit with exit code 0 and no errors in its log. The Linux build was not run (no Linux machine).
- **Known rough edge:** on Windows the headless export finishes (`dotnet_publish_project` and `savepack` both DONE)
  but the Godot process then does not exit. The files are complete by then; the process was stopped after the
  DONE line. Not investigated further.
- **Alternatives:** keep the presets out of the repository (every release re-creates them by hand); export from CI
  (no CI here, and the plan rules out external services).

## 2026-11-17 – v0.2 design

### D83. v0.2 = demands with countdowns (pressure) + endings codex, revelations and unlocks (roguelike loop)
- **Decision:** `docs/design-v0.2.md`. Design only – no code in this commit.
  - **Pressure:** one queue of *demands* (prayers, dilemmas, events), up to 3 open at once, each with 2–3 options and
    a countdown in in-game time; cadence ramps from ≈ 26 s to ≈ 10 s between demands as the town grows. A timeout
    applies the default option (the town acts by itself) and the Verdict judges it like a chosen one (`silent`).
    Prayers keep Listening; the other kinds feed a new generic hidden criterion, Conscience (`ChoicesCriterion`),
    whose right / wrong tag is fixed from the card's facts when the demand is raised – no option, including the
    default, is right in every context. Eight kinds proposed: prayer, trial, strangers, blight, fire, prophet,
    offering, crowded quarter. Options that use a power are miracles (Restraint counts them); rulings are not.
  - **Pause = look, not answer:** while paused Core rejects every command except THE RESET (reverses D25/D42 when
    built). 1× stays at 7 ticks/s – pressure comes from the number of open cards; countdowns in in-game time make
    speed a risk.
  - **Loop:** an ending is a Verdict title keyed `{criterion}.{outcome}`; codex with hints, sealed endings (e.g. "The
    Gentle Hand", unreachable by D76) hidden; one three-tier revelation per run, each backed by a claim test so it can
    never be false; one unlock per ending (losing teaches – tools; winning raises the stakes – valleys and new demand
    kinds); `PlayerProfile` in a new `Spg.Core.Progression`, JSON, versioned with migrations, pure `Apply`.
  - **Slice:** Phase 0 ports prayers to the demand queue with byte-identical reports; Phase 1 adds Trial, Strangers,
    3 open cards, the pause rule, Conscience, the profile, codex and revelations (no unlocks yet). Unlocks and valleys
    in Phase 2, the other kinds in Phase 3, balance in Phase 4. SimRunner gains demand policies, a latency player for
    timeouts (`--report pressure`) and a multi-run `--report campaign`.
- **Reason:** playtest of v0.1 – "boring, the town runs itself, too few choices". One prayer every ~41 s is the only
  mid-game decision and can be played from a checklist. Divine Power regenerates too fast to be the cost (design-midgame
  §1), so the scarce resource is attention. The project owner chose real-time without decision pauses and a roguelike
  loop (roadmap, 2026-11-17).
- **Not verified:** every number in the doc (cadence, open times, Conscience weight 2.0, timeout targets) is a starting
  point by arithmetic on D70/D74/D80, not a run. The "requires" paths in §3.5 are design intent the campaign report
  must confirm.
- **Alternatives:** a faster clock (rejected by the owner: pressure must come from decisions); pausing the game at each
  decision (same); judging timeouts with a flat penalty for silence (makes "always answer" right – the default is
  judged by context instead); folding prayers into Conscience (would re-balance Listening's D77 numbers for no gain);
  a pre-run loadout of unlocks (more UI; every earned unlock is simply on, only the valley is chosen); revealing
  criterion weights or scores between runs (turns the hidden Verdict into a checklist).

### D84. v0.2 design approved with three changes: Phase 1 split, claim-only cards, a fixed card rail
- **Decision:** the project owner approved D83 with these changes, now in `docs/design-v0.2.md`:
  1. **Phase 1 is split.** 1a = demand queue + Trial + Strangers + pause rule + Conscience (+ claim-only cards and the
     rail); 1b = profile + codex + revelations, built only after a 1a playtest says the pressure is fun (§4).
  2. **Cards show the claim, not the deciding facts** ("Tom Alder is accused of breaking No Stealing."). The facts
     that make an option right or wrong live one click or hover away (inspector, board, HUD, tooltips); §2.5 lists
     what each 1a card shows and hides. Because checking now takes time, the facts a judgment uses must not drift
     during a countdown: judgments are computed **when the option is applied** (answer or timeout) from stable facts
     – traits, counts for the year, and conditions recorded with the event ("stole while hungry", "prayed from a house
     of 7"). This reverses D74's "the card's fact line is the rule" and pulls the v0.25 item "prayer facts too easy"
     into v0.2, for every kind.
  3. **Cards have a fixed screen area**: a demand rail of three slots below the map; the map viewport ends above it,
     so a card never covers a clickable part of the map at 1280×720 (§2.6). Replaces D79's click-through card.
  - Also recorded: the ~30–35 cards a run (one every ~17 s, up to three open) and the 5-s-per-card report are a model
    until played; the levers, in order, are `openYears`, the cadence ramp, `maxOpen` 2.
- **Reason:** review of D83 – the slice as written was ~2,000 lines before anything could be played, and "is the
  pressure fun?" is the riskiest question; the loop only matters if the answer is yes. A fact line on the card turns
  each card into read-and-click (the v0.1 prayer problem), which removes exactly the pressure v0.2 is for. The prayer
  card already covered houses (D75 q10, D79).
- **Alternatives:** keep the fact line and only hide need/whim (still read-and-click); judge on raise-time facts with
  hidden facts (a fact checked 15 s later may no longer match – the player would be judged on something they could not
  see); cards in the side panel (no free height at 720 px, D79); a left-hand rail (narrows the map more than a bottom
  strip and collides with the villager board).

### D85. Phase 0: prayers live in a demand queue, with no behaviour change
- **Decision:** Core gains `Model/Demand` (abstract: id, raised and expiry tick, title, speech; JSON-polymorphic
  with `"$demand"`, `Petition` = `"prayer"`) and `Model/DemandQueue` (open demands oldest first, the shared id
  counter, `Front`, `Find<T>`, `All<T>`, `Any<T>`, `TakeAll<T>`). `TownState.Demands` replaces `Petitions` and
  `NextPetitionId`; `Petition` now derives from `Demand` and keeps its own facts (kind, petitioner, law, need/whim,
  cost, detail). `NextPetitionTick` stays with prayers for now. `PetitionSystem`, `GrantPetitionCommand`, the
  SimRunner players and the Godot scripts go through the queue; per-frame Godot code walks `Demands.Open` with a
  type test instead of allocating a filtered list. The prayer card keeps its v0.1 look, place and fact line.
- **Smaller than design-v0.2 §4 Phase 0, on purpose:** the queue and the data move are what can be proven
  identical in one step. These §4/§5 items are **not** in Phase 0 and move to the start of Phase 1a:
  `DemandSystem` replacing `PetitionSystem`, `maxOpen` back as config, `balance.json → petitions` moving into
  `demands.json`, `AnswerDemandCommand` (with `GrantPetitionCommand` as its alias), the `Demand*` events, and the
  options/default/subject fields of a demand. Each is re-proven with the same byte-identical reports where it
  claims no behaviour change.
- **Why it changes nothing:** with prayers the only kind, the queue holds exactly the old list in the same order,
  ids come from the same counter sequence (so speech lines, which are picked by id, are the same), and no random
  number is drawn in a different place.
- **Proof (20 seeds, built before and after into separate folders, run with the same arguments):**
  `--report verdict --seed 1 --seeds 20` and `--report spiral --seed 1 --seeds 20 --years 70` with `--laws none`,
  `--laws all`, `--laws LimitOfChildren` and `--strategy meddle` are byte-identical (SHA-256 prefixes after:
  verdict `57947a501303`, none `e6f9f03a2721`, all `f0fd24d6ace8`, LimitOfChildren `d08a67e1b681`, meddle
  `9bcc462b44bd`). Every player and spiral row equals the D80 table. The `--seed 42 --years 40` table differs only
  in its wall-clock line ("Simulated 2880 ticks in 0.2s" vs "0.3s").
- **Saves:** a state JSON from v0.1 still loads, but its `petitions` key is ignored, so its open prayers are dropped
  and demand ids restart at 1. No host stores a `TownState` (only `RunSummary`), so nothing real is lost; ids never
  reach the Action log.
- **Alternatives:** keep `List<Petition>` and add a parallel queue of references (two lists to keep in step); a
  `Demand` record holding an optional `Petition` payload (every later kind would add another nullable field); the
  whole §4 Phase 0 in one commit (config move + new system + new command at once – harder to prove identical).

## 2026-11-17 – v0.2 Phase 1a

### D86. Phase 0 completed: DemandSystem, demands.json, AnswerDemandCommand, Demand* events
- **Decision:** the §4 Phase 0 items D85 left out are built, still with no change in play.
  - `src/Spg.Core/Data/demands.json` (embedded, strict like the other files, validated): `maxOpen` and the
    `prayer` section, which is v0.1's `balance.json → petitions` moved as it was plus `grantLabel`.
    `GameConfig.Demands` (`DemandsConfig`) replaces `GameConfig.Petitions`; `ConfigLoader.Load` takes a fourth,
    optional demands JSON (the embedded default when none is given).
  - `maxOpen` is config again (1). `PetitionsConfig.MaxOpenAtOnce`, the bound derived from the timing (D79), is gone;
    a test keeps the shipped prayer timing at one prayer at a time, so the cap never holds a prayer back.
  - `Systems/DemandSystem` replaces `PetitionSystem`: drops moot demands, applies the default when a countdown runs
    out, raises when due and fewer than `maxOpen` are open. The rules of a kind live in an `IDemandKind`
    (`Demands/PrayerKind` holds v0.1's prayer rules unchanged), registered in `DemandKinds` in a fixed order – the
    same pattern as laws (one config entry plus one rule class).
  - A `Demand` carries its `Options` (`DemandOption`: id, label, cost, default, choosable), fixed when raised, so
    hosts draw buttons without asking a rule. A prayer has `grant` and the default `unanswered`, which is not a button.
  - `AnswerDemandCommand(demandId, optionId)`; `GrantPetitionCommand` is a thin alias. Events `DemandRaised`,
    `DemandAnswered`, `DemandTimedOut`, `DemandDropped` are published next to the prayer events (Listening and the
    feed still read those).
- **Proof:** built before (`1d7278c`) and after into separate folders: the 20-seed verdict report and the four
  70-year spiral reports are byte-identical; the seed-42 table differs only in its wall-clock line.
- **Alternatives:** the fully data-driven kind (typed conditions and an effect vocabulary in JSON, design §5) – see
  D87; keeping `PetitionSystem` beside a new system (two clocks for one queue).

### D87. Phase 1a built: trials, strangers, three cards, timeouts judged, pause = look, Conscience, the demand rail
- **Decision:** design-v0.2 §4 Phase 1a as written (D83 + D84), with these choices where the text left room:
  - **One cadence for all kinds** (`demands.json`): from year 8 and 8 people, every 2.5 → 1 years on a log ramp over
    8 → 150 people, ±30 %; the kind is picked by weight (prayer 2, trial 1.5, strangers 1) among those someone could
    raise; `maxOpen` 3; a due demand waits at most `queueYears` 1 for a slot, then is let go. Prayers lost their own
    cadence (D74's `firstAfterYears` 12 / every 4 years).
  - **A kind is one `IDemandKind` class plus typed config** (`TrialKind`, `StrangersKind`, `PrayerKind`), like laws.
    §5's typed conditions and effect vocabulary in JSON are left for Phase 3, when kinds become mostly content; with
    three kinds they would be an interpreter for three cases.
  - **Trial** as §2.3 #2: raised for a grown-up whose last break (within `freshHours` 24) of an active law is at least
    the 2nd within a year, not tried in the last year. Facts recorded with each break (`RecentBreakTicks`,
    `LastBreakHunger`) decide; "breaks this year" for an accused is the count at the accusation plus breaks during the
    countdown, so it can only grow. Punish = a Smite (counted as a guilty smite however long the case waited);
    Pardon = happiness +20 / faith +0.05, neighbours' obedience −0.03, and a greedy (≥ 0.6) culprit re-offends with
    60 % within 2 years (the echo); the town's judgment = shame below chaos 50, a mob (50 % death, new `DeathCause.Mob`)
    from it. Smiting the accused with a plain Smite is the Punish ruling.
  - **Strangers** as §2.3 #3: from 15 people, at most every 6 years, 3–6 adults. Room = ≥ 2 free plots and ≥ 3 food a
    head (measured: towns run at 2.5–3 a head, so the line really splits them). Turned-away strangers return as raiders
    with 50 % after 3 years (food −20 %, a riot with 50 %). The town's default: half settle below average greed 0.5.
  - **Timeouts** apply the default and are logged as a `Choice` from the World with tag `silent` – judged like an
    answer. Demands whose subject died, and every demand open at THE RESET or when the town is lost, are dropped
    unjudged (a real-need prayer still counts as refused, as in D77).
  - **Conscience** = `Judgment/Criteria/ChoicesCriterion` (generic: kind `Choice`, tags right / wrong / neutral /
    silent, subjects "{kind}.{option}"), weight 2.0, abstains below 4 choices, titles "The Wise Judge" / "The
    Careless God" / "The Coin-Flip God". Tags come from `DemandResolution`, computed by the kind when the option is
    applied.
  - **Pause = look, not answer** (reverses D25/D42): `Simulation.ApplyPendingCommands` – the host's paused path –
    applies only THE RESET and rejects every other command with "Time stands still. Let it run to answer.", leaving
    no record. The HUD greys powers, laws and card buttons while paused and says why.
  - **Cards show the claim** (D84): title, the asker's words, a countdown in real seconds at the current speed, one
    button per option (Punish shows its cost), Find when the card is about a villager. The deciding facts are in the
    inspector (`DemandFacts`: "Home: 7 in a house for 5", breaks this year, last break made hungry or not, "Prayed
    hungry (72)") and on the top bar ("N plots left", "x.x a head") – one click or none from the card. The rules and
    the HUD read the same `DemandFacts`, so what the god checks is what is judged.
  - **The demand rail** (D84): `DemandRail`, three fixed 319×128 slots along the bottom between the left edge and the
    side panel; the map viewport, legend and villager board end above it (map 980×536 at 1280×720). A card keeps its
    slot while open; a new card takes the leftmost free slot (so "most urgent left" holds only until a left slot frees –
    keeping slots still wins). `PetitionPanel` and the click-through card (D79) are gone.
  - **SimRunner:** `DemandPolicies` (`Careful` = §7's `reader`, `Random`), players `careful` (Win), `random`
    (Ambiguous/Lose), `ignores-all` (Ambiguous; v0.1's `steward`, renamed – same play); `--report pressure` with the
    latency player.
- **Results (20 seeds, final code):** every player on target – careful 20 Win (score 0.63, Conscience 0.27), random
  19 Ambiguous + 1 Win, ignores-all 20 Ambiguous (0.11), listener 20 Win (0.56), genie 20 Ambiguous, silencer 19
  Ambiguous + 1 Win; the five players without laws see no trials and score Conscience 0 (strangers' defaults are
  neutral). Spiral (`--years 70`): none 9.6 min median (20/20 in window), all 10.8 (19/20), LimitOfChildren 10.7
  (20/20), meddle 10.1 (20/20) – all ON TARGET. About 30 demands a run (19 prayers, 7.8 trials, 3.6 strangers);
  1 / 2 / 3 cards open 49 / 25 / 3 % of the time from minute 3 at Normal, at least one 78 %.
- **Pressure – the design's numbers disagree with each other.** At 5 s per card the latency player misses 0 % at
  Slow, Normal and Fast and 65 % at Fastest: with countdowns of 20–26 s (§2.1) and at most three cards, 3 × 5 s is
  always enough below Fastest. The §7 targets (10–25 % at Normal, ≥ 30 % in the busiest minute, ≥ 35 % at Fast) are
  what a ≈ 12 s-per-card player gets: 10 % at Normal, 21 % in the busiest minute, 80 % at Fast. Meeting them at 5 s
  would take countdowns of ≈ 10 s (`openYears` ≈ 1), which contradicts §2.1 and makes Fastest unplayable. D84 calls
  the load a guess until played, so the approved countdowns stay, the targets stay in `balance.json → targets` as
  written, and `--report pressure` prints OFF for Normal and Fast. The playtest decides which number was wrong: the
  5 s (likely – reading a claim and checking the inspector is slower) or the countdowns. Levers if it is too easy:
  `openYears`, then the ramp's `intervalYearsAtMax`; if too hard: the same, the other way, then `maxOpen` 2.
- **Reason:** the approved slice; every choice above is the smallest that keeps the design's promises (facts that
  cannot drift, silence judged, no option right everywhere, a card never over the map).
- **Alternatives:** keep a prayer card over the map with click-through (D84 rules it out); judge on raise-time facts
  only (a fact checked later might not match); count a trial's Punish by the 24-hour window (a fair, slow trial would
  read as smiting an innocent); tune `openYears` to the 5 s model now (tuning a feel number blind, before the playtest
  D84 asks for).
- **Not done (1a scope):** the Godot SmokeTest checks the rail and the pause rule but not a real mouse click on a card
  button (headless input does not reach the GUI – a manual playtest check, as for the board); the README screenshots still show
  v0.1. Phase 1b (profile, codex, revelations) not started, as agreed.

## 2026-11-21 – Phase 1a playtest log

### D88. A local playtest log for the 1a playtest – visible, switchable, never leaves the machine
- **Decision:** before choosing between Phase 1b and retuning the pressure, the owner plays 2–3 runs with a playtest
  log that turns each run into numbers (docs/playtest-1a.md). No game rule or tuning number changes.
  - **What is recorded** (`user://playtests/run-YYYYMMDD-HHMMSS-seed<seed>.json`, one per run): a header (build =
    Core version + commit, seed, start speed, window size, local start time, short SHA-256 of the four config files,
    speeds, tick rate) and ordered records, each with the tick, wall seconds (pause included) and unpaused seconds:
    card shown (kind, prayer sub-kind, subject and their house, slot, cards open, speed), first hover per card, Find,
    inspected villager (map / board / Find / deselect), hovered house (on change), board open/closed, answered (time of
    the click, option, hidden tag right / wrong / neutral or need / whim, cost, landing tick), timed out (default, tag),
    dropped (reason), command refused (paused or not), speed changes (pause = 0), powers used outside a card (type
    only), echoes, markers (G good tension, T too much, N bored – with what was open, chaos, population), a town sample
    each in-game year, the end (reason, minutes, years, peak population, outcome, title, criteria) and the end-of-run
    answers. The `.md` next to it is the summary.
  - **Why this is not telemetry** (plan §0 / CLAUDE.md forbid telemetry): telemetry is data a program sends to its
    makers, unseen and usually unasked. This log is (1) **local only** – plain files in the player's own user folder,
    no network code anywhere, nothing is uploaded; the only way it reaches anyone is the player pasting the summary
    themselves; (2) **visible** – "● REC" in the top bar while it records, and the files are readable JSON and Markdown
    in a folder the end panel opens; (3) **switchable** – `[playtest] log=false` in `user://ui.cfg` (written on first
    start so it is there to find) or `--no-playtest-log` for one launch; (4) **for this branch's playtest** – on by
    default only on `claude/v0.2`. It records nothing about the player but what they did with the game.
  - **The hidden Verdict stays hidden:** nothing in the log is shown during a run (no tags, counts or scores); the
    summary is written only when the Verdict screen appears (or on quitting mid-run, with reason "quit"), and the
    questions panel sits beside the Verdict (x ≥ 1016 at 1280×720), never over it.
  - **Check definition:** a card is *checked* when, between it appearing and its answer or timeout, the player presses
    its Find, inspects its subject (map click, board row or Find) or hovers the subject's house; a subject already in
    the inspector when the card appears counts as checked then. Strangers have no subject and their deciding facts are
    always on the top bar, so their checks are reported as "not measurable" rather than guessed.
  - **Seconds per card** run from the card appearing to the **click** (not the tick the answer lands), on both clocks.
    "Missed" for a human is reported as a range – timed out with no hover and no check (surely missed) up to all
    timeouts (a card may run out while being checked, or be left on purpose) – because the pressure model counts a card
    that ran out mid-read as missed. Markers are G / T / N, **not F6 / F7 / F8**: the Godot editor binds those to run
    scene, pause and stop, so pressing one while playing from the editor could end the run.
  - **Where the code lives:** a new pure-C# project `src/Spg.Playtest` (net8.0, references neither Godot nor Core; in
    the solution and referenced by the Godot project, SimRunner and the tests): `PlaytestLog` (version 1, a future
    version is refused), `PlaytestRecord` + 17 record types (JSON-polymorphic on `"$type"`), `PlaytestRecorder` (no
    clock: the host passes `PlaytestTime` into every call; folds repeated hovers / houses / speeds), `PlaytestAnalyzer`
    → `PlaytestSummary`, `PlaytestMarkdown` (culture-invariant). In Godot only `Scripts/PlaytestTap.cs` has playtest
    logic (plus the UI-only `PlaytestEndPanel.cs`); Main, Hud, DemandRail, the board, TownView and VerdictScreen only
    expose small events (`RunStarted`, `SpeedChanged`, `CommandIssued`, `VillagerInspected`, `HoveredHouseChanged`,
    `VerdictShown`, `CardShown`, `CardHovered`, `FindPressed`, `BoardToggled`) raised on changes, never per frame.
    Files are written through a temp file and a rename.
  - **No Core change:** every field the log needs was already on an event or in state – the Conscience tag on
    `DemandAnswered` / `DemandTimedOut.Judgment`, need/whim on `Petition.Deserved` (kept by the tap from the card,
    never shown). The D85 proof was run anyway, because SimRunner's latency player gained an optional recorder: built
    before (`afe0b37`) and after into separate folders, `--report verdict --seed 1 --seeds 20`, the four `--report
    spiral --seed 1 --seeds 20 --years 70` runs (`--laws none`, `all`, `LimitOfChildren`, `--strategy meddle`),
    `--report pressure` and the seed-42 table are byte-identical (SHA-256 prefixes: verdict `d8cbbe5d712b`, none
    `9084bd8bbcf9`, all `c802e37bc3a7`, LimitOfChildren `659f02aa0143`, meddle `4b0367d996d8`, pressure
    `eacb4d177daa`).
  - **SimRunner:** `--report playtest --file <log.json>` / `--dir <folder>` prints the summaries (and the across-runs
    table) with the one number only it can add: the latency model's predicted miss rate for the player's own median
    seconds per card, seed and main speed (the game's own `.md` prints the command instead). `--report pressure
    --playtest-log <folder>` writes the latency player's runs as synthetic playtest logs; a test checks that at 5 s,
    Normal, seed 1 the analyzer reads back a 5.0 s median and the model's missed share.
- **Reason:** D84 and D87 call the load a guess until played, and D87 left the decisive number open (5 s a card in the
  model vs ≈ 12 s in the targets). A feeling alone cannot settle that; a log of one's own play can, without changing
  the game being measured.
- **Alternatives:** asking the player to time cards by hand (unreliable, and it changes how they play); screen
  recording (heavy, not analysable); the playtest code inside Spg.Core under `Spg.Core.Playtest` (the fallback the
  brief allowed – not needed: a second project caused no trouble in the Godot build); sampling every frame (allocates
  and bloats the log; records on events and changes instead); F6/F7/F8 markers (clash with the editor, above);
  computing the model's prediction in Godot (would move the latency player into Core or the game); a toggle in the
  game's UI (a half-recorded run is worse than none; ui.cfg and a launch flag are enough for three runs).

## 2026-12-05 – v0.3 design

### D89. v0.3 = free CC0 pixel art (Part A) + villager interactions through ties (Part B)
- **Decision:** `docs/design-v0.3.md`. Design only – no code in this commit. The v0.2 playtest is on hold by the
  project owner's choice; v0.3 is planned now.
  - **Part A – graphics, presentation only:** Kenney's "Tiny" family, all 16×16 and CC0 – Tiny Town (terrain,
    buildings), Tiny Farm (fields and crops by season), Tiny Dungeon (characters), Emotes Pack (pixel balloons),
    Pixel UI pack and Kenney Fonts (HUD, cards, Verdict). Nearest filtering + pixel snapping, variety by tint, y-sort,
    an outline for selection, a per-tile crowd cap with a "+N" badge, one `SpriteCatalog` that maps game things to
    pictures, only the used PNGs under `godot/assets/` with each pack's license and `docs/credits.md` (< 5 MB).
    Phases G0 (spike: screenshots, zoom decision) → G1 world → G2 people → G3 effects + emote layer → G4 UI skin.
    No Core change; verdict and spiral reports must stay byte-identical.
  - **Part B – villager interactions, Core:** ties per villager (≤ 4 friends, ≤ 2 grudges, updated daily) and eight
    interactions on top – friendship, influence, witnesses and gossip, grudges and feuds, mourning, charity,
    upbringing, ringleaders and cliques – shown with emotes, lines to ties for the selected villager, an inspector
    "Ties" section and a board column; five new demand cards (Feud, Plea, Justice, Orphan, Ringleader) using
    Conscience tags. The Verdict gains no criterion. Phases I1 → I3, after the v0.2 1a playtest.
  - **Order:** G0–G4 can run now, in parallel with v0.2 (they touch only `godot/`); I1–I3 wait for the playtest.
- **Reason:** the project owner asked for the graphics planned on the roadmap (a free CC0 pack such as Kenney's) and
  for interactions between villagers to make the game more interesting. Today villagers relate only through
  partnering and family ids, `Socialise` is a solo happiness gain, defiance spreads town-wide at once and stealing has
  no victim or witness, so the god's acts have no social ripple and the v0.2 cards have few facts worth checking.
- **Not verified:** pack contents beyond their store pages (which Tiny characters exist, whether a chapel can be built
  from Tiny Town pieces) – G0 checks them against the downloaded zips. Every number (crowd cap 6, emote budget 20, tie
  caps, sizes) is a starting point.
- **Alternatives:** Ninja Adventure (CC0, animated characters, but a ninja theme) – kept as the fallback, used instead
  of the Tiny family, never mixed; Tiny Swords (free but not CC0 – no redistribution even modified, and a 64 px grid
  too big for 400 people); keeping procedural art and only restyling it (cheaper, but the crowd stays unreadable);
  interactions as hidden numbers without emotes or lines (the player could not see or check them – against D84).
- **Plan changes when built:** "no binary art, placeholder visuals only" (CLAUDE.md / plan) becomes "CC0 art only,
  with licenses and credits"; the town-wide `DefianceSpread` becomes spread along ties (I3) only if the spiral and
  collapse targets hold.

## 2026-12-05 – v0.3 G0 art spike

### D90. Art spike: the Tiny family, fit zoom at 720p / integer 2× at 1080p, crowd cap 6 with merged badges
- **What was built (G0 only – no Core, rule, Main or presentation-script change):** `godot/Tests/ArtSpike.tscn`
  + `ArtSpike.cs` and `godot/Tests/Spike/*` (a dev tool like `Screenshot.tscn`, not in `verify.sh`). It runs a real
  Core `Simulation` (seed 42, shipped config, no commands) to **53 people (year 31, spring 10:00)** and **408 people
  (year 59, autumn 12:00, chaos 75)** and draws that state read-only – terrain from `TownLayout` and the seed,
  houses/site/temple/stockpile/villagers from `State`, ruins from `HouseBurned` events – with the Tiny family, with
  Ninja Adventure and with today's `TownView` + `VillagersLayer`, into an off-screen frame laid out like Main (map
  980×536 below the top bar, left of the side panel, above the demand rail; × 1.5 at 1080p). The brief's "year ~8
  ≈ 50 people / year ~55 ≈ 400" does not match seed 42 with the shipped config (6 people at year 8, 293 at year 55),
  so the spike ticks to the population instead. 15 shots in `docs/screenshots/v0.3-spike/` (the brief's 14 + a 3×
  one at 1080p, because 2× is not cropped there). Inventory: `docs/art-inventory.md`; credits: `docs/credits.md`.
- **Pack: the Tiny family (Kenney: Tiny Town + Tiny Farm + Tiny Dungeon, Emotes Pack, Pixel UI, KenPixel).** Never
  mixed with Ninja Adventure.
  - For: one palette and grid; 2×2 houses (roof TT 60/62 tinted per house + walls 84/85) sit on the 3-tile plot grid
    with a one-tile street between them, so the 408-person valley reads as a town of 45 houses with red counts
    (`tiny-1280x720-c-400-fit-nocap.png`); crops have exactly four stages for the four seasons; a stone chapel
    builds from Tiny Town pieces; tinted people stay readable in a crowd; emotes read at 1.5×.
  - Against Ninja Adventure (`ninja-1280x720-*.png`): 91 animated characters with children and elders, fire, smoke
    and magic FX, water autotiles – but its houses are 3×3 to 4×3 tiles and touch each other on the 3-tile grid
    (the 400 town becomes a carpet of roofs), fields have no crops (colour patches only), the theme is ninja /
    Japanese (dojo temple, torii), and its brighter, more varied people make the late crowd noisier, not clearer.
- **Zoom:** default = **the largest integer zoom that shows the whole valley, else fit** (nearest filtering, 2D
  snapping). That is **fit ×1.52 at 1280×720** (integer 2× crops the valley to 31×17 of 28×22 tiles:
  `tiny-1280x720-b-50-int2.png`) and **integer 2× at 1920×1080**, where the 1470×804 map holds the 896×704 valley
  whole and crisp (`tiny-1920x1080-e-400-int2-cap6.png`; fit would be ×2.28). The ×1.52 unevenness is visible on 1 px
  outlines up close but not at reading distance; ×2.28 is worse value than a crisp 2×. Wheel: integer steps (1×–4×)
  plus the fit level. **G1 must check** that the map `SubViewport` renders at window pixels at 1080p (the spike
  sized it in physical pixels; Main's `SubViewportContainer(Stretch = true)` under `canvas_items` may size it in
  1280×720 logical pixels and upscale, which would blur or double pixels).
- **Crowd cap: N = 6 per tile, with one badge per cluster.** At 408 people the cap hides 99, all at the plaza –
  the 3×3 plaza tiles with 7–21 people each – while no field tile holds more than 6, so the bands stay a dense but
  readable ribbon of individuals. Per-tile badges then collide in a 3×3 block of "+13 +15 +11"
  (`tiny-1280x720-d-400-fit-cap6.png`): G2 merges capped neighbouring tiles into one "+N" badge for the group. A
  lower N would thin the fields without making them clearer.
- **Gaps and how G1–G3 fill them** (details in the inventory): river – two generated 16 px water tiles in the
  family's blues (done in the spike); fire, smoke, lightning, sparkles, light beam, torches – particles / drawn
  shapes in G3; children – the adult body at 75 % (G2); only one young-woman body – a palette-swap shader on
  clothes/hair in G2 instead of a whole-sprite `Modulate` (which tints skin too); construction scaffold – logs +
  bare walls + untinted roof as three stages; burned house – bare walls darkened + logs; kneel / hands-up poses –
  draw offsets and props (G2); food emote – an empty balloon + a produce icon; crows – none (TD 120 bat at most);
  empty plot – keep today's faint outline.
- **What the real files contradict in design-v0.3 Part A:** Tiny Town has **no water tiles and no rocks** (rocks are
  Tiny Farm 77/89; water is missing from the whole family); the Tiny family has **no fire, smoke, lightning,
  sparkles, torches, crows or scaffolding**; Tiny Dungeon has **13 humanoids, not 3 bodies – but no children and only
  2 women**; Tiny Town has no characters at all; the Emotes Pack has **8 pixel styles (not 16)** and no food balloon;
  the OpenGameArt Kenney Fonts are 2011's KenPixel, **capitals only**; Godot 4's texture import has **no filter
  setting**, so nearest is per `CanvasItem.TextureFilter` (or the viewport default) – the spike changes no project
  setting; "snap 2D transforms / vertices to pixel" exists **per viewport**, so it can be on for the map
  `SubViewport` only; integer 2× "means panning" only at 720p.
- **Assets:** 7 packs downloaded (with the owner's go-ahead) to `C:\dev\spg-art-source` outside the repo; kenney.nl
  answered scripted downloads with 403, so the Kenney zips came from Kenney's OpenGameArt uploads, Ninja Adventure
  from itch.io. `godot/assets/` holds only the used files: 3 Tiny sheets, 8 emotes, 1 UI 9-slice, 1 font, 6 Ninja
  tilesets, 15 Ninja character sheets, 6 Ninja emotes, each pack's licence, and Godot's `.import` files – **0.32 MB**
  (budget 5 MB); the 15 screenshots add 3.3 MB under `docs/`. Ninja's files stay only as evidence for these shots; G1 deletes them if the Tiny family is confirmed.
- **Plan change:** CLAUDE.md / AGENTS.md / plan §0 now say "No paid or non-CC0 assets. CC0 art only, under
  `godot/assets`, each pack with its licence file and listed in `docs/credits.md` (< 5 MB total)" (D89).
- **Core proof:** Core untouched; `--report verdict --seed 1 --seeds 20` is byte-identical to `claude/v0.3-design`
  (SHA-256 prefix `cecdff868700`). SmokeTest and LongRun unchanged and passing.
- **Not verified:** frame time at 400+ villagers in a live run (the spike draws once; G2's check); how the art looks
  at night under `DayNight`'s tint; whether kenney.nl's newer mixed-case Kenney Fonts fit G4 (not downloadable here).
- **Alternatives:** Ninja Adventure (above); mixing Ninja's characters/FX with Tiny buildings (rejected by D89 – two
  palettes and grids); always fit zoom (blurrier at 1080p for no gain); always integer (1× at 720p shows the valley at
  448×352 in a 980×536 map – too small); no crowd cap (the plaza is an unreadable heap of 9×15 people and nobody can
  be clicked there); a cap of 3–4 (thins the fields, which already read).

## 2026-12-07 – v0.3 G1 the world in pixel art

### D91. G1: the world is Tiny-family pixel art from one SpriteCatalog; the map renders at physical pixels
- **What moved to sprites (presentation only – no Core, JSON or rule change):**
  - `godot/art/catalog.json` + `SpriteCatalog` (`godot/Scripts/Art/`) are the only place that maps a game thing to
    texture regions: 78 keys (one tile, or a composite of tiles with offsets), variant families (`terrain.grass.0..1`,
    `crop.<season>.0..4`, `stockpile.0..6` …) and tints (roof per house, crowded, burning, burned). `SpriteKeys` lists
    every key the game asks for; `Validate()` fails Main's start (an `ERROR:` line) and the SmokeTest if one is missing,
    a family lacks `.0`, a terrain family is not single tiles or the seasons have different crop counts. Composites stay
    as pieces (not baked images) so they also work under the headless renderer.
  - **Terrain** (`TerrainLayer`, `TerrainPlan`): three `TileMapLayer`s (ground, crops, decor) built once per world from
    `TownLayout` and the seed – grass with a tuft variant and a few flowers, the road and the temple's step, the 3 × 3
    plaza with the well, the river (two generated water tiles, as in G0), the forest as Tiny Town's canopy 9-slice that
    bulges irregularly to the valley, fringed by round, tall and pine trees with gaps (the first try – one tree per
    tile – read as an orchard grid), rocks (Tiny Farm), bushes and mushrooms. 34 tiles of countryside each side, so
    the widest view (1× at 1920×1080) never shows the void. Decor never sits where a building, doorstep or the road
    will be.
  - **Fields:** Tiny Farm furrows + one crop kind per column (wheat, corn, cabbage, tomato, turnip); the stage is
    Core's `SeasonIndex` (spring sprout → summer growing → autumn ripe → winter withered). Only the crop layer is
    rewritten, when the season changes.
  - **Buildings** (`BuildingsLayer`): one canvas item that draws catalog sprites sorted by their base, rebuilt from
    State after ticks and redrawn only when what it shows changed (a hash of houses, residents, lights, site stage,
    ruins, food level) – not per frame. Houses are 2 × 2 tiles: roof (Tiny Town 60/62, tinted per house id like the old
    `Art.RoofFor`) over walls (84 window / 85 door) that redden with crowding, the old red resident count, lit windows
    after dusk (a generated overlay on tile 84's panes) and a doorstep path tile. The plot is the house's
    **bottom-right (door) tile**, so the footprint is tile-aligned and a click on any of its four tiles is the house; a
    house exactly centred on its plot would cover parts of nine tiles, which no "click any of its 4 tiles" rule fits.
    Building site in three stages from `Construction.Progress` (logs + crate → bare walls + log → walls + untinted
    roof). Burned plots come from `HouseBurned` events: the house shows burning (tinted) for 8 in-game hours, then a
    darkened ruin with logs, until the plot is built on again. **Core keeps no burned plots in `TownState`, so after a
    save/load the ruins are gone** (the plots are simply free; nothing in the game saves mid-run today). The chapel
    (Tiny Town stone pieces + Tiny Dungeon gravestones, 5 × 3 tiles bottom-centred on the temple tile); the stockpile as
    0–6 crates and barrels by food per head (same formula as before); the plaza is terrain. Free plots keep the faint
    outline (2 × 2 now).
  - **Legend:** houses, crowded house, temple, stockpile, plaza, site and fields are drawn from the catalog (scaled
    to fit 20 px); people and the law-break mark stay procedural.
  - **Art.cs** keeps only people, the law-break "!" and the two primitives the HUD arrows use; houses, sites, temple,
    stockpile, trees, rocks, crops, `RoofFor` and the world colours (also in `Palette`) are deleted.
- **The 1080p viewport fix and the proof:** a throwaway probe showed that under `canvas_items` stretch Main's old
  `SubViewportContainer(Stretch = true)` gives the map `SubViewport` the container's **logical** size – 980 × 536 in a
  1920 × 1080 window (headless and windowed alike) – which is then scaled up 1.5×, blurring or doubling art pixels.
  Now the `SubViewport` is not in a container: `Main.FitMapViewport()` sizes it every frame to the map rectangle ×
  the window's scale (window width ÷ visible width = 1.5 at 1080p), a `TextureRect` (nearest, `Scale`) shows it 1:1
  in the same rectangle, and the camera works in physical pixels (`CameraRig.PixelScale`). Nearest filtering is the
  map viewport's `CanvasItemDefaultTextureFilter`; `Snap2DTransformsToPixel` / `Snap2DVerticesToPixel` are set on the
  map viewport only – **no project setting changed**. Proved three ways: (1) the SmokeTest asserts the map viewport is
  980 × 536 at 1280×720 and 1470 × 804 at 1920×1080 (= the map's physical size) and back again after resizing;
  (2) `g1-400-day-1920x1080.png` was taken in a real 1920×1080 window at the default zoom (art 2×): in the countryside
  on both sides of the map **70,440 of 70,440** 2 × 2 pixel blocks are uniform, i.e. one art pixel is exactly 2 × 2
  screen pixels; over the whole map 96.0 % are, the rest being the procedural villagers, count badges, smoke and the
  HUD's V / Legend buttons drawn over the map; (3) every world ↔ screen conversion (clicks, hover, prayer lights,
  wheel, drag) goes through `TileMapping.WorldToScreen` / `ScreenToWorld` with the physical scale.
- **Zoom rule as built (`CameraRig`):** default = the largest integer art zoom **≥ 2×** that shows the whole valley,
  else the zoom that fits it – fit ×1.523 at 1280×720, integer 2× at 1920×1080 (D90 says "largest integer zoom that
  shows the valley"; 1× always shows it, and D90 itself rejects 1× at 720p as too small, hence the ≥ 2). The default
  follows window resizes until the player steers. The wheel steps through art 1×, 2×, 3×, 4× and the fit level
  (inserted in order, dropped if it equals an integer level), around the cursor, instantly (no glide through
  fractional zooms). Pan by drag/keys and the board's camera jump are clamped so the view stays on the valley plus a
  one-tile margin (centred on an axis where the view is wider). The old "start close and pull back as the town grows"
  framing is gone: the god sees the whole valley from the start; C returns to the default view.
- **Input stays exact:** `TileMapping` is the one place for tile ↔ world ↔ screen; `Main.ClickMap` /
  `HouseAtScreen` are what the mouse uses. The SmokeTest, at 1280×720 and at 1920×1080 and at fit and 2×, computes
  screen points from the camera's own centre and zoom (independently of Main's conversion) and checks: three points
  on each of a house's four tiles find that house, the tile beside it does not, and a click on a villager selects
  them; the rail still clears the map. Houses still have no click selection (only the hover tooltip and the playtest
  log's hovered-house record) – adding one is UI, not G1.
- **The fire close-up is two shots:** the brief asked for one frame with a burning house and a building site. A fire
  only breaks out in a full town (no free plot, so no site), the burned plot is then the only free plot, and Core's
  builders open the next site on it the next morning (the ruin gives way to it). A probe of seed 42 and of seeds 1–40
  (10–24 fires each, ≈ 70 years) found no hour with both. Fires break out at midnight, so the burning state (8 h) is
  only ever seen at night. `Screenshot --fire` / `--rebuild` therefore find, in a separate headless run of seed 42,
  three hours into the first fire (`g1-fire-3x-1280x720.png`, year 60, night) and the first daytime hour of a
  rebuild site on a burned plot (`g1-rebuild-3x-1280x720.png`, year 71), both at integer 3×. While fast-forwarding
  they make effects instant (`FxTimeScale`), because effects run in real seconds and the fires of the skipped hours
  would otherwise still blaze in the shot and fill the fire slots (a live run at top speed can show the same
  lingering smoke over a rebuilt house – G3's effects pass, not G1).
- **Left procedural, and why:** villagers, the law-break flash, the selection marker (G2); fire, smoke, lightning,
  sparkles, riot and prayer lights (G3 – the family has no such sprites, D90); the count badge and free-plot outline
  (no sprite fits; G2's crowd badge will restyle badges); the HUD and fonts (G4). Water and the lit window are
  generated tiles in the family's palette.
- **Assets:** Ninja Adventure removed from `godot/assets/` (D90 confirmed the Tiny family); `ArtSpike` still builds
  as a Tiny-only dev tool (its Ninja and procedural modes are gone; the G0 shots stay as D90's evidence).
  `godot/assets/` is now **51,576 bytes (0.05 MB) in 32 files** with `.import` files; the catalog JSON is added to
  both export presets' include filter so exported builds carry it.
- **Checks:** `tools/verify.sh` green – 417 tests (Core untouched), SmokeTest 51 frames, LongRun's three
  runs with no `ERROR` / `leaked` line. `--report verdict --seed 1 --seeds 20` (SHA-256 `cecdff868700…`) and
  `--report spiral --seed 1 --seeds 20 --years 70` (`9084bd8bbcf9…`) are byte-identical to `claude/v0.3-g0`.
- **Not verified:** frame time at 400+ villagers in a live run (G2's check; the world adds no per-frame work);
  non-16:9 or fractional window scales beyond the floor-to-whole-pixel sizing (a 1366×768 window gives a 1045 × 571
  viewport shown in a 1045.3 × 571.7 rectangle – sub-pixel, not checked by eye); exported builds (not exported in G1).
- **Alternatives:** keep the 32-unit world and draw sprites at 2× (chosen: villagers, effects and every tile-based
  number stay as they are) vs a 16-unit world (cleaner zoom numbers, but G2–G3 code and FX sizes would change now);
  keep the container and set a project-wide `canvas_items` → `viewport` stretch (would pixelate the whole HUD and
  change UI at every size); bake composites into images (fails under the headless renderer, which has no image
  readback); one `Sprite2D` node per building piece (more nodes to pool and free for the same picture); a house
  pixel-centred on its plot (not tile-aligned, see above).

## 2026-12-08 – v0.3 G2 the people in pixel art

### D92. G2: villagers are Tiny Dungeon sprites with a palette-swap shader, capped at 6 per tile with merged "+N" badges
- **Sprite mapping (presentation only – no Core, JSON or rule change):** new catalog keys `villager.man.0..1`
  (Tiny Dungeon 85, 98), `villager.woman.0` (99), `villager.elder_man.0` (86), `villager.elder_woman.0` (100), chosen
  from Core's `Sex` and `LifeStage`; a man's variant is picked by id. **Children** are their sex's adult body at
  `people.childScale` = 0.75. Props: `villager.prop.gather` (Tiny Town 116 hoe) for GatherFood,
  `villager.prop.build` (Tiny Dungeon 117 hammer) for Build, `villager.prop.eat` (Tiny Farm 125 loaf – the family
  has no bowl, art-inventory) for Eat and StealFood. Worship is a pose: the body is drawn 3 art px lower and still
  (kneeling). A riot (`RiotBroke`) jitters the people near the plaza for 4 s. Sleeping and resting-at-home people are
  indoors and not drawn, as before; no new rule was invented for who is where. Facing flips with the walking
  direction, and moving people bob 1 art px on a 2-frame cycle; idle people stand still.
- **Shader (`godot/art/villager.gdshader`):** one `ShaderMaterial` for every villager. The per-villager choice
  travels in the draw's modulate colour, which the shader decodes in `vertex()` and then resets to white: `r` =
  (hair + 8 × body kind) / 255, `g` = clothes / 255, `b` = mode / 255, `a` = alpha. Hair (8) and clothes (8) palettes
  are catalog tints (`villager.hair`, `villager.clothes`), passed in as uniforms; the indices come from hashes of the
  villager id. The shader recolours a pixel only if its source colour **and** its row inside the 16 px tile match the
  body's hair or clothes rule (per body kind: e.g. the man's brown above row 9 is hair, his grey is clothes; the old
  woman's brown below row 11 is her dress), keeping the source shading through a luma ratio. Skin (f7c282, e19a65),
  outline (3f2631) and eyes (262b44) are never changed. Modes: recolour, selected, hover, law break, plain (props).
  It works in gl_compatibility and under the night `CanvasModulate`.
- **Outline:** the selected villager gets a 1 art px yellow outline (`villager.selected`) drawn as four silhouettes
  offset by one art pixel, then the body; hover gets a pale one. The **law-break flash is now a red outline**
  (`villager.lawbreak`) that blinks while the flash lasts, plus the old "!" above the head. Prayer lights are
  unchanged (G3).
- **Y-sort:** a `Sorted` node (`YSortEnabled`) under the world holds the decor `TileMapLayer` (trees, rocks, bushes;
  y-sorted, tile `YSortOrigin` at the trunk), one `BuildingRow` canvas item per building base row and one
  `VillagerRow` per tile row. Each row draws its walkers in one batched `_Draw` with the shared material; there is no
  node per villager. People walk behind houses and trees and in front of them. People whose Core tile is covered by a
  building (house plots, the site, the chapel, the stockpile) stand on its doorstep, the tile below.
- **Crowd cap as built:** at most `people.crowdCap` = 6 people are drawn per tile (the tile under their feet, each
  frame, so walking crowds are capped too), in id order, the selected villager always among them. Capped tiles are
  merged by 8-neighbour flood fill into **one "+N" badge per cluster** (N = everyone hidden in the cluster), placed
  above the cluster's top row at its centre. The board, inspector and every count stay exact. **Clicking a capped
  tile cycles** through everyone on it by id (including the hidden ones; the click also accepts the tile 0.6 tile
  below, where the bodies stand); the inspector heads the villager with "3 of 21 here (click again for the next)".
- **Badges:** house counts and "+N" share one style, drawn in a `CanvasLayer` inside the map viewport at screen
  pixels (`MapBadges`, the default fallback font at 14 logical px × the window scale, so 14 px at 1280×720 and 21 px at
  1920×1080 at any zoom): a dark rounded pill with a 1 px border; a house count is white up to capacity, amber over,
  red at 1.5× or more; "+N" is white. Number strings are cached; nothing is allocated per frame.
- **Frame time (method and numbers):** `godot/Tests/Perf.tscn` (`-- --people 400 --size WxH --seconds 60 --speeds
  1,4`) opens a real window with vsync off, fast-forwards seed 42 at top speed until 400 people (year ≈ 60), waits
  3 s, then records every frame's delta for 60 s per speed and prints the average and p99. Same probe, same machine
  (i7-9700K, GTX 1070, Windows 11, gl_compatibility), G2 against a `claude/v0.3-g1` worktree (procedural people):
  | Window | Speed | G2 avg | G2 p99 | G1 avg | G1 p99 | People in the window |
  | --- | --- | --- | --- | --- | --- | --- |
  | 1280×720 | 1× | 3.66 ms | **8.91 ms** | 49.87 ms | 60.39 ms | 437 throughout |
  | 1920×1080 | 1× | 3.74 ms | **9.82 ms** | 48.43 ms | 61.06 ms | 437 throughout |
  | 1280×720 | 4× | 4.11 ms | 12.62 ms | 4.67 ms | 53.62 ms | 474 → 0 |
  | 1920×1080 | 4× | 4.18 ms | 13.16 ms | 4.87 ms | 54.49 ms | 474 → 0 |

  The target (≤ 16.7 ms p99 at 1×, no worse than the procedural art) is met: at 1× the sprites are about 13× faster
  on average and 6–7× at p99 than G1's procedural figures, whose per-villager vector drawing (≈ 20 fps at 437 people)
  was the real bottleneck. **At 4× the window is not a steady 400:** seed 42's town falls apart within those 60 s
  (474 → 0 people by year 75) whichever branch draws it, so the 4× averages are mostly an emptying valley; the p99
  catches the crowded first seconds (G2 12.6–13.2 ms, G1 54 ms). The 4× rows come from a separate `--speeds 4` run
  each; a combined `--speeds 1,4` run gives the same picture (G2 p99 12.3 / 12.9 ms, G1 29.4 / 36.1 ms, its 4× window
  starting from a town already past its peak). The probe prints the population at the window's start, end and
  lowest, so a later phase can tell a steady load from a collapse.
- **Export check:** the "Windows Desktop" preset built `builds/windows/StopPlayingGod.exe` (not committed); launched
  with `--quit-after 600` it printed "Sprite catalog: 86 sprites loaded, villager shader ready" and started a new
  world, with no `ERROR:` line. The catalog JSON is in the presets' include filter (G1); the shader is a resource and
  is exported with all resources. (Launching it wrote one playtest log to the user data folder, which was deleted.)
- **Left procedural, and why:** the "!" above a law breaker and the selection triangle (emotes and markers are G3);
  fire, smoke, smite, bless, sparkles, riot and prayer lights (G3); the free-plot outline (no sprite fits); the HUD
  and fonts (G4). `Art.cs` keeps only the triangle and the "!".
- **Tests:** the SmokeTest checks the new keys and the shader load; a child is drawn smaller than an adult; the
  selected villager has the outline; villager clicks work at 1280×720 and 1920×1080, at fit and 2×; the badge font size
  and the number of house badges; with the cap set to 1 the live town's capped tiles form clusters with one badge
  each, and a synthetic 3 × 3 plaza (cap + 6 people per tile) gives exactly one "+54" badge while a lone tile gives its
  own (a synthetic case because a live town at smoke-test age rarely crowds neighbouring tiles); repeated clicks on a
  capped tile visit every villager on it by id and the inspector shows "k of n here"; rail and map still don't overlap.
- **Checks:** `tools/verify.sh` green – 417 tests (Core untouched), SmokeTest 55 frames, LongRun's three runs with
  no `ERROR` / `leaked` line. `--report verdict --seed 1 --seeds 20` (SHA-256 `cecdff868700…`) and `--report spiral
  --seed 1 --seeds 20 --years 70` (`9084bd8bbcf9…`) are byte-identical to `claude/v0.3-g1`; `git diff
  claude/v0.3-g1 -- src tools` is empty.
- **Screenshots:** `Screenshot --plaza` frames the plaza at the camera zoom given; `--lawbreak` waits for a daytime
  law break in sight, selects the nearest adult and clears older flashes (`VillagersLayer.ClearLawFlashes`) so the
  shot shows one red outline, not a dozen stale ones from the fast-forward.
- **Alternatives:** one `Sprite2D` per villager with its own `ShaderMaterial` (500 nodes and materials, and
  instance uniforms are not in gl_compatibility); whole-sprite `Modulate` tint (also tints skin – rejected in D90);
  pre-baked recoloured textures (8 × 8 × 5 bodies, and no image readback under the headless renderer); capping by
  Core tile instead of the feet tile (misses crowds walking through a tile); one badge per capped tile (the plaza
  became a wall of badges in the G0 spike).

## 2026-12-10 – v0.3 G3

### D93. G3: effects and emotes are pooled pixel art that run in game time and only show what Core publishes
- **Presentation only – no Core, JSON or rule change.** `git diff claude/v0.3-g2 -- src tools` is empty;
  `--report verdict --seed 1 --seeds 20` and `--report spiral --seed 1 --seeds 20 --years 70` are byte-identical to
  G2 (SHA-256 prefixes cecdff868700 / 9084bd8bbcf9).
- **Art:** every effect and balloon is a catalog key (`godot/art/catalog.json`, 108 keys). The eight balloons are
  Emotes Pack Style 1 (`emote.alert/sad/anger/heart/music/sleep/question`, `emote.food` = the empty balloon with
  Tiny Farm's loaf at half scale – catalog pieces gained an optional `scale`). Nothing in the Tiny family or the
  Emotes Pack is a bolt, flame, smoke puff, sparkle, beam, torch, glow or selection marker, so those are **16
  generated 16 × 16 pixel maps in the Tiny palette** (`GeneratedArt` sheet `fx`, from `FxPixels.cs`): flame ×2,
  smoke ×2, sparkle ×2, dust, bolt top/middle/bottom, beam, torch ×2, ember, a stepped glow ring and the marker arrow.
  Tints `fx.inspire`, `fx.fireglow`, `fx.flash` and `map.lost` live in the catalog too. Drawn at integer art scale,
  nearest filter – no vector shapes left on the map.
- **Effects follow game time:** a presentation `GameClock` reads Core's tick plus Main's tick accumulator (game
  hours, fractional); every effect lifetime is in game hours and steps by the clock's delta, so effects scale with
  the speed, freeze while paused (delta 0) and never outlive what they show. Smite: bolt 2.4 h (3-tile column,
  flickering), white flash halo 1.5 h, 8 dust puffs, 6 embers. Bless: sparkles fall over the blessed area for 10 h.
  Inspire: a 6-tile light beam with a halo and rising motes for 10 h. Fire: Core removes the house and publishes
  `HouseBurned`; the map shows it burning for `BuildingsLayer.BurningHours` (8 h) – flames and smoke for exactly
  that long, a puff of 10 big smoke clouds as it burns down, then smoulder smoke for 16 h – and every particle of that
  plot is killed the moment the plot is no longer a ruin (built on again), so at 4× nothing lingers over a rebuilt
  house. The longest a fire's trace can last is 8 + 16 + 6 = 30 game hours (`FxLayer.FireTraceHours`). Riot torches:
  every other drawn rioter (id order, ≤ 6) carries a 2-frame torch with embers for the riot's 16 game hours. Only the
  screen shake and the white Reset fade stay in real time (UI feedback, `FxTimeScale`).
- **Pools (no per-frame allocation):** one fixed `FxParticle[1024]` array (struct, swap-remove), ≤ 16 bursts, ≤ 16
  particles per emitter per frame; one `Emote[160]` pool with a 20-slot shown list and an 80-slot candidate list.
  No nodes, tweens or styleboxes are created after start-up.
- **Layers and night:** smoke and dust are world-space under the day/night `CanvasModulate`; flames, sparks, bolt,
  beam, torches and fire halos are drawn by `FxGlow` in an overlay `CanvasLayer` (layer 2, follows the viewport)
  above the tint, so they glow at night (fire halo alpha 0.25 + 0.55 × night). Lit windows use the inverse of the
  night tint as modulate, so they stay bright under it. Checked in the fire-at-night shot.
- **Lost town (D80):** `LostLook` – a full-rect `ColorRect` with a screen-texture shader (desaturate 0.8, multiply by
  the `map.lost` shade) on canvas layer 1 – turns on the frame Core's `State.IsLost` is true and off on a new run.
  Empty houses in a lost town are drawn with the burned tint (ruins). Effects keep their colour above it; emote
  balloons take the same shade (a modulate), so they do not shine white over the grey. No new rule; crows are still
  missing.
- **Emotes – triggers as built (all from what Core publishes or holds, never a new rule):** `LawBroken` → "!" on the
  lawbreaker (replaces the procedural "!" and triangle); `CoupleFormed` → a heart on both; `VillagerDied` (not the
  Reset) → sad on up to 8 of the household (same `HomeId`) or anyone within 1.5 tiles; `RiotBroke` → anger on every
  drawn rioter for the riot's hours; hunger crossing `Chaos.HungryLevel` (60) upward → the food balloon; starting to
  socialise on the plaza's 3 × 3 → music; a house with sleepers in it → zZz over its roof; a waiting prayer → "?" over
  the petitioner (the restyled `PrayerLights`: the balloon over a pulsing stepped glow, integer pixel scale, still
  sized for the click).
- **Emote budget and priority:** `people.emoteBudget` = 20 on screen. Priority Alert 50 > Sad 40 > Anger 30 >
  Hungry 25 > Heart 20 > Music, Sleep 10 (violence > grief > anger > love > chatter). Lifetimes in game hours: Alert
  12, Sad 16, Anger = the riot, Hungry 10, Heart 12, Music 6, Sleep 8. One balloon per villager or house (a new one
  replaces it only if at least as important); when the pool is full the weakest, then oldest, is overwritten. Each
  frame the live ones whose anchor is drawn and on screen become candidates, the top 4 × budget by priority (then
  newest) are kept, and they are placed greedily without overlapping (closer than 0.9 tile in both axes is dropped),
  so the lower ones go first. A villager hidden by the crowd cap, indoors or off screen has no anchor, so no balloon.
- **Selection marker:** the generated `marker.selected` arrow, bobbing 1 art px over the selected villager's head
  (balloons above them lift to make room); replaces the procedural triangle.
- **Removed procedural drawing:** `Art.cs` keeps only `Triangle` (the legend/board HUD arrows, G4);
  `LawBrokenIcon`, the old `FxLayer` vector flames/smoke/sparkles/bolt, the riot jitter's drawn marks and the
  villager layer's "!" and selection triangle are gone. Still procedural on the map: house count and "+N" badges
  (G2, text), the empty-plot outline, and the screen shake / red-white flashes (UI).
- **Frame time:** `Tests/Perf.tscn`, same machine as D92 (GTX 1070, i7-9700K), seed 42, vsync off, one
  speed per process; since G3 the 3 s warm-up runs paused, so every window starts the moment the town reaches 400
  (441 people, year 60, **not lost**) – the town then goes lost within the window, as seed 42 does by year 62.

  | Window | Speed | G3 avg | G3 p99 | G2 avg | G2 p99 | People in the window |
  |---|---|---|---|---|---|---|
  | 1280×720 | 1× (60 s) | 2.89 ms | **4.03 ms** | 3.66 ms | 8.91 ms | 441–475, lost after 11 s |
  | 1920×1080 | 1× (60 s) | 4.33 ms | **6.97 ms** | 3.74 ms | 9.82 ms | 441–475, lost after 11 s |
  | 1280×720 | 4× (20 s) | 2.89 ms | 4.36 ms | 4.11 ms | 12.62 ms | 441 → 372 (372–475), lost after 3 s |
  | 1920×1080 | 4× (20 s) | 3.25 ms | 5.15 ms | 4.18 ms | 13.16 ms | 441 → 372 (372–475), lost after 3 s |

  The target (≤ 16.7 ms p99 at 1×) is met with room to spare; effects and emotes add no measurable cost. The G3
  numbers are lower than G2's mostly because of the method, not the code: G2's 4× windows ran 60 s into an
  emptying, burning valley after a year of 4× warm-up, and G2's 1× windows were taken on a different day. The worst
  single frames (9–23 ms) are rare hitches, not the effects – max is 8.8 ms at 1280×720 1×.
- **Pool peaks:** LongRun (three worlds, every power every 40–70 frames): particles peak 32 / 1024, bursts 2,
  torches 0 (no riot in those worlds), emotes held 10 / 160, shown 8 / 20; no leaks, no ERROR. SmokeTest fire check:
  peak 37–42 / 1024. The riot shot at 397 people: 6 torches, 20 balloons shown of 160 held.
- **Tests:** SmokeTest adds: every effect and emote key loads, the lost shader and budget exist; no balloon over a
  villager hidden by the crowd cap (cap 1); 50 triggers in one frame → exactly 20 shown, worst kept priority ≥ best
  dropped, 500 more keep the pool at 160; smite, bless, inspire and a fire started while paused stay identical for 3
  frames; after the fire's trace hours at 4× nothing of it is left on the plot; the lost palette is off until Core
  says lost and on the next frame. The G2 crowd check now lets an hour pass per frame (≤ a day) until two people
  share a tile – with 9 people it failed once by chance. LongRun checks the pools every frame and prints the peaks.
- **Known:** `FxLayer.cs` is about 500 lines (emitters for fires, bursts and torches plus their drawing); it reads
  in sections but is the first candidate to split (one emitter class per effect) when effects next change.
- **Alternatives:** `GPUParticles2D`/`CPUParticles2D` per effect (nodes per fire, real-time lifetimes that ignore
  pause and speed, harder to bound); Kenney's Particle Pack (not pixel art, clashes with the Tiny family); emotes on
  a timer in real seconds (would linger over a dead person at 4× and fly by at ¾×); a per-sprite grey tint for the
  lost town instead of one screen shader (touches every layer).

### D94. G4: the UI is one pixel theme from Kenney's Pixel UI pack, KenPixel for numbers and titles, prose stays readable
- **Presentation only – no Core, JSON or rule change.** `git diff claude/v0.3-g3 -- src` is empty (only the new
  `tools/ui-art/` script under `tools`); `--report verdict --seed 1 --seeds 20` and `--report spiral --seed 1
  --seeds 20 --years 70` are byte-identical to G3 (SHA-256 prefixes cecdff868700 / 9084bd8bbcf9).
- **One theme, set as the project theme:** `godot/art/ui_theme.tres` is `gui/theme/custom` in `project.godot`, so
  every Control in every CanvasLayer gets it (a theme on the root Window does not reach through CanvasLayers).
  `UiTheme.Apply` sets the root's default texture filter to nearest at start-up. All its boxes are `StyleBoxTexture`
  9-slices (tiled edges, modulate for shade) built from the pack's own pixels; no StyleBox, font or colour object is
  made in code any more (`Ui.PanelStyle`, `Ui.Face`, `Ui.ButtonFace`, `Ui.BarWithFill`, `Art.cs` and the
  `Palette.Panel/PrayerCard/Selection` colours are gone). The chaos bar swaps among four cached theme boxes
  (`ChaosBar/band0..3`) when its band changes; the speed buttons switch theme type variation only when the speed
  changes.
- **Art as built:** `tools/ui-art/make_ui_art.py` (Python stdlib only) cuts 19 PNGs from the unzipped pack into
  `godot/assets/pixel-ui-pack/ui/`, scaled 2× nearest so one art pixel is 2 px at 720p and exactly 3 px at 1080p:
  panel (9-Slice/Ancient brown), inlay (brown inlay – cards and insets), button / button_pressed (tan), button_disabled
  (grey), danger / danger_pressed (Colored red – THE RESET), check_on / check_off and their disabled greys (toggles,
  board scroll grabber), arrow down / left / right (fold icons – the left and right are the down triangle rotated),
  bar_empty plus yellow / green / orange / blue fills (sheet tiles joined without the sheet's gaps). Theme type
  variations: TopBar, VerdictPanel, CardPanel, CardEmpty, InsetPanel, TooltipPanel, BoardRow, SelectedButton,
  DangerButton, PowerBar, ChaosBar (bands), Fold, PixelLabel, HeaderLabel.
- **Fonts:** KenPixel (CC0, already in the repo) at 16 px – twice its 8 px grid, 24 px at 1080p – for numbers and
  short titles only: top-bar values, section headers ("LAWS", "DIVINE POWERS", "INSPECTOR", "WHAT HAPPENED",
  "PLAYTEST", "THE VERDICT"), the legend and board titles, map badge numbers, and the Verdict title at 32 px. It is
  imported without antialiasing or hinting and falls back to the default font for the few glyphs it lacks (en dash,
  ●). Everything read as text stays in Godot's default font at 14 px: card claims and speech, inspector, feed,
  legend labels, board rows, Verdict reasons and stats, playtest questions, tooltips. The Kenney Fonts source
  (`C:\dev\spg-art-source\Kenney Fonts\`) has no mixed-case face – every font draws lowercase as capitals – so no
  other font was added.
- **Reskinned (layout kept – D84 rail, side panel, board, legend):** top bar; laws panel (pixel toggles); Divine
  Powers buttons and THE RESET (red); inspector; event feed; demand rail cards (claim, speech, countdown bar, option
  buttons with costs, Find, paused and too-poor states); villager board (panel, title, sort buttons, mood bar, rows
  with hover and selection boxes, names shortened with "…" to fit); legend; Verdict screen; playtest end panel;
  tooltips. Text colours: `Palette.Text` 9.9:1 on panels and 8.3:1 on cards, `Palette.TextDim` 6.3:1 / 5.3:1
  (measured on the rendered shots). Disabled buttons are grey with dim text, toggles have grey disabled icons;
  hover brightens a button, the board row under the cursor gets a box.
- **Top bar fit:** the old bar clipped into a fixed-width box, so "CHAOS – TOWN LOST" ran into the year. Now nothing
  clips: the title and "● REC" moved to the head of the side panel, each fact is a prose word plus a KenPixel value,
  and in a lost town "TOWN LOST" replaces both the chaos number and its bar. `Hud.WidestTopBar` fills the bar with
  its widest possible texts (lost town, 4-digit population, 5-digit food, "(good harvest)", the longest season and
  time of day) and the smoke test requires ≤ 1280 px: 1272 px.
- **Cards at 14 px in the 140 px rail:** four lines of 14 px text need the room, so card lines have no extra line
  spacing, the card's rows are 1 px apart, the rail gap is 4 px (was 6), and the countdown seconds sit in a holder
  as high as the bar beside it (the label's empty line padding overhangs into the gaps). The longest config texts
  fit: the smoke test's three longest cards are 321 × 132 px.
- **G3 leftovers:** (1) chatter and love balloons (music, heart) are hushed while the town is lost or a riot is on
  (`EmoteTriggers.Hushed` → `EmoteLayer.Hushed`; existing ones are not shown, new ones not triggered); grief, anger,
  law-break, hunger, prayer and sleep stay. (2) `FxLayer.cs` (501 lines) is split with no behaviour change into
  `FxLayer` (171, the node and its public API), `Fx/FxKit` (pool, mapping, clock, the shared seeded random),
  `Fx/FireEffects`, `Fx/BurstEffects`, `Fx/TorchEffects` and `Fx/ParticlePainter`; the order of random draws is
  unchanged, and the smite, bless + inspire, fire, riot and lost shots (`--fixed-fps 30`) are byte-identical before
  and after the split. (3) Test runs no longer archive into the player's `user://runs`: `Main.ArchiveFolder` (null =
  none) is set to null by SmokeTest, LongRun, Screenshot and Perf (ArtSpike never archived); the game also accepts
  `--no-archive` and `--archive-dir <path>`. Normal play is unchanged (`user://runs`).
- **Tests:** SmokeTest adds: the project theme is the pixel theme and all 203 controls take their boxes (205) and
  fonts (61 labels) from it – none from Godot's default theme, no StyleBoxFlat; the 14 disabled buttons while paused
  each have dimmer text and their own box (toggles their own icon); with the longest cards bound, every visible
  label shows its whole text inside its panel and the screen at 1280×720 and at 1920×1080, and the legend's widest
  label fits; the top bar fits its widest texts; every Verdict title fits one line (widest "THE BENEVOLENT ABSENT
  GOD", 548 of 660 px); no music or heart balloon while lost (sleep still shows); after two Verdicts nothing new under
  `user://runs` (142 files before and after). Screenshot gains `--cards` (runs at 1×, blesses until three cards are
  open and one option is too dear, shoots running); with `--playtest` it shows the log folder as
  `%APPDATA%\…` instead of this machine's profile path.
- **Frame time:** `Tests/Perf.tscn` as in D93 (same machine, seed 42, vsync off, paused warm-up, one speed per
  process, each window starting at 441 people, year 60, not lost):

  | Window | Speed | G4 avg | G4 p99 | G3 avg | G3 p99 |
  |---|---|---|---|---|---|
  | 1280×720 | 1× (60 s) | 2.95 ms | **4.22 ms** | 2.89 ms | 4.03 ms |
  | 1920×1080 | 1× (60 s) | 3.44 ms | **6.93 ms** | 4.33 ms | 6.97 ms |
  | 1280×720 | 4× (20 s) | 2.94 ms | 4.55 ms | 2.89 ms | 4.36 ms |
  | 1920×1080 | 4× (20 s) | 3.02 ms | 4.75 ms | 3.25 ms | 5.15 ms |

  The UI skin costs nothing measurable: every p99 is within 0.2 ms of G3 and far under the 16.7 ms target. The town
  goes lost 11 s (1×) and 3 s (4×) into each window, so the lost-town top bar is measured too; worst single frames
  (max 23 ms at 1280×720 1×) are rare hitches, as in G3.
- **Written outside the repo while building G4:** Godot's user-data folder
  `%APPDATA%\Godot\app_userdata\STOP PLAYING GOD!\` – its own `logs\` and `shader_cache\`, the Verdict
  screenshots' playtest logs (two runs in `playtests-screenshot\`, `run-…-seed42.json/.md`), and the test scenes'
  `playtests-smoke\` / `playtests-longrun\` (created and removed by those tests, as before); the session's temp
  folder (scripts, comparison shots, logs) and `verify.sh`'s `%TEMP%\spg-verify\` logs. Nothing under
  `user://runs` (142 files before and after). The Pixel UI pack and Kenney Fonts sources in
  `C:\dev\spg-art-source\` were only read.
- **Export:** `--export-release "Windows Desktop"` into the git-ignored `builds/windows/` packs the theme and all 19
  UI images; the exported game ran 600 frames with `--no-playtest-log`, exit 0, no error lines.
- **Not done / known:** the art spike scene (`ArtSpike.tscn`) now also draws with the project theme; its committed G0
  shots were not re-rendered (they document G0). Hover on board rows and buttons was checked in code and by the
  theme's boxes, not by a real mouse in a headless run.
- **Alternatives:** a theme on the root Window (does not reach Controls under CanvasLayers); StyleBoxFlat colours
  matched to the pack (not pixel art, the brief asks for the pack's 9-slices); KenPixel for all text (capitals only,
  hard to read in sentences); a mixed-case pixel font from outside Kenney Fonts (the brief allows no other fonts);
  a taller demand rail for 14 px text (would shrink the pixel-exact 980 × 536 map, D91).

## 2026-12-10 – publishing the repo

### D95. History rewritten for publication: author emails → GitHub noreply, fresh repo, MIT licence
- **Decision:** before making the repo public, every commit authored or committed by the project owner was rewritten
  to one identity, `Vasilios Giogourtsoglou <17092072+Billeclipse@users.noreply.github.com>` (61 commits; Claude
  commits unchanged), and the `v0.1-prototype` tag was recreated with the same message and date. The rewritten history
  was pushed to a **new** repo `Billeclipse/stop-playing-god`; the original repo, with its pull requests, was renamed
  `stop-playing-god-dev` and stays private as the archive. Kept branches: `main` (fast-forwarded to `claude/v0.2`),
  `claude/v0.2`, `baseline`, `claude/godot-milestones-m1-m5-t8fmtl`; tags `baseline`, `v0.1-prototype`, and a new
  `v0.2-preview`. The intermediate branches (`claude/v0.3-design`, `-g0` … `-g4`, `claude/readme-screenshots`,
  `claude/export-presets`) are not carried over – their commits are all on `claude/v0.2`. Code and docs are MIT
  (`LICENSE`); the art stays CC0 (`docs/credits.md`).
- **Commit hashes changed.** Hash references in `docs/decisions.md` and `docs/progress.md` were updated to the new
  hashes; hashes inside commit messages and in older docs text that quote a hash (e.g. in this file's past entries
  written before today) may still show the old value. Old → new for the milestones: `3548b2e` → `b61fc0f`
  (v0.1-prototype), `844a412` → `e188c66` (baseline), `06e487b` → `3a477b4`, `ad48ec1` → `a8aa029` (D88),
  `87104cf` → `fc5f689` (G4, D94). A few example version strings in code comments and a test fixture keep their
  old hash values; they are examples, not references.
- **Reason:** a public repo shows every commit's author email; 41 commits carried a work address and 2 a personal one.
  GitHub keeps pull-request refs (`refs/pull/*`) forever and a force-push can't remove them, so rewriting in place
  would still have exposed the old commits through the three PRs – hence a new repo.
- **Alternatives:** publish as is (exposes the emails); squash everything into one commit in a fresh repo (clean, but
  loses the milestone history this project documents step by step); rewrite in place (PR refs keep the old commits).
- **Local clones** of the old repo can't pull from the new one (every hash differs): clone the new repo fresh.

## 2026-12-13 – v0.2.1-preview fixes (QA pass on `qa/v0.2-preview`, bugs B01–B11)

### D97. The project theme setting names an empty theme; the pixel theme is merged into it at startup (B01)
- **Decision:** `gui/theme/custom` now names `res://art/project_theme.tres`, an empty `Theme` with no dependencies.
  `UiTheme.Apply`, which `Main._Ready` already calls before it builds any UI, now first calls `UiTheme.Install()`. That
  merges `res://art/ui_theme.tres` into the project theme with `Theme.MergeWith` and copies the theme-wide defaults
  (`default_font_size`, base scale, default font) that `MergeWith` does not copy. `UiTheme.Current` reads the pixel theme
  resource itself, so code lookups don't depend on when the install ran (the merged theme holds the same objects).
- **Root cause:** Godot loads the project theme when it starts (`ThemeDB::initialize_theme`). That happens before it
  scans and imports the project, `--import` and the editor included. On a fresh clone `.godot/imported/` is empty, so
  the theme's 19 Pixel UI textures and KenPixel failed to load: 64 `ERROR:` lines, and `tools/verify.sh` failed on its
  first run and passed on its second (QA B01). Reproduced with `tools/verify-fresh.sh` at `73bb1ae` (40 `ERROR:` lines).
- **Why a merge into the project theme:** the HUD's Controls sit under CanvasLayers, and Godot does not pass a theme
  set on the root window through a CanvasLayer, so `GetTree().Root.Theme` would have missed most of the UI. Godot has
  no scripting setter for the project theme, but the one it loaded can be filled in. Everything that used the
  project theme before (every CanvasLayer, Godot's tooltip windows, popups) still does. Main doesn't run during an
  import or in the editor, so nothing loads the pixel theme before its files are imported.
- **Not an autoload:** the first attempt used a C# autoload. The fresh-worktree run caught it:
  `ERROR: Failed to create an autoload, script 'res://Scripts/ThemeLoader.cs' is not compiling`, because the first
  `--import` runs before the Godot assembly is built. Every scene that needs the theme instantiates Main anyway.
- **Regression checks:** `tools/verify-fresh.sh [commit]` runs `verify.sh` once in a fresh `git worktree` (no
  `.godot/`, `bin/` or `obj/`) under the ignored `scratch/`. The SmokeTest checks that `gui/theme/custom` names the
  stub, the stub has no `ext_resource`, and the pixel theme is installed. Because tooltips are separate windows, it
  also hovers Bless and checks that Godot's tooltip window draws the pixel theme's `TooltipPanel` box and tooltip
  label. `Screenshot.tscn -- --tooltip` shoots the same thing; compared with QA's `K12_hover_tooltip_bless.png`, the
  tooltip, board and legend look the same.
- **Cost:** the editor previews scenes in Godot's default theme (the game is unchanged).
- **Alternatives:** a second `--import` pass in `verify.sh` (hides the cause, and the editor still logs the errors on
  first open); committing `.godot/imported/` (build output in git); embedding the textures and font in the `.tres` as
  inline data (duplicates the art and needs a generator); setting the theme on each CanvasLayer's root Control (easy to
  miss one, and tooltip windows hang off the hovered control).

### D98. Only commands issued while paused are refused; an answer given while time ran survives the pause (B04)
- **Decision:** `Simulation.ApplyPendingCommands()` is replaced by `Simulation.IssueWhilePaused(ICommand)`, which the
  host calls *instead of* `Enqueue` while paused. A command issued while paused is rejected at once (`TimeStandsStill`),
  never queued and never logged; THE RESET is queued and the queue is applied at once, without advancing time.
  Commands issued while time ran stay in the queue through the pause and are applied at the next `Tick()`. If THE
  RESET comes first, they are applied just before it, in the order they were issued, so an answer given before the
  pause is in the log ahead of the Reset. `Main.Issue` routes on its pause state; `TownState` is unchanged.
- **Reason:** design §2.1 ("an answer queued on the tick a countdown ends wins") and §2.4 (only commands *issued* while
  paused are refused). Before, the paused path rejected everything in the queue, including an answer clicked just
  before Space (QA B04: answer → Space → B → unpause, and the card stayed open and could time out).
- **Tests (`PauseCommandTests`, written first; 3 of 6 failed on the old code):** answer, then pause, then a paused
  Bless (only the Bless is refused, and the answer wins at the next tick); answer on the card's last tick, then a
  paused law (the answer wins, no timeout); answer, pause, unpause with nothing in between (applied on the next tick,
  exactly once); an answer issued while paused is still refused and the card stays open; THE RESET while paused with
  nothing queued; THE RESET while paused after a running answer (answer first). The existing paused-command tests
  call the new method with unchanged assertions.
- **Alternatives:** a pause flag in Core set by the host, stamping each queued command (a second piece of state that
  the host must keep in step with its own speed); stamping each queued command with "issued while paused" (a wrapper
  type in the serialised queue, for no gain, since a paused command never needs queueing).

### D99. "Begin a new world" runs at the default speed (B05)
- **Decision:** the Verdict's button calls `Main.BeginNewWorld`, which starts the run and sets the speed to
  `presentation.speeds[defaultSpeedIndex]` (1×). `StartNewRun` itself doesn't touch the speed (tests and tools start
  runs at whatever speed they drive).
- **Reason:** THE RESET is allowed while paused, so a run can end paused. The next world then started paused, with
  powers greyed and nothing to show why (QA B05). A new world should look like a fresh launch.
- **Alternatives:** keep the speed from before the pause (a world can then start at 4×, which is surprising); show a
  "paused" banner instead (fixes the cue, not the surprise).

### D100. An open tooltip follows a pause flip (B08)
- **Decision:** when the HUD swaps the powers' and laws' tooltips for the "Time stands still…" text (or back), it
  sends the viewport a mouse-motion event at the cursor's current position.
- **Reason:** Godot reads a tooltip's text when it opens and checks it again only on mouse motion. A cursor resting on
  Bless kept the paused text after unpausing (QA B08). The extra event doesn't move the cursor, and it happens only
  when the held state flips, not every frame.
- **Test:** the SmokeTest rests the cursor on Bless while paused, unpauses without moving it, and waits for the open
  tooltip to show the running text; then pauses again and waits for the paused text.
- **Alternatives:** custom tooltip controls (`_MakeCustomTooltip`) whose label the HUD updates live (needs a subclass
  for each button type); hiding the tooltip window directly (Godot keeps its own pointer to it).

### D101. One helper for counts in player text: `Counted.Of` (B06)
- **Decision:** `Spg.Core.Text.Counted.Of(count, one, many, format)` prints a count with the word that agrees with
  it; the word is singular exactly when the number prints as "1". `ReasonText`'s `{count|one|many}` uses the same rule
  (`Counted.Word`). Used for the feed ("You inspired 1 villager.", the new-house line), the Verdict's stats ("1 law
  broken", "1 divine act"), plots left, ages in the inspector, hover and board tooltips, and the Bless/Inspire
  tooltips.
- **Reason:** QA B06 ("You inspired 1 villagers.", "1 divine acts"). The Verdict's reasons already agreed through
  config templates; the hand-written strings in Godot did not. A one-year-old read "1 years" too.
- **Tests:** `CountedTests` (0/1/2/11, a value that rounds to 1, formats, the two QA lines, and that `ReasonText`
  agrees).
- **Alternatives:** fix the strings one by one (they slip again); move every UI string into JSON templates now (a
  bigger change than a patch release needs).

### D102. The playtest log is off by default; only `--playtest-log` turns it on (B03, owner's decision)
- **Decision:** a launch records a playtest log only with `--playtest-log` (among Godot's arguments or after `--`).
  `--no-playtest-log` still works and wins if both are passed. The rule is `Spg.Playtest.PlaytestSwitch.IsOn`, which
  is pure and unit-tested; `PlaytestTap` passes it the command line. The `[playtest] log` key in `user://ui.cfg` is no
  longer read or written.
- **Why the key is ignored:** v0.2-preview wrote `[playtest] log=true` into every player's `ui.cfg` on first start
  (this machine's has it). If the key still counted, the log would silently stay on for exactly the players the owner
  wants it off for. A public player now never sees ● REC or the questions panel, and gets no files under
  `playtests/` unless they pass the flag.
- **Tests:** `PlaytestSwitchTests`. The SmokeTest is launched without the flag and checks that a plain launch would
  not record, on a machine whose `ui.cfg` says `log=true`; launched with `-- --playtest-log`, that check fails as it
  should. The test then turns the log on itself (`Main.PlaytestEnabled`) to check recording, as before.
- **Alternatives:** keep honouring `log=true` but stop writing it (still on for every v0.2-preview player); a menu
  toggle (no settings screen yet).

### D103. A rail card keeps its slot; §2.6 no longer promises "most urgent on the left" (B07, owner's decision)
- **Decision:** design §2.6 now says a card keeps its slot while open and a new card takes the leftmost free slot, so
  the slots are not ordered by time left; each card's bar shows its time. No code change: `DemandRail` already did
  this.
- **Reason:** the two rules in §2.6 conflicted once a slot freed up (QA B07: 15 s / 1 s / 25 s). Reshuffling cards
  under the cursor causes misclicks; keeping the slot was what the build did.

### D104. The window can't be made smaller than 1280×720 (B11)
- **Decision:** `WindowLimits.Apply` (called by Main at start) sets the root window's `MinSize` to the project's
  viewport size, 1280×720, the size the layout is designed for. On a screen whose usable area is smaller, the
  minimum is that area instead, so the window still fits.
- **Reason:** below 1280×720 the `canvas_items` stretch downscales the UI and prose loses pixels ("Worsh p", "Limit of
  Ch ldren"; QA B11). The layout itself held, so the fix is a floor, not a new layout.
- **Tests:** the SmokeTest checks `MinSize` and that asking for 800×600 leaves the window at 1280×720. In a real
  window, `Screenshot.tscn -- --size 800x600` also comes out at 1280×720.
- **Alternatives:** a second, smaller layout (a design task, not a patch); integer scaling with letterboxing (changes
  how 1920×1080 looks); allowing small windows with a bigger font (the panels would no longer fit).

### D105. `*.import` files are LF in every checkout
- **Decision:** `.gitattributes` has `*.import text eol=lf` (own commit; `git add --renormalize .` changed nothing,
  because the index already held LF through `text=auto`).
- **Reason:** Godot rewrites `.import` files with LF when it imports. With `core.autocrlf=true`, a Windows checkout
  wrote them as CRLF, so the first import left 32 files "modified". The clean-tree checks in `tools/release.sh` would
  then refuse it, and anyone could commit noise.
- **Alternatives:** `core.autocrlf=false` per clone (a step everyone has to remember); ignoring the dirty state in
  release.sh (hides real changes).

### D106. Version 0.2.1 everywhere; releases are built by `tools/release.sh` from a tag (B02, B09)
- **Decision:** one version, 0.2.1: `CoreInfo.Version` (what the playtest log stamps), `<Version>` in
  `Directory.Build.props` (every assembly; the SDK appends the commit, giving `0.2.1+<sha>`) and `project.godot`'s
  `application/config/version`. `VersionTests` keeps them equal. `tools/release.sh <tag>` builds both zips from a fresh
  worktree of an **annotated** tag under the ignored `scratch/`. It refuses a dirty tree, a non-tag, a lightweight tag,
  a tag whose name isn't `v<version>[-…]`, existing zips in the output folder, `ERROR:` lines in the import or exports,
  and a tree left dirty by the import. It also refuses assemblies (`StopPlayingGod.Godot.dll`, `Spg.Core.dll`,
  `Spg.Playtest.dll`, both platforms) whose informational version isn't exactly `<version>+<tag's sha>`.
- **What each zip holds:** the export, `README.txt` (template `tools/release/README.txt`: no "saves", the flags,
  where files go), `LICENSE.txt` (the game's MIT), `CREDITS.txt` (`docs/credits.md`, a note that prose uses Godot's
  built-in font, and every pack's `License.txt`), `GODOT-LICENSE.txt` and `GODOT-COPYRIGHT.txt`, and
  `DOTNET-THIRD-PARTY-NOTICES.txt`. The Godot files are written by a new tool scene, `res://Tests/Notices.tscn`, from
  `Engine.get_license_text()` / `get_copyright_info()` / `get_license_info()` of the engine that builds the release,
  which must report 4.7.2. The .NET file is the `THIRD-PARTY-NOTICES.TXT` of the exact runtime pack the export
  shipped, read from the exported `deps.json`. Both zips are made by `tools/release/make_zip.py`, which keeps the
  Linux binary at mode 0755.
- **Reason:** QA B02 (the v0.2-preview zips came from `ca4ff1e`, a commit on no branch, and stamped 1.0.0 / 0.1.0) and
  B09 (no licence notices in the zips, though Godot's MIT licence asks for them).
- **Alternatives:** copy Godot's `LICENSE.txt`/`COPYRIGHT.txt` from the source tree on GitHub (a download, and it can
  differ from the binary); CI builds (no external services, plan §0); tar.gz for Linux (the owner asked for zips; the
  zip keeps the executable bit anyway).

### D107. v0.3-preview = Part B "a living town", settled in a design interview
- **Decision:** `docs/design-v0.3.md` Part B (rewritten) and section C. Design only – no code in this commit.
  - **Scope:** I1 (ties, friendship, mourning) + I2 (witnesses and gossip, grudges and feuds, false accusations,
    Confession and Feud cards) + I3 (influence, charity, upbringing, ringleaders, prophets, single-villager
    Bless / Inspire, Orphan / Ringleader / Prophet cards). Each phase ends at a keep-or-cut gate (D87 spiral and verdict
    targets, the phase's report targets, visible on the map); what fails moves to v0.35 without holding the release.
  - **Ties:** adults ≤ 4 friends and ≤ 2 grudges, children ≤ 2 friends and no grudges; a friendship in ~1 game-year
    (~8 months with alike traits), fading in ~3 years without contact. `--report social` at year 30: median 2–3
    friends, 10–25 % loners, the top 10 % hold ≥ 30 % of ties.
  - **Ripple:** gossip goes one hop at half strength; resentment (faith −0.15, obedience −0.10, ~2 years) for those
    who loved a violent-death victim, fear (obedience +0.05, ~1 year) for strangers who saw it; smiting a hub must
    lower town faith ≥ 3× more than smiting a loner. Mourning is light: −0.15 happiness and −12 % work for ~1 year for
    a partner or child, half for ~6 months for a parent or friend, stacking capped at the partner amount.
  - **Grudges:** from a witnessed theft, a fight, or punishment on someone's accusation; fights need greed ≥ 0.6 and
    high chaos and cause no injuries or deaths (Core has no injury model); ≥ 2 crossed grudges between two families
    make a feud. False accusations come into v0.3 (≈ 25 % of grudge-born trials).
  - **Cards:** Justice and Plea (D89) are folded into Trial as an accuser and a plea line. New kinds: Confession,
    Feud, Orphan, Ringleader, Prophet, with the options and Conscience tags in §B6; Make peace and Inspire count as
    miracles for Restraint. Same cadence and total count as v0.2, new kinds picked by weight when their trigger
    exists: 30–50 % social cards after year 20, every new kind in ≥ 15 of 20 seeds.
  - **I3 numbers:** influence closes ⅓ of the trait gap in 5 years; charity prevents ≤ 20 % of thefts; upbringing is
    50 % parents' average + 50 % random; ringleaders (obedience ≤ 0.3, ≥ 3 friends) replace the town-wide
    `DefianceSpread`, which stays as a high-chaos backstop; prophets (faith ≥ 0.85, ≥ 3 friends) make true or false
    claims about the god's laws. If the spiral or collapse fails, influence and charity are tuned down first.
  - **Acceptance:** a fact-checker scripted player gets Right on ≥ 70 % of its answers, always-harsh on ≤ 30 %;
    < 1 ms per game day at 500 villagers for the new systems; p99 frame ≤ 7 ms at 400+ villagers; deterministic,
    save/load round-trip with ties and card state; an independent QA pass before the `v0.3-preview` tag.
- **Reason:** the project owner's answers in a grill-me-design interview (2026-12-21), after v0.2.1-preview and the
  Showcase. The aim is a town of people whose reactions give the god facts worth checking (D84), without touching the
  hidden Verdict.
- **Moved to v0.4:** the town's own scripture compared with the Verdict (with codex/revelations; shown mid-run it
  would give the Verdict away) and a council of elders that passes laws when the god is silent (changes the law
  system and what silence means for Restraint). **Open:** visible courtship, peacemakers, a "Redeem" trial option,
  the 5 s vs ~12 s card countdowns (the playtest after v0.3 decides).
- **Alternatives:** shipping after I2 (I3 in v0.35); Justice and Plea as their own cards (7 new kinds on a 3-slot
  rail); two-hop gossip (harder to read and balance); injuries from fights (a new Core model); a separate social
  card cadence (changes the pressure the playtest measures).

### D108. Part B corrected against the code before I1
- **Decision:** the step 0 check of D107 against the code found 16 contradictions. `docs/design-v0.3.md` Part B is
  corrected; where this entry and D107 differ, this one holds. Design only – no code in this commit.
  - **Chosen by the project owner:**
    - Hubs: 10–35 % of adults have 4 friends, pooled over 20 seeds. It replaces "the top 10 % hold ≥ 30 % of ties",
      which a cap of 4 makes impossible (ceiling ≈ 28 %).
    - Theft grudges go to witnesses, much more likely if they or a friend are hungry, and only while No Stealing is on.
      Food is shared, so a theft has no single victim.
    - Punishing a falsely accused villager is Conscience Wrong and a smite of an innocent for Mercy; pardoning them is
      Right. No new criterion: the existing innocent tag is used.
    - Upbringing moves traits 30 % toward those who raised the child, at adulthood. Traits are already inherited at
      birth (weight 0.6); a 50/50 re-roll would erase faith gained in childhood.
  - **Corrections that keep the intent:** durations in years in config (a year is 3 days); companions sampled at a few
    hours a day into a capped acquaintance list; mourning in points (−15 / −7.5) on the 0–100 happiness scale; defiance
    moves to at most one friend per day; the town-wide backstop from chaos 90; families are close kin by id; an
    orphan's default is today's rehousing, plus a guardian field; riots stay town-wide but record their origin; the
    Prophet example names a real law, and the card replaces design-v0.2 §2.3 #6; Right % counts only cards that have a
    Right answer; "…" comes from the Kenney Emotes pack already in use and prophets reuse "!"; p99 ≤ 7 ms at 1280×720
    and ≤ 10 ms at 1920×1080.
- **Reason:** I1–I3 would otherwise chase targets that can't be met or invent these rules one session at a time.
- **Alternatives:** a cap of 6 friends (more ripple and spiral risk); household food stores so thefts have victims (a new
  economy rule); a false charge judged by Conscience only; birth inheritance only (the Orphan card would change nothing).

### D109. v0.3 I1: the tie rules the design left open (2026-12-22)
- **Decision:**
  - **Family is never a tie.** Partner, parents, children and (half-)siblings by id don't become friends; a friend who
    becomes a partner stops being a tie. Family has its own lines and its own mourning.
  - **One 0–1 scale.** Affinity grows to 1, then the friendship starts at strength 1. It always fades (1 → 0 in
    `fadeYears`), and a meeting adds enough that company at every sampled hour gives a friend in exactly `friendYears`
    (or `alikeFriendYears` when greed, faith and obedience are close).
  - **Weakest gives way:** at the cap, a new friend replaces the weakest friendship only if that one has already begun to
    fade, on both sides. Otherwise the new one doesn't form: friends kept up are not swapped for strangers.
  - **Sampling:** hours 9 (worship), 14, 17 and 22 (asleep at home). Of two companions the first is someone already
    known, if present. An acquaintance list of 4. Building sites don't count as a place.
  - **Mourning:** one grief per dead person with the closest bond; happiness and work are capped together at one close
    loss. The temple visit is a new `Activity.Mourn` (6 h, by day), decided before the laws run, so nobody is judged for
    it. It changes neither faith nor mood. `DeathSystem` clears partner links after mourning is worked out.
  - **`--report social`:** grown-ups are adults and elders; churn is friendships formed plus ended per grown-up and
    year. The timing warms up 40 years first, else it measures the JIT (1–3.7 ms, varying from run to run). Its gate
    is a calm town of 500 with 2.2 friends each. A lost town filled up to 500 looked cheaper, but over a third of its
    people die each day and nobody has a friend.
  - **Cost:** the 1 ms covers `TieSystem` and `MourningSystem` together: 0.53 + 0.07 = 0.60 ms per game day at 500,
    nearly all of it sampling. `DeathSystem` spends up to 0.2 ms more on the days' deaths (who mourns, whose ties
    end), outside that figure, so I2 and I3 have about 0.2 ms left, not 0.4.
  - **Faster lookups:** arrays by villager id instead of a dictionary and a set, and a check for a new partner only when
    fading, took `TieSystem` from 0.72–0.76 ms to that. Seeds 42–61, without and with all laws, give the same saved
    `TownState` as the slower version at the end of every one of 100 years.
- **Tuning:** the first settings (hours 8/12/16/20, list of 8) were on target but had hubs at 9–11 % against a floor of
  10 %, and a set without a night hour gave no friendships from home at all. The chosen set was tuned on seeds 42–61,
  1–20 and 100–119. It holds on eight unseen blocks of 20 seeds (from 1000 to 5000 without laws, 1000 to 3000 with all
  laws): median 2, loners 11–18 %, hubs 15–24 %. With all laws on, loners are close to their 10 % floor.
- **Tests changed, not only added:** the new random draws move every seeded run.
  - `PacingTests` asked for a median opening chaos > 10 over seeds 1–7; it now asks for a mean > 6 over seeds 1–30
    (7.8). Those seven were a lucky group (11.2, now 6.8). Over 700 seeds, by the test's own formula, the mean is 8.1
    (standard deviation 3.0) both before and after ties, and only 11 (before) and 14 (after) of 100 groups of seven have
    a median above 10. Means of 30 seeds range from 7.2 to 9.0, so > 6 leaves room for chance but not for a calmer opening.
  - `PetitionSystemTests` uses seed 4 where seed 3 no longer has a lone open whim. The rule it checks holds on every
    usable one of 200 seeds, before and after.
- **Alternatives:** friendship strength starting low (new friends would be the first to go); always replacing the
  weakest (constant churn); mourning as worship (would raise faith for free).

### D110. v0.3 I1: how ties show (2026-12-22)
- **Decision:**
  - Lines come from Core only after a tick or a new selection. Someone indoors is where their house is. The lines sit
    above the night tint and under the balloons.
  - The board is 30 px wider (330) for the ties column, so names keep their room: friends green, grudges red if any.
  - The inspector's Ties section lists mourning, then grudges, then friends, because its end needs scrolling at 720p.
    It stays below the demand cards' facts.
  - Balloons: chatter shows music over both friends, which replaces music for anyone who starts socialising. Grief
    follows Core's `DeathMourned`, which replaces the old "household and bystanders" guess. Only a house that lost a
    partner or child is marked: one death in a big family otherwise marked nearly every roof.
- **Alternatives:** a feed line per mourning (the feed already reports deaths); a line to family only on request.

### D111. Part B corrected against the I1 towns before I2 (project owner, 2026-12-23)
- **Decision:** four corrections by the project owner. Where this entry and D107–D110 differ, this one holds. Docs only –
  no code in this commit.
  - **Theft grudges go to honest witnesses:** greed ≤ 0.3 and not kin of the thief, by chance; more likely if the thief
    is a repeat offender, or if the witness or a friend is hungry. Only while No Stealing is on. Replaces D108's "mostly
    hungry witnesses".
  - **Ripple target:** smiting the most connected grown-up costs ≥ 3× the town faith of smiting the least connected
    (connected = friends + close family), median over 20 seeds at year 30 and at year 45. Average hub against average
    loner is printed for information only.
  - **Time budget:** 2 ms per game day at 500 villagers in the calm town for all v0.3 systems together, now including
    what `DeathSystem` spends on mourners and ties. Replaces 1 ms for `TieSystem` + `MourningSystem` (D109). The
    frame-time limits don't change.
  - **Tie lines:** only friends (green) and grudges (red) get a line. Close family gets a short gold bar under their
    feet, or on their house if indoors. Replaces D110's gold lines.
- **Reason:** measured over 20 I1 towns with all laws, only 6–17 % of thefts have a hungry witness, but each has 1–9
  honest ones and 68–86 % are by repeat thieves. Friendless people still have 3–10 close relatives who mourn them, so an
  average loner is not a small loss. D109's 1 ms left out `DeathSystem` (up to 0.2 ms) and left I2 and I3 almost
  nothing. As lines, a dozen relatives buried the friends.
- **Alternatives:** keeping hungry witnesses (hardly any grudges); raising the cap on friends to reach 3× for the average
  hub (more spiral risk).

### D112. v0.3 I2: what gets around, and what it does (2026-12-23)
- **Decision:**
  - **Tales:** a theft, a violent death (Smite or mob), a pardon and an absolution are told; each witness tells their
    friends at 9:00 the next morning, when people first meet, and that ends the tale. A shaming, a penance or a repeat
    offence after a pardon shows "!" but starts no tale.
  - **Resentment and fear** are entries on the villager that remember exactly what they took or gave after clamping, and
    give back that much evenly. One feeling per death: friends and family resent it wherever they are and are not also
    afraid. Hearing of a death carries half strength.
  - **A friend who steals** never becomes an enemy at once: the friendship loses 0.35 of its strength. No friendship
    grows across a grudge.
  - **A refreshed grudge keeps its first date and cause.** Feuds turn on who was wronged first, so a new offence must not
    move the date. Only its strength goes back to 1.
  - **Quarrels** happen at the hours ties are sampled, at 25 % per meeting. A fight needs greed ≥ 0.6 in either of the
    two and chaos ≥ 50, and gives both a grudge.
  - **Theft grudges:** 5 % per honest witness, doubled for a thief with 3 breaks this year, doubled again if the witness
    or a friend is hungry.
- **Reason:** the design gives the effects, not the hours, the bookkeeping or the odds. Telling at midnight, when all are
  asleep, would never be seen.
- **Alternatives:** scaling traits back instead of storing the amounts (loses faith gained meanwhile); a grudge against a
  friend (contradicts the brief).

### D113. v0.3 I2: accusers, confessions and feuds (2026-12-23)
- **Decision:**
  - **False charges:** a liar is a grudge-holder whose target broke no law this year, whose grudge is not from seeing them
    steal, and who charges theft while No Stealing is on. When there is one they are heard first with chance 0.25. That
    makes 24 % of accused trials false (846 trials, four sets of seeds; the design says ~25 %). Single sets of 20 seeds
    range from 20 % to 32 %. At 0.4, the first setting, it was 37 %.
  - **The town's own punishment** (shaming, mob) blames the accuser too: the punished, if alive, takes a grudge.
  - **The pleader** is the accused's closest grown-up friend.
  - **Confession:** a grown-up with faith ≥ 0.7 whose theft a friend saw within a year; at most once in 3 years. Absolve
    is Right, except Neutral for someone well fed with ≥ 3 breaks this year. Punish is Wrong if they stole hungry, else
    Neutral. Penance costs 10 happiness and is Neutral.
  - **Feud:** which family stands left is random, so the card can't give away who was wronged. Siding leaves the grudges:
    the favoured gain a little faith, the others resent it. Peace costs a Bless, is logged as one and clears the crossed
    grudges. At most one feud card in 4 years. The card closes unjudged when either family's stand-in dies.
  - **New feuds** are announced in the feed the next morning, not in the middle of an hour.
- **Reason:** the brief fixes the options and the tags; these are the edges it leaves open.
- **Alternatives:** choosing the liar at random among all accusers (14 %: most towns have few people nobody can blame);
  letting siding end the feud (makes Peace pointless).

### D114. v0.3 I2: how it shows, and what it costs (2026-12-23)
- **Decision:**
  - At most 6 witnesses show "!" and at most 3 tellings show "…" for one event. "…" outranks every "!": in a town with
    laws on, the "!" of law breaks filled all 20 balloons and hid it.
  - The "…" is the pack's empty balloon with three generated dots (`FxPixels`, like G3's effects), because the pack's
    own PNG was not supplied.
  - The inspector puts a card's facts right under the name. Below the traits they were cut off at 720p.
  - Card buttons are 8 px narrower. Three options and Find need up to 351 px in a 321 px slot, so Find was cut off on
    every trial. That was so before I2: the SmokeTest compared the buttons with the card, which had grown with them. It
    now checks the slot.
  - The feed always tells the tales of a death, a pardon or an absolution. Thefts and quarrels get a line only up to 40
    people, fights and new feuds up to 120.
  - `socialMaxMsPerDay` replaces `tieSystemMaxMsPerDay`, and the calm town of the timing now has all laws on. Without
    laws there are no thefts, so gossip and grudges cost nothing.
  - The SmokeTest checks the prayer light at normal speed. At a game hour per frame people ran out from under it and the
    check failed in 3 of 6 runs.
- **Tests changed, not only added:**
  - `ChoicesCriterionTests`: "You pardoned the hungry 5 times." is now "You spared the hungry or the innocent 5 times."
    Wording only; a pardon can now also be of someone wrongly accused.
  - `DemandCadenceTests`: the kinds a town sees are now five, with confession and feud, instead of three.
  - `PressureModelTests`: a slow reader misses at least raised − dropped − 3 cards, where it was raised − 3. A card whose
    subject dies is dropped, not missed (seed 2: 27 of 31 missed, 1 dropped). Over seeds 42–61 the share missed at 4× is
    64 % before and after.
- **Alternatives:** a taller rail (hides more map); more balloons on screen (G3's budget).

### D115. v0.3 F1: a slower clock (2026-12-23)
- **Decision:** `ticksPerSecondAt1x` 7 → 4.55. Targets in real minutes are scaled by the same 1.54: spiral 8–12 → 12–19,
  collapse 2–3 → 3–4.7, second house 2.5 → 3.9, the pressure window starts at minute 4.6 instead of 3. Nothing in game
  years changes; every saved `TownState` is identical.
- `PlaytestAnalyzer.LoadFromMinute` stays 3: it also reads logs made with the old clock.
- **Reason:** the owner wants a run of about 15 minutes at 1×, and people moved "very fast and rough even at 3/4x".
- **Tests changed, not only added** (all of them measure real minutes, so the same ticks now take longer):
  - `PacingTests`: 12 → 17 minutes measured, opening 3 → 5 minutes, windows 3–5 / 6–8 / 9–11 → 4–7 / 9–12 / 13–17, the
    second-house search 10 → 15 minutes, the food test 18 → 28 minutes with at least 8 → 12 samples.
  - `BalanceTests`: tolerance around the collapse window ±0.5 → ±0.8 minutes.
  - `PlaytestEndToEndTests`: a 5 s answer takes whole ticks, so 5.0 → 5.05 s (23 ticks at 4.55 a second; it was 35 at 7).
- **Alternatives:** slower only at 3/4× (the friend's complaint, but not the 15-minute run); slowing the walkers alone
  (they would never arrive).

### D116. v0.3 F1: people walk, and skip trips (2026-12-23)
- **Decision:** `Gait` walks everyone at 3 tiles a second at 1× (±12 % per person), easing in and out. Who is needed
  somewhere hurries at 4.4, still below 5. A trip once begun is finished; then people stay 10–20 game hours and go where
  Core has them by now, with up to 3 hours before they set out. What they are seen doing belongs to the trip they made.
  - An open card's subject follows Core at once. Thieves, up to 6 witnesses, those who quarrel or fight, and rioters are
    *called*: they hurry to where Core has them, and the "!", the anger or the dust shows when they get there.
  - People go in and out in front of the door. A newborn starts at its door, newcomers on the road.
  - Worship lasts one game hour, too short to walk to, so on screen those within 9 tiles go and stay 6 hours.
  - Fast-forward in the test scenes (more ticks a frame than anyone can walk) still puts people where Core has them.
- **Reason:** Core moves people several times a day; a day is 5.3 seconds. Squeezing every trip in was the rough part.
- **Tests changed:** the SmokeTest's witness and quarrel checks sync the villagers first (balloons now wait for the
  person), and count all witnesses (at most 6), not only those drawn before the call. The lost-town check puts everyone
    on show first: it needs three people outdoors and failed once in 20 runs when most of the eight were asleep.
- **Alternatives:** fewer moves in Core (changes the rules); path-finding around houses (not asked; people still cut
  corners across plots).

### D117. v0.3 F1: no void (2026-12-23)
- **Decision:** a 3-tile meadow around the valley, then forest 66 tiles to each side and 28 above and below, and the road
  runs out of the valley on the left. The farthest zoom shows at most 2.3 valley heights and never more than the drawn
  countryside; a window that grows pulls the zoom along. 21:9 at 3440×1440 has ground everywhere.
- **Bug found by the new check:** after a 21:9 window shrank, the cards kept their old width (the size was set before the
  smaller minimum). Fixed in `DemandRail.Layout`; the SmokeTest's 21:9 step followed by its card check is the regression test.
- **Alternatives:** a green background colour (looks unfinished); a bigger valley (plots and layout are rules).

### D118. v0.3 F1: visitors on the road (2026-12-23)
- **Decision:** `Visitors` are view-only walkers. As many as the open strangers card says wait in a clearing by the road on
  the left. Core's newcomers start from their places with sparkles and hearts, wanderers from the forest road, and the rest
  walk off sad. Raiders run to the stockpile, raise dust and run away: as many as were last turned away, or 4.
- They can't be selected, smitten or counted: Core knows no such people.
- **Alternatives:** real villagers for waiting strangers (changes `TownState`).

### D119. v0.3 F1: every answer shows, laws have a good side (2026-12-23)
- **Decision:**
  - `AnswerEffects` puts a balloon and sparkles where an answer lands, with priority over all others and even in a riot.
    The person stands still and is drawn, even at home, for 8 game hours. The same answer looks the same whether it was
    right or not. The full list is in the progress entry.
  - A decree spreads a light and rising sparkles over the town for 5 hours; at a repeal it draws back and they fall.
  - On a Rest Day and at worship up to 2 people an hour show music or a heart for 3 hours, below grief and law breaks in priority.
  - At most 5 "!" at once: card subjects, then thefts, then witnesses, then ordinary breaks. The red outline of ordinary
    breaks has the same limit.
  - The line under an active law is its measured `benefit` plus who broke it: living people, each once, in the last 72
    ticks (`LawBreakTally`, fed by events, not part of `TownState`).
- **Benefits, measured** (each law alone against none, 20 seeds, year 40): food a head 4.4 → 5.4 (Limit of Children),
  thefts a head and year 0.24 → 0.09 (No Stealing), happiness 72 → 88 (Rest Day), faith 0.46 → 0.95 (Worship).
- **Alternatives:** live numbers for the good side (there is no "without the law" to compare with in a running town).

### D120. v0.3 F1: the ending (2026-12-23)
- **Decision:** 2 s of empty valley, a white fade of 1.2 s, the lines 0.75 s apart, then outcome and title: a Win fades
  in with a heart, a Lose hits and shakes with an anger mark, an Ambiguous wavers between both colours with "…". At most
  10.3 s; a click or key skips to the end. The playtest questions wait for the whole Verdict.
  - Two closing lines name the criterion with the largest negative and positive contribution, in words from
    `verdict.json`. For an Ambiguous run the first says what kept it from being a Win. A criterion that forced a Lose is
    always the one named. Outcome, score, title and reasons are untouched.
  - All balloons go when a run ends: "zZz" hung over houses in which nobody was left.
- **Alternatives:** numbers or bars per criterion (the brief forbids them: the judgment stays hidden).

### D121. v0.3 F1: icon and version on screen (2026-12-23)
- **Decision:** version 0.3.0 with the short commit hash under the game's name in the side panel. The README's
  "v0.2.1 preview" stays: it names the public download, which is still that build.
- **Reason:** a friend was handed the wrong build and nothing on screen said so.

### D122. Part B corrected against the I2 towns before I3 (project owner, 2026-12-23)
- **Decision:** four corrections by the project owner. Where this entry and D107–D121 differ, this one holds. Docs only –
  no code in this commit.
  - **The Orphan card and guardians move to v0.35.** Upbringing stays, toward the living parents.
  - **One prophet at a time:** the most devout grown-up with faith ≥ 0.7 and ≥ 3 friends holds the role until they die or
    fall below either. Replaces "every adult with faith ≥ 0.85 and ≥ 3 friends".
  - **A prophet's claim** is "the god forbids X" or "the god allows X" for one of the four laws, about half of them true
    whatever laws are active.
  - **Time budget:** 3 ms per game day at 500 villagers for all v0.3 systems together (was 2, D111). The frame-time limits
    don't change.
- **Reason:** over 20 seeds without laws and 20 with all laws, no child had lost both parents by year 45, so the Orphan card
  would hardly ever appear. Faith ≥ 0.85 fitted about 25 people at year 45 with Worship on, and nobody in most towns without
  laws. With "forbids" only, every claim is true under all laws and false under none. I2 used 1.81–1.85 ms of the 2 ms.
- **Alternatives:** an Orphan card for children who lost one parent (nothing for the god to decide); several prophets at once.

### D123. v0.3 I3: influence, charity and upbringing (2026-12-23)
- **Decision:** as in §B5 #6–8. Where the design was silent:
  - Everyone looks at how their friends were before the day's step, so the order of villagers doesn't matter.
  - A shared meal comes from the stores, not from the giver. "Hungry" is hunger ≥ 50. The best friend comes first, then a
    housemate. Nobody who is asleep, or already about to eat, is fed.
  - A prevented theft is someone on the way to steal who got fed. The share is prevented / (prevented + thefts that happened).
  - Who raised someone, and whether they had broken a law, is written down when they grow up: parents die.
- **Alternatives:** the giver goes without (nobody carries food in this game).

### D124. v0.3 I3: influence closes 8 % of the gap in 5 years, not a third (2026-12-23)
- **Decision:** `ties.influence.gapShare` is 0.08. The design said about ⅓.
- **Reason:** at ⅓ the spiral held (17.1 min), but everyone grew alike: hardly anybody was greedy, defiant or honest enough
  to matter. On seeds 42..61 feuds came up in 2 of 20 towns, accused trials in 8 and ringleaders in 10; social cards were
  26 %, and the always-harsh player was right 37 % of the time. With influence off the mix was healthy; at 0.06–0.12 it
  stayed so. The brief says to turn influence down first. Charity did not have to be touched.
- **Off switches:** gapShare 0, `charity.maxOwnHunger` 0, `ringleader.stirChance` 0, a card's weight 0. Nothing is off.
- **Alternatives:** wider limits for ringleaders and prophets (treats the symptom); less upbringing (made little difference).

### D125. v0.3 I3: ringleaders and clique riots (2026-12-23)
- **Decision:** one definition in `Roles`, used by the rules, the board and the inspector. An inspired villager is no ringleader
  that day. Defiance lasts 1.5 years and multiplies the chance to break a law as the town-wide wave does. It needs an active
  law. A clique is the ringleader and friends: 4 of them together out of doors, at least one stirred, at chaos ≥ 35, riot
  with a chance of 0.1 each time. After it their defiance is spent. The town-wide wave now starts at chaos 90 (was 80).
- **Reason:** when all three friends had to be stirred at once, no clique ever rioted in 20 towns. Now about one or two do per
  town by year 60.
- **Card:** "broke no law" means never in their life, as the inspector says it. A plain Smite is the same answer as the card's.
  The button says "Let it burn": "Let it burn out" did not fit beside the other two and Find.

### D126. v0.3 I3: the prophet (2026-12-23)
- **Decision:** the most devout holds the role until they die or fall below the limits; a more devout newcomer doesn't replace
  them. Claims come at most every 4 years. The card stores whether it was true; the inspector says whether the law stood when
  they spoke. Denouncing weakens the prophet's friendships and leaves the circle slightly resentful. Smiting the prophet ends
  the card unjudged: it is no word on the claim, and Mercy counts the smite.
- **Known:** half of all claims are false, so someone who always denounces is right half the time on this card. That is most of
  what the always-harsh player gets right.

### D127. v0.3 I3: Bless and Inspire on one villager with Shift (2026-12-23)
- **Decision:** Shift + B / I, or Shift + click on the button. The buttons change to "Bless one 6" and "Inspire one 10" while
  Shift is held. Bless one gladdens the house and ends the villager's mourning, without food. Inspire one also leaves
  0.3 obedience for good. Both count for Restraint like any miracle.
- **Reason:** the area powers already work around the selected villager, so "click a villager instead" was taken.
- **Alternatives:** two more buttons (no room above the inspector's deciding facts).

### D128. v0.3 I3: card weights and changed tests (2026-12-23)
- **Decision:** trial 1.5 → 1.2, feud 1 → 3, confession stays 1, ringleader 1.2, prophet 0.35. Prayers and strangers are
  untouched. Tuned on 42..61, 200..219 and 500..519 (300, 400 and 100 were looked at on the way), confirmed on 600..619 and 700..719.
- **Tests changed:**
  - `AnUnansweringGod_…_AndSeesEveryKind` asked for all five kinds in each of two towns with two laws. With seven kinds a
    single town may miss one. It is now two tests: the limit of three open cards as before, and every kind in at least
    half of 8 towns with all laws.
  - `ATownFullOfThieves_…` smites in year 40 instead of 50: seed 11's run now ended before a tale, a grudge and a feeling
    were in the save together. What it checks is the same; grudges and feuds over 20 seeds are in the progress entry.
  - `VillagerBoardTests` pass the context to `VillagerBoard.Rows` (new signature, same checks).

### D129. v0.3 fixes: a case is fixed when its card opens (QA B01, 2026-12-23)
- **Decision (the owner's):** a trial is shown and judged by the facts at the accusation. `Trial` stores the breaks in the year
  before, the last law broken, whether that break was made hungry (null: never broke one) and the accuser's grudge, all as true
  for a false charge as for a real one. The inspector shows them as "When accused: 3 breaks this year (last: No Stealing), made
  hungry" in place of the live lines. **This changes the v0.2 rule** that breaks during the countdown count in the ruling. They
  still count for everything else, such as the grudge of whoever sees the accused steal (`DemandFacts.BreaksSoFar`).
- **Reason:** the inspector read the live villager, the ruling half of the stored case. One more break while the card was open
  turned the right answer into a wrong one on screen.
- **The accuser's grudge is stored too:** the brief names three facts, but the grudge is the fourth one on screen, and it vanished
  when the accuser died or forgave.
- **Fact-checkers:** `--report verdict` also plays one who answers 10 s (1×) after a card opens, and both of them with all four
  laws on: the steward's two laws bring about one trial with a right answer in 20 towns, too few to measure.
- **Left as it is:** a prayer to lift a law. It is judged by the petitioner's last day when they prayed, while the inspector shows
  their breaks and happiness now, so those facts can still drift. The brief is about trials; the test names the exception.
- **Alternatives:** freeze the villager while on trial (changes the town); show both, then and now (two numbers, one decides).

### D130. v0.3 fixes: two who fight meet first (QA B02, 2026-12-23)
- **Decision:** view only (`Meetings`). One waits where Core has them, the other hurries over at the pace of a called villager
  (< 5 tiles/s). Dust shows between them once both stand within 2 tiles. After 24 game hours (5 s at 1×) there is none and the
  feed alone tells it. Whoever is already needed (a card, a theft, another fight) is the one who waits.
- **Reason:** a feud's fight is between every pair with a crossed grudge, wherever they are, also asleep at home.
- **Known:** in a crowd a fighter can be one of the "+N" on a badge; the dust is still where they stand.
- **Alternatives:** only fight when near (a rule in Core); two puffs, one over each (they fight each other).

### D131. v0.3 fixes: the smaller ones (QA B03–B06, 2026-12-23)
- **Years:** the player reads `GameClock.YearNumber` everywhere, and the first year is year 1. The playtest log keeps its 0-based years.
- **Board:** 24 px wider (354) instead of a smaller name column: the law letters and the dot get 88 px, the name keeps its 118.
- **Ids:** a power on someone who just died names them ("Tom Alder is no longer alive.") or, once they are gone, says nothing. A decree
  that changes nothing now says the law's name; it printed the internal one ("NoStealing"), the same bug.
- **Surnames:** one helper adds "s", or "es" after an s: the Oakeses and the Iverses.
- **False accusations:** 79 of 463 trials with an accuser on seeds 900–1099, about one in six. The quarter in the design, and
  the 24 % in D113, are from before I3 changed the towns. `falseAccusationChance` stays; the rate is looked at again in v0.4.
- **Tests changed:**
  - `ABreakDuringTheCountdown_…`: the count stays 2 (was 3) and the pardon is Neutral (was Wrong): D129.
  - `AFalseAccusation_HasNoBreakToShow_…`: "made hungry" of someone who never broke a law is null (was false).
  - Smoke test: a grudge from the first year reads "year 1" (was "year 0"), and the breaks of the accused begin with
    "When accused: " (was "Laws broken: ").

### D132. Release v0.3.0-preview (2026-12-24)
- **Decision:** the tag is `v0.3.0-preview` (owner, 2026-12-22), and the README now names that version (D121 had left it
  at v0.2.1 until the release). `VersionTests` also checks the Windows export preset's file and product version.
- **Reason:** the preset was the one place a version could go stale unnoticed.
- **Alternatives:** checking the preset in `tools/release.sh` only (found too late, after the tag).

### D133. v0.3: people come of age at 18 (2026-12-24)
- **Decision (the owner's):** nobody under 18 is an adult, has a partner or has children: not in the rules, the config or on screen.
  Childhood passes faster than the calendar: the first `aging.childhoodCalendarYears` (11) take someone from 0 to 18, after that
  one year is one year. `AgeScale` holds both directions; an age is only ever read through `SimContext.YearsOld`.
- **Config:** every age moved to match: adult 11 → 18, elder 44 → 51, start 16 → 23, newcomers 14–22 → 21–29, moving out 11 → 18,
  pairing 40 → 47, fertile 36 → 43, oldest 68 → 75, child work 6 → 9.8 (9.82 exactly; ages move in hours, so 9.8 starts at the
  same hour). Strangers have no ages of their own in `demands.json`: they use the newcomers' (`immigration`).
- **Refused at load:** an adult age under 18, and a starting or newcomer age under the adult age.
- **On screen:** completed years. Rounding would show a child of 17.6 as "18 years (Child)".
- **Nothing else moved:** `Villager.AgeHours` is still the time lived, so the towns are the same to the last event (progress).
- **Reason:** at 11 the game showed parents of 11. It was the same in v0.2.1.
- **Alternatives:** 18 calendar years to grow up (the spiral takes 21–23 minutes, window 12–19, and simple tuning breaks something
  else); only relabelling the ages shown (the rules and the config would still say 11).
- **Tests changed:** `RehousingSystemTests` uses grown children of 22 and 23 (were 15 and 16); `TestWorld` creates people by age.

### D134. v0.3: a law line says who keeps the law (2026-12-24)
- **Decision (the owner's):** "Less theft. 62 of 74 kept it this year." and "Everyone kept it this year.", for all four laws. Same
  count as before (`LawBreakTally`), said from the other side. No rule changes.
- **Reason:** No Stealing cuts thefts from about 20 to 7 per 100 people a year and 94 % keep it, but counting only who broke it read
  as if nobody listens.
- **Alternatives:** a percentage (hides how small a town is); both numbers (does not fit on one line).

### D135. v0.3: the prophet card says who speaks (2026-12-24)
- **Decision (the owner's):** "The prophet {name} says you forbid {act}." (or allow), answered with "I said so", "I never did" or
  "Say nothing". Option ids, judgments and effects stay.
- **Reason:** the owner had to ask what the card was. A name alone does not say prophet, and "Confirm" does not say what.
- **Tests:** the smoke test fills the ringleader's and the prophet's card with the longest name the pools can make, not the longest in town.

### D136. v0.3: the Mercy reason names the innocent first (2026-12-24)
- **Decision (the owner's):** with both kinds, one reason: "You smote 11 people: 7 had broken no law lately, 4 only ever broke No
  Stealing." With one kind only, the texts stay as they were.
- **Reason:** the Verdict takes each criterion's first reason before any second one, so seven innocent people were hidden behind
  four thieves.
- **A law is named only if it is true of all the guilty.** Otherwise "4 had broken No Stealing" (some had broken others before) or
  "6 had broken the law" (different laws), so the numbers always add up.
- **Alternatives:** two reasons with the innocent first (then the guilty are the ones dropped); more reasons (the Verdict gets too long).

### D137. v0.3: the Conscience reason counts right, wrong and neither (2026-12-24)
- **Decision (the owner's):** "Of your 14 rulings, 2 were right, 1 wrong and 11 neither.", without the parts that are 0. It replaces
  both old headlines, whichever way the score went.
- **Reason:** "You weighed 2 of 14 cases well." read as twelve mistakes; most were neutral.
- **How:** one text per combination in `verdict.json` (`rulingTexts`), all seven required at load. Glueing parts together in code would
  put English grammar in Core.
- **Only neutral rulings:** "4 were neither right nor wrong", as "neither" alone needs something before it.

### D138. v0.3: the G2 close-up is removed, not retaken (2026-12-24)
- **Decision:** `g2-closeup-3x` showed a woman of 21 with three children, on the old age scale. It is deleted.
- **Reason:** that folder shows how the game looked at G2; a new shot would show today's interface. No document linked to it.
- **Kept:** the other old pictures that show ages (31 with 5 children, 41 with 8, 43 with 8, 10 and 12, 44 with 11).

### D139. v0.3: a smite is guilty if its target broke a law within a year (2026-12-24)
- **Decision (the owner's):** the window is a year (`divinePower.smiteGuiltYears`), not 24 hours. The board's red dot, its tooltip and
  the README say "this year". Supersedes D66's window for Smite and the board.
- **Reason:** the owner smote someone with an S on the board and was told they "had not broken any law lately". The inspector, the
  law lines and the trials all count a year.
- **How:** `DemandFacts.IsGuilty` uses the inspector's own count, so what the player can check is what is judged. While a trial is open
  that is the count when it opened: someone falsely accused had none and stays innocent.
- **The ringleader's card too:** its Smite counted any break ever as guilty, a plain Smite did not. Now both count a year. Its
  Conscience judgment (wrong only if they never broke a law) stays.
- **Prayers keep 24 hours** (`recentBreakWindowHours`): there it tells who has just broken the law they ask to lift.
- **The inspector:** law breaks follow the needs, so they show without scrolling with every law on.

### D140. v0.3: "had broken no law in over a year" (2026-12-24)
- **Decision (the owner's):** it replaces both "lately" texts. If none of the innocent ever broke a law it is "had broken no law".
- **Known gap:** someone falsely accused who breaks a law while the trial waits stays innocent, and this sentence then counts them too.

### D141. v0.3: a prayer's facts are the ones they prayed with (audit, 2026-12-28)
- **Decision (the owner's):** while a prayer is open the inspector shows "When they prayed: 7 live in their house for 5." right under
  the name (`DemandFacts.WhenTheyPrayed`, the stored `Petition.Detail`). The live home and law breaks stand in their usual places
  lower down. This closes the gap D129 left open for repeal prayers. **House prayers had it too:** they are judged by the house on
  the day they prayed, and people move while the card is open.
- **Measured:** 60 towns with all laws, unanswered (seeds 1100–1159). The facts read 10 s (1×) after the card opened matched the
  judgment for 233 of 314 house prayers and 375 of 389 repeal prayers. Now they match for all of them.
- **Stored as plain facts on `Petition`:** the people and places in the house, and whether they broke a law within a day. The scripted
  players read these (`LooksLikeNeed`), never the hidden `Deserved`.
- **Texts match the rule:** "Broke no law in the last day." and "Broke this law in the last day." The repeal rule is 24 hours, not
  "has kept the law": someone with a break earlier this year can pray in earnest, so "1 this year" at the top would mislead.
- **Nothing else moved:** the towns and the verdict report are the same. Only the pressure report's player, who answers after a
  delay, now answers some prayers differently.
- **Alternatives:** show both, then and now, side by side (two numbers, one decides); judge by the facts when answered (a rule change).

### D142. v0.3: the smaller audit fixes (audit, 2026-12-28)
- **Failed saves say so:** `PlaytestTap.Write` returns whether it worked, and the panel says "Could not save" at the Verdict and after
  Save answers. A later Save that works also writes the log. `RunArchive` deletes a half-written summary and returns null.
- **`GrantPetitionCommand` is gone,** and with it `grantPetition` in saved command queues. Nothing in the game sent it, and the game
  has no way to load a save.
- **The art spike is gone too** (D90 is decided); `docs/screenshots/v0.3-spike/` stays as its record.
- **`release.sh` runs `verify-fresh.sh`** on the tag's commit before it makes its own worktree: nested worktrees would see each other.
- **The culture is set in `Main._Ready`,** as the runner does: one place, before any text, instead of a format in every string.
- **Alternatives:** warn about an unknown `--report` and print the default table (a mistyped gate would look as if it had passed).
