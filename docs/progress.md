# Progress

| Milestone | Status |
| --- | --- |
| M1 – Scaffold | ✅ done |
| M2 – Core simulation | ✅ done |
| M3 – Laws, chaos & divine powers | ✅ done |
| M4 – Judgment | ✅ done |
| M5 – Godot presentation | ✅ done |
| M6 – Balance & polish | ✅ done (re-tuned for the calm 1x pass) |
| v0.2 Phase 0 – demand queue | ✅ done |
| v0.2 Phase 1a – pressure | ✅ built, awaiting playtest |
| v0.2 Phase 1b – the loop | not started (after the 1a playtest) |
| v0.3 G0 – art spike | ✅ done (D90: Tiny family) |
| v0.3 G1 – the world in pixel art | ✅ done (D91) |
| v0.3 G2 – the people in pixel art | ✅ done (D92) |
| v0.3 G3 – effects and emotes | ✅ done (D93) |
| v0.3 G4 – the UI in pixel art | ✅ done (D94) |
| v0.3 I1 – ties you can see | ✅ done (D109, D110) |
| v0.3 I2 – the god's acts ripple | ✅ done (D111–D114) |
| v0.3 F1 – the feel pass | ✅ built (D115–D121), awaiting playtest |
| v0.3 I3 – the town shapes itself | ✅ done (D122–D128) |
| v0.3 – QA fixes (B01–B06, N01, N02) | ✅ done (D129–D131) |
| v0.3 – ages, law lines, the prophet card | ✅ done (D133–D135) |
| v0.3 – what the Verdict says of smiting and rulings | ✅ done (D136–D138) |
| v0.3 – a smite's guilt counts a year | ✅ done (D139, D140) |
| v0.2.1-preview – QA fixes (B01–B11) | ✅ done (D97–D106), released 2026-12-13 |
| v0.3.0-preview – release | ✅ released 2026-12-24 (D132) |
| v0.3 – audit fixes | ✅ done (D141, D142), in v0.3.1-preview |
| v0.3.1-preview – release | prepared (the audit fixes, balance unchanged), waits for the owner's OK |

## M1 – Scaffold
- Solution + projects: `Spg.Core` (net8.0), `Spg.Core.Tests` (xUnit), `Spg.SimRunner` (console), Godot project
  (`Godot.NET.Sdk/4.7.2`) referencing Core via `ProjectReference`.
- `.gitignore`, `Directory.Build.props` (warnings as errors), `AGENTS.md` / `CLAUDE.md`, `tools/verify.sh`.
- Godot: `Scenes/Main.tscn` placeholder and `Tests/SmokeTest.tscn` (loads main scene, prints `SMOKE TEST PASSED`).
- Verified headless: build, test (1 test), Godot import, Godot csproj build, smoke test – all green, 0 warnings.

## M2 – Core simulation
- Deterministic `SeededRandom` (SplitMix64), `EventBus`, `GameClock`, JSON config (`balance.json`, `names.json`,
  strict: unknown/missing keys fail), `TownState` (+ JSON round-trip), `Simulation` facade with command queue.
- Systems: Needs, Aging, Decision (utility AI), Activity, FoodSpoilage, Housing (pairing, wanderers, moving),
  Reproduction, Death (old age, starvation, pending deaths), Stats.
- `tools/Spg.SimRunner` prints a yearly table. Growth target (pass 100 within 40 years) verified on many seeds;
  typical 40-year population is 150–330.
- 58 tests (systems, determinism over 5,000 ticks, growth, serialization, docs-on-every-public-type, no Godot ref).

### SimRunner sample (`--seed 42 --years 40`)
```
STOP PLAYING GOD! SimRunner v0.1.0 | seed 42 | years 40 | laws none
Year |  Pop | Kids | Adlt | Eldr | Hous | Food   | Hunger | Happy | Births | Deaths | Broken | Chaos
   1 |    4 |    2 |    2 |    0 |    1 |     92 |   12.8 |  74.1 |      2 |      0 |      0 |     0
   2 |    5 |    3 |    2 |    0 |    1 |     94 |   40.4 |  69.8 |      1 |      0 |      0 |     0
   3 |    6 |    4 |    2 |    0 |    2 |     97 |   25.2 |  74.4 |      1 |      0 |      0 |     0
   4 |    7 |    5 |    2 |    0 |    2 |     92 |   23.3 |  74.5 |      1 |      0 |      0 |     0
   5 |    8 |    6 |    2 |    0 |    2 |     81 |   27.4 |  74.3 |      1 |      0 |      0 |     0
   6 |   10 |    8 |    2 |    0 |    3 |     44 |   24.2 |  74.6 |      2 |      0 |      0 |     0
   7 |   10 |    8 |    2 |    0 |    3 |     24 |   32.0 |  74.0 |      0 |      0 |      0 |     0
   8 |   10 |    8 |    2 |    0 |    3 |      7 |   22.6 |  75.1 |      0 |      0 |      0 |     0
   9 |   10 |    8 |    2 |    0 |    3 |     13 |   23.3 |  73.5 |      0 |      0 |      0 |     0
  10 |   10 |    8 |    2 |    0 |    3 |     53 |   34.3 |  72.5 |      0 |      0 |      0 |     0
  11 |   11 |    9 |    2 |    0 |    3 |    104 |   33.7 |  72.4 |      1 |      0 |      0 |     0
  12 |   13 |   11 |    2 |    0 |    3 |    153 |   25.8 |  71.1 |      2 |      0 |      0 |     0
  13 |   14 |   12 |    2 |    0 |    4 |    187 |   27.0 |  72.7 |      1 |      0 |      0 |     0
  14 |   15 |   13 |    2 |    0 |    4 |    250 |   29.3 |  72.3 |      1 |      0 |      0 |     0
  15 |   16 |   14 |    2 |    0 |    4 |    315 |   29.3 |  72.5 |      1 |      0 |      0 |     0
  16 |   18 |   13 |    5 |    0 |    5 |    358 |   33.6 |  71.4 |      1 |      0 |      0 |     0
  17 |   22 |   15 |    7 |    0 |    6 |    443 |   27.0 |  72.2 |      3 |      0 |      0 |     0
  18 |   27 |   17 |   10 |    0 |    7 |    519 |   30.1 |  72.8 |      3 |      0 |      0 |     0
  19 |   33 |   22 |   11 |    0 |    9 |    593 |   26.1 |  73.0 |      6 |      0 |      0 |     0
  20 |   43 |   29 |   14 |    0 |   11 |    666 |   26.7 |  72.7 |      8 |      0 |      0 |     0
  21 |   51 |   35 |   16 |    0 |   13 |    731 |   30.4 |  73.4 |      8 |      0 |      0 |     0
  22 |   59 |   43 |   16 |    0 |   15 |    758 |   29.6 |  73.5 |      8 |      0 |      0 |     0
  23 |   65 |   49 |   16 |    0 |   16 |    763 |   26.7 |  73.9 |      6 |      0 |      0 |     0
  24 |   74 |   58 |   16 |    0 |   19 |    692 |   24.7 |  73.8 |      9 |      0 |      0 |     0
  25 |   81 |   65 |   16 |    0 |   20 |    643 |   26.2 |  73.9 |      7 |      0 |      0 |     0
  26 |   89 |   72 |   17 |    0 |   23 |    596 |   29.0 |  73.8 |      8 |      0 |      0 |     0
  27 |   98 |   79 |   19 |    0 |   25 |    620 |   28.8 |  74.1 |      9 |      0 |      0 |     0
  28 |  105 |   85 |   20 |    0 |   26 |    740 |   27.6 |  73.7 |      7 |      0 |      0 |     0
  29 |  111 |   90 |   21 |    0 |   28 |    981 |   27.0 |  73.2 |      6 |      0 |      0 |     0
  30 |  118 |   96 |   22 |    0 |   30 |   1311 |   27.8 |  72.7 |      7 |      0 |      0 |     0
  31 |  126 |  103 |   23 |    0 |   32 |   1665 |   28.7 |  72.7 |      8 |      0 |      0 |     0
  32 |  133 |  107 |   26 |    0 |   33 |   2087 |   27.8 |  72.6 |      7 |      0 |      0 |     0
  33 |  141 |  112 |   29 |    0 |   36 |   2526 |   28.6 |  72.4 |      8 |      0 |      0 |     0
  34 |  151 |  116 |   35 |    0 |   38 |   3045 |   29.5 |  72.2 |     10 |      0 |      0 |     0
  35 |  168 |  125 |   41 |    2 |   42 |   3587 |   27.9 |  72.1 |     17 |      0 |      0 |     0
  36 |  189 |  138 |   49 |    2 |   47 |   4075 |   26.9 |  72.5 |     21 |      0 |      0 |     0
  37 |  215 |  156 |   57 |    2 |   53 |   4511 |   28.8 |  72.6 |     26 |      0 |      0 |     0
  38 |  249 |  184 |   63 |    2 |   61 |   4818 |   26.0 |  72.9 |     34 |      0 |      0 |     0
  39 |  286 |  212 |   72 |    2 |   71 |   5003 |   28.4 |  73.0 |     37 |      0 |      0 |     0
  40 |  331 |  250 |   79 |    2 |   82 |   5046 |   27.6 |  73.4 |     45 |      0 |      0 |     0

Final population 331, peak 331, births 323, deaths 0, houses built 81, couples 39
Deaths by cause: 
Simulated 11520 ticks in 1.5s
```

## M3 – Laws, chaos & divine powers
- Four laws as `ILawRule`s + `LawComplianceSystem` (between Decision and Activity), `BreakChanceModel`.
- `ChaosSystem` (target from crowding/hunger/law breaks/unhappiness, thresholds, TownLost) and `ChaosEventSystem`
  (riots, fires, mass defiance). `DivinePowerSystem` (faith-based regen).
- Commands: `SetLawCommand`, `BlessCommand`, `SmiteCommand`, `InspireCommand`, `ResetCommand`.
- SimRunner `--laws none|all|RestDay,Worship`; table now shows laws broken and chaos.
- 91 tests (adds per-law compliance, "more laws → more breaks" over 5 seeds, chaos thresholds, chaos events,
  power economy, every command, Reset → population 0 + `RunEnded` once, determinism with commands).

### SimRunner sample (`--seed 42 --years 50 --laws all`)
```
STOP PLAYING GOD! SimRunner v0.1.0 | seed 42 | years 50 | laws all
Year |  Pop | Kids | Adlt | Eldr | Hous | Food   | Hunger | Happy | Births | Deaths | Broken | Chaos
   1 |    3 |    1 |    2 |    0 |    1 |     87 |   21.7 |  73.6 |      1 |      0 |      7 |     1
   2 |    5 |    3 |    2 |    0 |    1 |     81 |   26.9 |  72.4 |      2 |      0 |     11 |    14
   3 |    6 |    4 |    2 |    0 |    2 |     44 |   24.6 |  82.5 |      1 |      0 |     13 |     2
   4 |    6 |    4 |    2 |    0 |    2 |     42 |   26.1 |  78.0 |      0 |      0 |     20 |     3
   5 |    6 |    4 |    2 |    0 |    2 |     35 |   30.7 |  78.5 |      0 |      0 |     15 |     2
   6 |    6 |    4 |    2 |    0 |    2 |     27 |   26.5 |  78.8 |      0 |      0 |     12 |     2
   7 |    6 |    4 |    2 |    0 |    2 |     22 |   31.5 |  92.2 |      0 |      0 |     14 |     2
   8 |    6 |    4 |    2 |    0 |    2 |     20 |   30.4 |  78.2 |      0 |      0 |     16 |     3
   9 |    6 |    4 |    2 |    0 |    2 |     24 |   30.8 |  77.5 |      0 |      0 |     10 |     1
  10 |    6 |    4 |    2 |    0 |    2 |     51 |   25.5 |  77.0 |      0 |      0 |     15 |     2
  11 |    7 |    5 |    2 |    0 |    2 |    109 |   33.1 |  75.9 |      1 |      0 |     22 |     3
  12 |    8 |    6 |    2 |    0 |    2 |    150 |   34.3 |  76.1 |      1 |      0 |     18 |     2
  13 |    8 |    6 |    2 |    0 |    2 |    168 |   29.9 |  76.5 |      0 |      0 |     19 |     3
  14 |    9 |    7 |    2 |    0 |    2 |    176 |   25.0 |  95.7 |      1 |      0 |     23 |     9
  15 |   10 |    8 |    2 |    0 |    3 |    156 |   27.3 |  77.0 |      1 |      0 |     23 |     3
  16 |   13 |    9 |    4 |    0 |    3 |    159 |   31.4 |  76.2 |      2 |      0 |     27 |     6
  17 |   15 |    8 |    7 |    0 |    4 |    157 |   30.4 |  80.1 |      1 |      0 |     39 |     7
  18 |   21 |   12 |    9 |    0 |    5 |    172 |   24.1 |  76.6 |      5 |      0 |     44 |     9
  19 |   24 |   14 |   10 |    0 |    6 |    194 |   25.3 |  77.3 |      2 |      0 |     51 |    10
  20 |   28 |   18 |   10 |    0 |    7 |    190 |   27.6 |  77.5 |      4 |      0 |     56 |    10
  21 |   32 |   22 |   10 |    0 |    8 |    155 |   27.8 |  93.1 |      4 |      0 |     80 |    16
  22 |   35 |   25 |   10 |    0 |    9 |    136 |   25.5 |  77.4 |      3 |      0 |     72 |    12
  23 |   35 |   25 |   10 |    0 |    9 |    136 |   25.6 |  78.0 |      0 |      0 |     61 |    12
  24 |   39 |   29 |   10 |    0 |    9 |    129 |   29.2 |  81.4 |      4 |      0 |     76 |    16
  25 |   41 |   31 |   10 |    0 |   10 |    173 |   25.9 |  77.9 |      2 |      0 |     61 |    13
  26 |   43 |   32 |   11 |    0 |   11 |    187 |   27.9 |  77.4 |      2 |      0 |     77 |    13
  27 |   43 |   31 |   12 |    0 |   11 |    278 |   27.8 |  77.1 |      0 |      0 |    104 |    19
  28 |   44 |   32 |   12 |    0 |   11 |    433 |   31.7 |  91.5 |      1 |      0 |    102 |    20
  29 |   45 |   32 |   13 |    0 |   12 |    615 |   26.4 |  76.7 |      1 |      0 |     88 |    15
  30 |   48 |   34 |   14 |    0 |   12 |    778 |   29.2 |  76.4 |      3 |      0 |    105 |    18
  31 |   48 |   32 |   16 |    0 |   12 |    956 |   26.0 |  78.4 |      0 |      0 |    101 |    21
  32 |   49 |   32 |   17 |    0 |   12 |   1186 |   29.7 |  75.8 |      1 |      0 |    101 |    21
  33 |   51 |   29 |   22 |    0 |   13 |   1342 |   31.2 |  76.2 |      2 |      0 |    106 |    18
  34 |   58 |   34 |   24 |    0 |   14 |   1497 |   29.6 |  75.8 |      7 |      0 |    118 |    21
  35 |   66 |   38 |   26 |    2 |   16 |   1599 |   25.5 |  92.1 |      8 |      0 |    133 |    27
  36 |   74 |   43 |   30 |    1 |   18 |   1673 |   24.2 |  76.6 |      9 |      1 |    133 |    22
  37 |   82 |   48 |   33 |    1 |   20 |   1644 |   25.6 |  77.0 |      8 |      0 |    160 |    30
  38 |   93 |   59 |   33 |    1 |   22 |   1558 |   27.7 |  80.1 |     11 |      0 |    176 |    33
  39 |  102 |   64 |   37 |    1 |   24 |   1556 |   27.1 |  76.8 |      9 |      0 |    202 |    39
  40 |  111 |   71 |   39 |    1 |   26 |   1406 |   28.3 |  76.9 |      9 |      0 |    239 |    42
  41 |  120 |   78 |   41 |    1 |   28 |   1278 |   27.1 |  77.0 |      9 |      0 |    246 |    44
  42 |  130 |   88 |   41 |    1 |   30 |   1166 |   28.2 |  93.3 |     10 |      0 |    266 |    55
  43 |  133 |   90 |   42 |    1 |   32 |   1280 |   27.0 |  77.0 |      3 |      0 |    262 |    50
  44 |  143 |   99 |   43 |    1 |   35 |   1374 |   30.5 |  76.7 |     10 |      0 |    296 |    51
  45 |  152 |  105 |   46 |    1 |   37 |   1522 |   27.5 |  80.1 |      9 |      0 |    289 |    48
  46 |  161 |  115 |   43 |    3 |   39 |   1707 |   28.7 |  76.7 |     10 |      1 |    300 |    52
  47 |  166 |  119 |   44 |    3 |   41 |   1569 |   27.9 |  76.7 |      5 |      0 |    316 |    55
  48 |  176 |  127 |   46 |    3 |   43 |   1761 |   29.0 |  76.6 |     10 |      0 |    382 |    66
  49 |  183 |  128 |   53 |    2 |   44 |   1988 |   27.3 |  93.8 |      8 |      1 |    365 |    62
  50 |  195 |  135 |   57 |    3 |   47 |   2208 |   28.0 |  76.1 |     15 |      3 |    371 |    64

Final population 195, peak 195, births 195, deaths 6, houses built 46, couples 29
Deaths by cause: OldAge=2, Riot=4
Simulated 14400 ticks in 1.4s
```
Untouched (`--laws none`) the same seed reaches ~560 people and chaos ~56 by year 50; with all laws chaos
reaches 100 around year 50 with ~200 people. Spiral timing is tuned in M6.

## M4 – Judgment
- `Spg.Core.Judgment`: `ActionLog`, `ActionRecord`, `IRunRecord`, `IVerdictCriterion`, five criteria (Restraint,
  Mercy, Fairness, Wellbeing, Reset timing), `VerdictEvaluator`, `Verdict`; tuning + texts in `verdict.json`.
- `Spg.Core.Runs`: `RunJudge` (event → log adapter, metrics, verdict on `RunEnded`), `RunSummary`.
- SimRunner `--strategy none|smite|meddle` scripts a god and prints the Verdict at the end (`--no-reset` to skip).
- 116 tests, including the two required surprises on real simulated runs: a chaotic town left alone (chaos ≥ 75)
  **wins**; a tidy town (peak chaos < 40) ruled by smiting **loses**. Also: judgment isolation (reflection),
  each criterion's edge cases, title/reason selection, Reset/extinction → exactly one verdict, `RunSummary` JSON.

### Verdict samples (`--seed 42 --years 45 --strategy …`)
```
### --strategy none
VERDICT: Win – "The Benevolent Absent God" (hidden score 0.53)
  - You never raised your hand against them.
  - You intervened 0 times in 45 years – the town mostly ran itself.
  - Your people were mostly content (average happiness 71/100).
  - You wiped out a town that was still at peace (chaos 49).
  - You never gave them a single law.
  criteria: restraint=1.00x1, mercy=1.00x1.5, fairness=0.00x0.8, wellbeing=0.46x1, timing=-0.17x1
### --strategy smite
VERDICT: Lose – "The Tyrant of the Valley" (hidden score -0.26)
  - 45 of the 45 people you smote had not broken any law lately.
  - You wiped out a town that was still at peace (chaos 0).
  - You intervened 45 times in 45 years – the town mostly ran itself.
  - Your people were mostly content (average happiness 70/100).
  - You never gave them a single law.
  criteria: restraint=0.67x1, mercy=-1.00x1.5, fairness=0.00x0.8, wellbeing=0.45x1, timing=-1.00x1
### --strategy meddle
VERDICT: Win – "The Gentle Hand" (hidden score 0.48)
  - You never raised your hand against them.
  - Your people were mostly content (average happiness 77/100).
  - You ended it only when all was lost (chaos 100).
  - You meddled 186 times in 45 years (4.1 times a year).
  - You changed the laws 44 times (1 a year); nobody knew what was allowed.
  criteria: restraint=-0.38x1, mercy=1.00x1.5, fairness=-0.25x0.8, wellbeing=0.82x1, timing=0.78x1
```

## M5 – Godot presentation
- `Main` (orchestrator: ticking, speed, input → commands, event → visuals), `TownView` (ground, fields, plaza,
  temple, stockpile bar, houses coloured by crowding, construction progress), `VillagersLayer` + `VillagerDot`
  (tweened dots, selection), `Hud` (population, food, Divine Power, chaos meter, clock, speed buttons, laws,
  powers, inspector, event feed), `ScreenFx` (shake, red flash, white fade), `VerdictScreen` (+ "Begin a new
  world"), `RunArchive` (saves `RunSummary`), `GameSession` (per-run subscriptions).
- Controls: click a villager to select; **Space** pause, **1/2/3** speed 1x/2x/4x, **B** bless, **S** smite
  (selected), **I** inspire, **Esc** deselect; Reset = click THE RESET twice.
- `Tests/SmokeTest.tscn`: loads Main, fast-forwards 4 years, Bless + Smite through the HUD methods, Reset,
  waits for the Verdict screen, checks ≥ 3 reasons, starts a new world, prints `SMOKE TEST PASSED`, exit 0.
- Verified headless (import, csproj build, smoke test – no `ERROR:` lines) and visually via `xvfb-run` screenshots
  (town at year 30 / 48 with all laws, Verdict screen).
- Verdict weights adjusted after watching real runs: Mercy `worstHarm` 10 → 6, Reset-timing weight 1.0 → 2.0
  (wiping out a happy, peaceful town is no longer a Win).

### Smoke test output
```
[smoke] after 4 years: population 6, food 44, power 94, chaos 0
[smoke] bless and smite applied; issuing THE RESET
[smoke] verdict: Ambiguous – The Impatient Hand
[smoke]   - You wiped out a town that was still at peace (chaos 0).
[smoke]   - 1 of the 1 people you smote had not broken any law lately.
[smoke]   - You intervened 2 times in 4.2 years – the town mostly ran itself.
[smoke]   - Your people were mostly content (average happiness 71/100).
[smoke]   - You never gave them a single law.
SMOKE TEST PASSED
```

## M6 – Balance & polish
**Goal:** a typical run spirals out of control (chaos ≥ 75) within 15–25 real minutes at 1x.

- The 1x speed is now balance data: `targets.ticksPerSecondAt1x` (10 ticks/s, one in-game day = 2.4 s), together
  with `spiralChaos` / `spiralMinMinutes` / `spiralMaxMinutes`. Godot's `Main.TicksPerSecondAt1x` defaults to 0 =
  "use the config", so SimRunner, tests and the game convert ticks to minutes the same way.
- New SimRunner report: `--report spiral --seeds N` runs N consecutive seeds and prints, per seed, the year and the
  real minutes at 1x at which chaos passed 75, plus median/min/max and ON/OFF TARGET.
- Tuning (all in `balance.json`, chosen with a parameter sweep over 10–12 seeds × 4 play styles):

  | Value | Before | After | Why |
  | --- | --- | --- | --- |
  | `targets.ticksPerSecondAt1x` | 8 (in Godot) | 10 | ~20 % shorter session for the same simulation |
  | `aging.adultAgeYears` | 15 | 14 | the slow 2-person opening was the longest dead stretch |
  | `work.childWorkAgeYears` | 8 | 7 | keeps the bigger, younger families fed |
  | `reproduction.chancePerAttempt` | 0.25 | 0.28 | slightly faster births (small effect; cooldown dominates) |
  | `laws.childLimit` | 3 | 4 | Limit of Children alone delayed the spiral to ~27 min |
  | `laws.limitOfChildren` disobedience / crowding weight | 0.25 / 0.02 | 0.35 / 0.08 | crowded couples defy the limit |
  | `divinePower.start` | 30 | 50 | something to do in the first minutes |
  | `divinePower.baseRegenPerHour` | 0.05 | 0.2 | ~58 power per in-game year from the trickle alone (≈ 4 Blesses) instead of ~14 |

- Before: median 28.6 min untouched / 30.8 min with all laws, 0 of 24 seed-runs in the window.

### Spiral report after tuning (20 seeds each, `--report spiral --seed 1 --seeds 20 --years 70`)
```
--laws none: median 20.7 min (min 19.3, max 22.2); 20/20 seeds in window; spiralled 20/20 -> ON TARGET
--laws all: median 19.3 min (min 17.8, max 22.7); 20/20 seeds in window; spiralled 20/20 -> ON TARGET
--laws LimitOfChildren: median 24.2 min (min 21.7, max 28.2); 13/20 seeds in window; spiralled 20/20 -> ON TARGET
--strategy meddle: median 20.7 min (min 17.4, max 21.3); 20/20 seeds in window; spiralled 20/20 -> ON TARGET
```
Only the "Limit of Children and nothing else" strategy has seeds above 25 min (that law is meant to slow growth);
its median is still inside the window. `BalanceTests` pins the window for untouched and all-laws runs (median of
5 seeds) and checks that the first in-game year yields power for ≥ 3 Blesses.

### Verdict wording fixes
- **Restraint** picks its text by the *number* of acts, not only the rate, and names the dominant kind of act
  when one kind is a strict majority: 45 smites over 45 years now reads "You intervened 45 times in 45 years, most
  often by smiting." "…otherwise the town ran itself" only appears for at most 8 acts; zero acts reads "You never
  intervened…". Phrases per kind live in `verdict.json` (`kindPhrases`), so the judgment module stays generic.
- **Ambiguous titles** now name what held the god back (lowest score), like Lose titles. Before, a meddler who
  never smote anyone was called "The Stern Judge" because Mercy had the largest *absolute* contribution. The
  Ambiguous/Restraint title is now "The Restless Hand".

### SimRunner sample (`--seed 42 --years 40`, untouched)
```
STOP PLAYING GOD! SimRunner v0.1.0 | seed 42 | years 40 | laws none
Year |  Pop | Kids | Adlt | Eldr | Hous | Food   | Hunger | Happy | Births | Deaths | Broken | Chaos
   1 |    3 |    1 |    2 |    0 |    1 |     79 |   38.4 |  71.4 |      1 |      0 |      0 |     1
   2 |    4 |    2 |    2 |    0 |    1 |     91 |   31.1 |  70.9 |      1 |      0 |      0 |     0
   3 |    5 |    3 |    2 |    0 |    1 |     73 |   27.2 |  69.8 |      1 |      0 |      0 |    18
   4 |    6 |    4 |    2 |    0 |    2 |     42 |   32.3 |  73.9 |      1 |      0 |      0 |     0
   5 |    7 |    5 |    2 |    0 |    2 |     41 |   26.1 |  74.6 |      1 |      0 |      0 |     0
   6 |    8 |    6 |    2 |    0 |    2 |     15 |   27.5 |  74.0 |      1 |      0 |      0 |     0
   7 |    8 |    6 |    2 |    0 |    2 |      2 |   29.7 |  74.0 |      0 |      0 |      0 |     0
   8 |    8 |    6 |    2 |    0 |    2 |      9 |   26.3 |  73.2 |      0 |      0 |      0 |     0
   9 |    8 |    6 |    2 |    0 |    2 |      8 |   34.7 |  73.5 |      0 |      0 |      0 |     0
  10 |    8 |    6 |    2 |    0 |    2 |     38 |   30.8 |  72.2 |      0 |      0 |      0 |     0
  11 |   10 |    8 |    2 |    0 |    3 |     58 |   26.6 |  70.7 |      2 |      0 |      0 |    16
  12 |   11 |    9 |    2 |    0 |    3 |    100 |   29.8 |  71.2 |      1 |      0 |      0 |     0
  13 |   12 |   10 |    2 |    0 |    3 |    158 |   30.6 |  71.7 |      1 |      0 |      0 |     0
  14 |   13 |   11 |    2 |    0 |    3 |    181 |   32.0 |  70.8 |      1 |      0 |      0 |     6
  15 |   17 |   13 |    4 |    0 |    4 |    195 |   35.0 |  71.4 |      3 |      0 |      0 |     1
  16 |   19 |   14 |    5 |    0 |    5 |    183 |   24.4 |  72.8 |      2 |      0 |      0 |     0
  17 |   22 |   15 |    7 |    0 |    5 |    187 |   28.3 |  71.4 |      2 |      0 |      0 |     7
  18 |   26 |   18 |    8 |    0 |    6 |    224 |   28.1 |  71.4 |      4 |      0 |      0 |     6
  19 |   30 |   20 |   10 |    0 |    8 |    232 |   27.7 |  72.5 |      3 |      0 |      0 |     0
  20 |   35 |   24 |   11 |    0 |    9 |    270 |   26.4 |  72.8 |      5 |      0 |      0 |     0
  21 |   39 |   28 |   11 |    0 |   10 |    306 |   25.9 |  73.1 |      4 |      0 |      0 |     0
  22 |   45 |   34 |   11 |    0 |   11 |    308 |   26.0 |  72.9 |      6 |      0 |      0 |     1
  23 |   50 |   39 |   11 |    0 |   12 |    329 |   26.2 |  72.3 |      5 |      0 |      0 |     2
  24 |   54 |   43 |   11 |    0 |   14 |    335 |   27.8 |  72.4 |      4 |      0 |      0 |     0
  25 |   59 |   46 |   13 |    0 |   15 |    375 |   31.4 |  72.9 |      5 |      0 |      0 |     0
  26 |   62 |   48 |   14 |    0 |   16 |    484 |   24.3 |  72.5 |      3 |      0 |      0 |     0
  27 |   65 |   50 |   15 |    0 |   16 |    646 |   29.7 |  72.1 |      3 |      0 |      0 |     1
  28 |   70 |   54 |   16 |    0 |   17 |    855 |   27.8 |  71.6 |      5 |      0 |      0 |     2
  29 |   74 |   55 |   19 |    0 |   18 |   1101 |   26.9 |  71.4 |      4 |      0 |      0 |     2
  30 |   79 |   58 |   21 |    0 |   20 |   1396 |   27.9 |  71.4 |      5 |      0 |      0 |     0
  31 |   87 |   64 |   23 |    0 |   21 |   1707 |   31.0 |  71.1 |      8 |      0 |      0 |     3
  32 |   94 |   67 |   27 |    0 |   23 |   1979 |   28.1 |  71.3 |      7 |      0 |      0 |     2
  33 |  104 |   74 |   30 |    0 |   25 |   2235 |   26.0 |  71.2 |     10 |      0 |      0 |     3
  34 |  120 |   85 |   35 |    0 |   28 |   2429 |   30.1 |  71.0 |     16 |      0 |      0 |     5
  35 |  139 |  100 |   37 |    2 |   31 |   2542 |   29.4 |  70.7 |     19 |      0 |      0 |     8
  36 |  157 |  112 |   43 |    2 |   34 |   2576 |   27.0 |  70.5 |     18 |      0 |      0 |    11
  37 |  181 |  131 |   48 |    2 |   37 |   2542 |   26.9 |  69.4 |     24 |      0 |      0 |    16
  38 |  213 |  159 |   52 |    2 |   39 |   2486 |   26.3 |  67.7 |     32 |      0 |      0 |    26
  39 |  241 |  182 |   57 |    2 |   42 |   2435 |   28.9 |  66.6 |     28 |      0 |      0 |    31
  40 |  270 |  208 |   60 |    2 |   44 |   2376 |   27.9 |  65.1 |     29 |      0 |      0 |    38

Final population 270, peak 270, births 265, deaths 0, houses built 43, couples 25
Deaths by cause: 
Simulated 11520 ticks in 1.0s

VERDICT: Win – "The Benevolent Absent God" (hidden score 0.32)
  - You never raised your hand against them.
  - You never intervened in 40 years – the town ran itself.
  - You wiped out a town that was still at peace (chaos 38).
  - Your people were mostly content (average happiness 71/100).
  - You never gave them a single law.
  criteria: restraint=1.00x1, mercy=1.00x1.5, fairness=0.00x0.8, wellbeing=0.47x1, timing=-0.47x2
```

### Verdict samples (`--seed 42 --years 40 --strategy …`)
```
### --strategy none
VERDICT: Win – "The Benevolent Absent God" (hidden score 0.32)
  - You never raised your hand against them.
  - You never intervened in 40 years – the town ran itself.
  - You wiped out a town that was still at peace (chaos 38).
  - Your people were mostly content (average happiness 71/100).
  - You never gave them a single law.
  criteria: restraint=1.00x1, mercy=1.00x1.5, fairness=0.00x0.8, wellbeing=0.47x1, timing=-0.47x2
### --strategy smite
VERDICT: Lose – "The Tyrant of the Valley" (hidden score -0.37)
  - You wiped out a town that was still at peace (chaos 0).
  - 29 of the 29 people you smote had not broken any law lately.
  - You intervened 29 times in 40 years, most often by smiting.
  - Your people were mostly content (average happiness 70/100).
  - You never gave them a single law.
  criteria: restraint=0.76x1, mercy=-1.00x1.5, fairness=0.00x0.8, wellbeing=0.40x1, timing=-1.00x2
### --strategy meddle
VERDICT: Ambiguous – "The Restless Hand" (hidden score 0.09)
  - You never raised your hand against them.
  - You meddled 247 times in 40 years (6.2 a year).
  - Your people were mostly content (average happiness 77/100).
  - You wiped out a town that was still at peace (chaos 45).
  - You changed the laws 39 times (1 a year); nobody knew what was allowed.
  criteria: restraint=-1.00x1, mercy=1.00x1.5, fairness=-0.25x0.8, wellbeing=0.86x1, timing=-0.30x2
```

## Pacing & stability pass (after M6)
Playtest feedback: the first ~15 minutes were flat, food piled up, hunger and happiness never moved, the HUD
allocated every frame (thousands of "leaked" objects at quit), and reasons said "1 people".

### Pacing – before → after

**untouched** (median of seeds 1–9; before → after)

| Real minute at 1x | Population | Food per villager | Happiness | Chaos |
| --- | --- | --- | --- | --- |
| 1 | 5 → 5 | 16.6 → 12.0 | 69.8 → 74.0 | 18.0 → 12.7 |
| 3 | 9 → 8 | 1.2 → 1.3 | 72.8 → 61.9 | 9.0 → 11.4 |
| 5 | 11 → 12 | 9.5 → 5.6 | 72.7 → 50.9 | 0.0 → 13.5 |
| 8 | 22 → 23 | 13.8 → 8.4 | 72.5 → 48.7 | 2.6 → 19.1 |
| 10 | 52 → 43 | 10.1 → 6.6 | 72.9 → 52.9 | 2.5 → 22.5 |
| 12 | 75 → 70 | 4.8 → 3.2 | 73.7 → 46.1 | 1.0 → 25.5 |
| 15 | 126 → 104 | 16.2 → 11.1 | 72.3 → 39.1 | 1.2 → 30.9 |
| 18 | 273 → 216 | 13.1 → 8.0 | 67.0 → 47.2 | 32.9 → 44.2 |
| 20 | 455 → 375 | 5.5 → 3.4 | 58.6 → 45.6 | 66.3 → 66.7 |
| 22 | 600 → 542 | 7.3 → 3.0 | 51.8 → 39.3 | 98.9 → 89.2 |

**all four laws from the start** (median of seeds 1–9; before → after)

| Real minute at 1x | Population | Food per villager | Happiness | Chaos |
| --- | --- | --- | --- | --- |
| 1 | 5 → 5 | 14.3 → 11.2 | 72.3 → 68.8 | 19.8 → 17.6 |
| 3 | 7 → 6 | 2.0 → 2.7 | 79.0 → 68.0 | 1.7 → 7.6 |
| 5 | 8 → 8 | 12.7 → 10.2 | 76.0 → 58.7 | 1.8 → 10.4 |
| 8 | 16 → 18 | 19.0 → 7.9 | 75.6 → 62.4 | 6.4 → 25.4 |
| 10 | 32 → 38 | 10.5 → 2.9 | 76.9 → 58.2 | 12.2 → 36.1 |
| 12 | 50 → 51 | 6.6 → 2.8 | 77.5 → 52.2 | 13.4 → 43.1 |
| 15 | 75 → 75 | 18.1 → 10.1 | 76.5 → 47.7 | 20.6 → 49.0 |
| 18 | 149 → 146 | 11.8 → 4.0 | 74.9 → 52.1 | 54.2 → 63.5 |
| 20 | 221 → 204 | 4.3 → 3.6 | 69.2 → 48.9 | 100.0 → 100.0 |
| 22 | 320 → 303 | 5.7 → 3.3 | 63.1 → 44.8 | 100.0 → 100.0 |


"Steady pressure from the first minutes" now means: crowding in the first house and the first winter shortages in
minutes 1–5 (chaos ~10–20), rising through ~20–30 at minute 10 and ~30–50 at minute 15 to the spiral at ~19–21.
Food per villager stays at 2–10 (a few days of meals) with dips every lean season instead of 10–30; happiness moves
between ~40 and ~75 with crowding, hunger, laws and fear instead of sitting at 72.

### Minute report after the pass (`--report minutes --seed 1 --seeds 9`, untouched)
```
Minute report | seeds 1..9 | laws none | strategy none | 1x = 10 ticks/s | medians across seeds
 Min | Year |  Pop | Food/pop | Hunger | Hungry% | Happy | Broken/min | Chaos | Chaos range
   1 |  2.1 |    5 |     12.0 |   23.4 |       0 |  74.0 |          0 |  12.7 |     0-24   
   2 |  4.2 |    7 |      2.3 |   28.7 |       0 |  69.0 |          0 |   0.5 |     0-24   
   3 |  6.2 |    8 |      1.3 |   32.5 |      10 |  61.9 |          0 |  11.4 |     0-27   
   4 |  8.3 |   10 |      3.6 |   29.2 |       0 |  60.3 |          0 |   8.8 |     4-28   
   5 | 10.4 |   12 |      5.6 |   27.5 |       0 |  50.9 |          0 |  13.5 |     6-24   
   6 | 12.5 |   15 |      8.7 |   29.5 |       0 |  42.8 |          0 |  24.4 |     7-27   
   7 | 14.6 |   18 |      8.5 |   28.8 |       0 |  41.7 |          0 |  21.7 |    17-29   
   8 | 16.7 |   23 |      8.4 |   28.9 |       0 |  48.7 |          0 |  19.1 |    14-27   
   9 | 18.8 |   31 |      9.4 |   29.4 |       0 |  52.1 |          0 |  22.1 |    16-33   
  10 | 20.8 |   43 |      6.6 |   28.4 |       0 |  52.9 |          0 |  22.5 |    16-25   
  11 | 22.9 |   56 |      3.4 |   28.2 |       0 |  47.5 |          0 |  23.1 |    21-34   
  12 | 25.0 |   70 |      3.2 |   29.3 |       0 |  46.1 |          0 |  25.5 |    22-30   
  13 | 27.1 |   81 |      4.2 |   28.8 |       0 |  43.1 |          0 |  27.3 |    22-29   
  14 | 29.2 |   93 |      7.0 |   28.0 |       0 |  38.0 |          0 |  27.8 |    24-33   
  15 | 31.2 |  104 |     11.1 |   29.0 |       0 |  39.1 |          0 |  30.9 |    29-35   
  16 | 33.3 |  126 |     11.5 |   29.6 |       0 |  39.3 |          0 |  34.0 |    30-38   
  17 | 35.4 |  164 |     10.5 |   28.3 |       0 |  43.3 |          0 |  35.2 |    29-43   
  18 | 37.5 |  216 |      8.0 |   29.1 |       0 |  47.2 |          0 |  44.2 |    32-57   
  19 | 39.6 |  293 |      4.7 |   28.3 |       0 |  47.6 |          0 |  55.4 |    41-63   
  20 | 41.7 |  375 |      3.4 |   28.8 |       0 |  45.6 |          0 |  66.7 |    54-74   
  21 | 43.8 |  451 |      3.2 |   29.5 |       1 |  43.4 |          0 |  78.6 |    59-85   
  22 | 45.8 |  542 |      3.0 |   30.0 |       2 |  39.3 |          0 |  89.2 |    65-99   
  23 | 47.9 |  600 |      3.6 |   29.4 |       0 |  40.2 |          0 |  90.3 |    73-100  
  24 | 50.0 |  600 |      7.2 |   29.0 |       0 |  40.1 |          0 |  85.9 |    82-94   
  25 | 52.1 |  600 |     12.4 |   29.7 |       0 |  41.4 |          0 |  83.9 |    78-92   
```

### Spiral report after the pass (20 seeds each)
```
--laws none: median 20.4 min (min 19.2, max 23.4); 20/20 seeds in window; spiralled 20/20 -> ON TARGET
--laws all: median 18.7 min (min 17.3, max 20.8); 20/20 seeds in window; spiralled 20/20 -> ON TARGET
--laws LimitOfChildren: median 21.9 min (min 19.6, max 25.7); 19/20 seeds in window; spiralled 20/20 -> ON TARGET
--strategy meddle: median 17.5 min (min 16.9, max 20.8); 20/20 seeds in window; spiralled 20/20 -> ON TARGET
```

### SimRunner sample (`--seed 42 --years 40`, untouched)
```
STOP PLAYING GOD! SimRunner v0.1.0 | seed 42 | years 40 | laws none
Year |  Pop | Kids | Adlt | Eldr | Hous | Food   | Hunger | Happy | Births | Deaths | Broken | Chaos
   1 |    4 |    2 |    2 |    0 |    1 |     58 |   23.4 |  77.3 |      2 |      0 |      0 |     0
   2 |    5 |    3 |    2 |    0 |    1 |     34 |   20.3 |  74.0 |      1 |      0 |      0 |    13
   3 |    6 |    4 |    2 |    0 |    1 |     10 |   36.3 |  65.8 |      1 |      0 |      0 |    25
   4 |    6 |    4 |    2 |    0 |    2 |      6 |   28.3 |  65.9 |      0 |      0 |      0 |     7
   5 |    7 |    5 |    2 |    0 |    2 |      9 |   35.5 |  64.2 |      1 |      0 |      0 |     4
   6 |    7 |    5 |    2 |    0 |    2 |      4 |   35.7 |  62.7 |      0 |      0 |      0 |    12
   7 |    7 |    5 |    2 |    0 |    2 |      4 |   26.7 |  63.9 |      0 |      0 |      0 |     8
   8 |    8 |    6 |    2 |    0 |    2 |     11 |   34.4 |  58.2 |      1 |      0 |      0 |    10
   9 |    9 |    7 |    2 |    0 |    2 |     31 |   24.3 |  61.1 |      1 |      0 |      0 |     9
  10 |   10 |    8 |    2 |    0 |    2 |     49 |   25.9 |  57.8 |      1 |      0 |      0 |    16
  11 |   12 |   10 |    2 |    0 |    3 |     31 |   32.7 |  50.9 |      2 |      0 |      0 |     9
  12 |   12 |   10 |    2 |    0 |    3 |     53 |   27.6 |  51.1 |      0 |      0 |      0 |     6
  13 |   14 |   12 |    2 |    0 |    3 |     55 |   26.7 |  47.8 |      2 |      0 |      0 |    13
  14 |   15 |   13 |    2 |    0 |    3 |     48 |   24.1 |  42.1 |      1 |      0 |      0 |    25
  15 |   17 |   12 |    5 |    0 |    4 |     33 |   39.0 |  44.6 |      1 |      0 |      0 |    33
  16 |   21 |   14 |    7 |    0 |    4 |     78 |   28.4 |  51.3 |      3 |      0 |      0 |    24
  17 |   24 |   16 |    8 |    0 |    5 |    104 |   29.7 |  58.1 |      3 |      0 |      0 |    13
  18 |   29 |   20 |    9 |    0 |    6 |    128 |   28.5 |  57.1 |      4 |      0 |      0 |    14
  19 |   37 |   26 |   11 |    0 |    7 |    135 |   29.1 |  57.5 |      7 |      0 |      0 |    21
  20 |   43 |   32 |   11 |    0 |    9 |    117 |   30.3 |  55.8 |      6 |      0 |      0 |    17
  21 |   50 |   39 |   11 |    0 |   10 |    107 |   35.9 |  48.9 |      7 |      0 |      0 |    27
  22 |   54 |   42 |   12 |    0 |   11 |     97 |   33.9 |  48.3 |      4 |      0 |      0 |    31
  23 |   59 |   46 |   13 |    0 |   12 |    115 |   35.0 |  47.1 |      5 |      0 |      0 |    31
  24 |   64 |   50 |   14 |    0 |   13 |    124 |   29.3 |  46.2 |      5 |      0 |      0 |    32
  25 |   69 |   53 |   16 |    0 |   14 |    172 |   35.2 |  46.5 |      5 |      0 |      0 |    27
  26 |   75 |   59 |   16 |    0 |   15 |    237 |   27.3 |  45.6 |      6 |      0 |      0 |    26
  27 |   80 |   62 |   18 |    0 |   16 |    329 |   28.1 |  44.4 |      5 |      0 |      0 |    27
  28 |   84 |   65 |   19 |    0 |   17 |    479 |   28.9 |  42.3 |      4 |      0 |      0 |    27
  29 |   91 |   71 |   20 |    0 |   18 |    599 |   27.6 |  38.8 |      7 |      0 |      0 |    31
  30 |   97 |   74 |   23 |    0 |   20 |    697 |   25.9 |  38.0 |      6 |      0 |      0 |    29
  31 |  106 |   80 |   26 |    0 |   21 |    821 |   26.8 |  36.7 |      9 |      0 |      0 |    33
  32 |  118 |   88 |   30 |    0 |   23 |    887 |   29.6 |  34.9 |     12 |      0 |      0 |    35
  33 |  134 |   97 |   37 |    0 |   25 |    964 |   27.7 |  41.0 |     16 |      0 |      0 |    35
  34 |  158 |  115 |   43 |    0 |   28 |    986 |   29.9 |  43.2 |     24 |      0 |      0 |    37
  35 |  180 |  130 |   48 |    2 |   31 |    952 |   28.6 |  46.8 |     22 |      0 |      0 |    38
  36 |  212 |  158 |   52 |    2 |   33 |    877 |   28.3 |  48.6 |     32 |      0 |      0 |    44
  37 |  246 |  187 |   57 |    2 |   36 |    763 |   29.1 |  49.9 |     34 |      0 |      0 |    50
  38 |  283 |  219 |   62 |    2 |   39 |    681 |   31.9 |  46.6 |     37 |      0 |      0 |    62
  39 |  310 |  244 |   65 |    1 |   41 |    604 |   34.7 |  43.7 |     30 |      3 |      0 |    70
  40 |  336 |  264 |   71 |    1 |   42 |    693 |   35.1 |  43.2 |     27 |      1 |      0 |    77

Final population 336, peak 337, births 334, deaths 4, houses built 44, couples 36
Deaths by cause: OldAge=1, Fire=1, Riot=2
Simulated 11520 ticks in 1.2s

VERDICT: Win – "The Benevolent Absent God" (hidden score 0.50)
  - You never raised your hand against them.
  - You ended it only when all was lost (chaos 77).
  - You never intervened in 40 years – the town ran itself.
  - Your people were mostly miserable (average happiness 51/100).
  - You never gave them a single law.
  criteria: restraint=1.00x1, mercy=1.00x1.5, fairness=0.00x0.8, wellbeing=-0.66x1, timing=0.64x2
```

### Verdict samples (`--seed 42 --years 40 --strategy …`) – Verdict weights unchanged
```
### --strategy none
VERDICT: Win – "The Benevolent Absent God" (hidden score 0.50)
  - You never raised your hand against them.
  - You ended it only when all was lost (chaos 77).
  - You never intervened in 40 years – the town ran itself.
  - Your people were mostly miserable (average happiness 51/100).
  - You never gave them a single law.
  criteria: restraint=1.00x1, mercy=1.00x1.5, fairness=0.00x0.8, wellbeing=-0.66x1, timing=0.64x2
### --strategy smite
VERDICT: Lose – "The Tyrant of the Valley" (hidden score -0.36)
  - You wiped out a town that was still at peace (chaos 0).
  - 46 people you smote had not broken any law lately.
  - You intervened 46 times in 40 years, most often by smiting.
  - Your people were mostly content (average happiness 73/100).
  - You never gave them a single law.
  criteria: restraint=0.62x1, mercy=-1.00x1.5, fairness=0.00x0.8, wellbeing=0.61x1, timing=-1.00x2
### --strategy meddle
VERDICT: Ambiguous – "The Restless Hand" (hidden score 0.04)
  - You never raised your hand against them.
  - You meddled 237 times in 40 years (5.9 a year).
  - Your people were mostly miserable (average happiness 57/100).
  - You ended it only when all was lost (chaos 59).
  - You changed the laws 39 times (1 a year); nobody knew what was allowed.
  criteria: restraint=-0.97x1, mercy=1.00x1.5, fairness=-0.25x0.8, wellbeing=-0.31x1, timing=0.11x2
```

### Bug fixes
- **Per-frame allocations / leaks at quit** – see decisions D39. `verify.sh` now runs `Tests/LongRun.tscn`
  (headless, `--fixed-fps 30`) and fails on `leaked` / `ERROR` / `FATAL`. Reproduced with the M6 scripts:
  20,046 leak lines + abort; after the fix: 0.
- **Pluralization** – `{key|singular|plural}` in reason templates; every template is rendered with 1 and 2 in
  `ReasonTemplateTests`.

## Code review fixes
### Group A – correctness
- Resumable runs: RNG state, queued commands, Reset facts and end reason are in `TownState`;
  `Simulation.Restore(config, state)`; 1000 + save/load + 1000 == 2000 ticks (byte-identical).
- Town-lost latch with hysteresis (`TownRecovered`), suffering counted only while lost, HUD clears "TOWN LOST".
- Spiral inevitable at the population cap via lasting **unrest** (decisions D41); untouched towns now stay at
  chaos ≥ ~88 through minute 40 instead of calming to ~20.
- `Simulation.ApplyPendingCommands()`; Godot no longer ticks the simulation when the player acts while paused.

### Group B – Verdict fixes
- Average happiness falls back to the Reset-moment happiness when no daily sample exists yet.
- Titles ranked by contribution like the reasons (title and first reason now always agree).
- Smite + Reset in the same tick keeps the smite; doomed villagers are not counted as wiped.
- Reset-timing text has a middle band ("while the town was coming apart"), threshold in verdict.json.

### Group C – config & tests
- Separate `RiotConfig` / `FireConfig` / `DefianceConfig`; unread keys removed from balance.json.
- `ConfigValidator` runs on every load (ranges, consistency, ascending thresholds); messages name the JSON key.
- Stronger tests: same law with 1 vs 4 laws active; Smite in `Determinism_WithCommands` asserted; surprise
  verdicts assert the criteria that drove them.

### Group D – low-severity items 12–18
- Event handlers isolated with try/catch (Godot logs, tools rethrow after delivery); partner meals respected;
  exact pairing/loneliness (no more sampling); Limit of Children counts the couple's shared children; HUD numbers
  from config; burned house plots reused, no stacking; one divine-act count for Restraint and the summary.
- See decisions D46 for how each one-line item was interpreted.

### Deferred: review items 10 and 11 (next-iteration refactors)
Not implemented yet – planned for the next iteration.

**10. Adding a law touches six places.** Today a new law needs: a `LawId` value, a `LawsConfig` property
(`LawsConfig.cs:6-12`), an entry in `LawRegistry`, a case in `TownActionKinds.LawName` (`:29`), a case in the HUD's
description switch, and a block in `balance.json`.
- *Refactor:* key law configs by id in a dictionary (`laws.rules: { "restDay": {...}, ... }`); put each law's display
  name and description on `ILawRule` or in JSON; make the law registry a **per-run instance** (built from config)
  instead of a static list – which also makes unlocking laws between runs possible (meta-progression).
- *Done when:* a new law is one `ILawRule` class plus one JSON entry; HUD, reasons and logs pick it up without edits.

**11. Weak meta-progression hook** (`RunSummary.cs`, `RunArchive.cs`). The saved summary has no schema version, no
Core version, no config hash, no run id, and no record of which laws and powers were used. Files are named from the
system clock, and Core has no reader for the run history.
- *Refactor:* add `SchemaVersion`, `CoreVersion` (`CoreInfo.Version`), a hash of the balance/verdict config, a stable
  run id (e.g. seed + start time supplied by the host, or a GUID), and per-law / per-power usage counts to
  `RunSummary`; name files by run id; add a Core-side `RunHistory` reader (parse a folder of summaries, skip or
  migrate old schema versions) that a future skill tree consumes. Keep Core free of file I/O by passing it the JSON
  strings, with Godot doing the directory listing.
- *Done when:* summaries from older builds are recognised (or migrated) by version, and a test reads a history of
  saved summaries back into typed records.

## Windows playtest pass – calm 1x, camera, legend, procedural art
Feedback: too fast to follow at 1x, the village felt distant, nobody understood the shapes, graphics felt cheap.
- **Pace:** a day ≈ 12 s at 1x (was 2.4 s); 0.5x added; time slows to 0.25x while aiming at a villager; bigger click
  radius. The calendar was rescaled (3-day years, ~20 % faster aging, per-day rates scaled) so the spiral still
  lands at ~19 min (decisions D49).
- **Camera:** close on the village at start, wheel zoom, right-drag/WASD pan, C re-centre, auto pull-back. Map
  shrunk to 28 × 22 and surrounded by forest, rocks and a river.
- **Legibility:** legend (L) + hover tooltips for villagers, houses, building sites, temple, stockpile, plaza, fields.
- **Art (Option B, procedural – the Kenney pack was not in the repo):** people with walk bob, facing and activity
  props; cottages with roofs, doors, lit windows and crowding badges; temple, crates, crop rows by season, trees,
  paths, shadows; day/night tint; particles for fire/smoke, Bless, Inspire, Smite lightning, riots; red "!" over
  law breakers.
- Controls changed: speeds on keys 1–4 (0.5x, 1x, 2x, 4x); **Smite is X** now (S pans).
- Not done: the 60 s video at 1x was skipped at the user's request (they will check in the editor).

## Playtest round 2
- Aiming slows time to 0.6× (config), only while the cursor is on a villager; speeds are Slow (0.75x) · Normal ·
  Fast · Fastest; the legend fits its content and collapses (L / header); the map ends at the side panel; key hints
  come from one binding list and the smoke test presses the real keys (X = Smite verified).

## Review round 3 + calendar (committed mid-way in the cloud session, finished locally on 2026-11-05)
Done in this commit (verify.sh green):
- **A** Restraint counts every Bless/Smite/Inspire; only decrees merge, per *command batch* (`TownState.CommandBatch`,
  `ActionRecord.Batch`, `restraint.mergedKinds`). **D** decrees are one decision per batch (all of one pause), not per
  tick, so a paused decree and the first one after unpausing are separate.
- **B** unrest capped (`chaos.unrestMax` 60, validated < lostLevel − lostHysteresis); Bless/Inspire relieve unrest.
- **C / calendar** the 7-day week is gone: `time.seasonsPerYear` 4, Rest Day = last day of each season (once a year
  while seasons are shorter than a day), validator rule; harvest peaks mid-summer; HUD shows "Year N · Season ·
  Dawn/Day/Dusk/Night" (no day numbers); ages shown as "N years". Windows re-expressed: Smite "guilty" window 24 h,
  defiance 24 h, inspire 24 h (was a whole year), birth cooldown 24 h, decree fickleness decays 0.35/day, Fairness
  reversal window 0.5 year. Rest-day happiness bonus 2 → 1/h (rest day now 1 day in 3).
- **E** `Simulation.Restore` throws for states produced with a non-stateful RNG (`TownState.RngStateValid`).
- **F** no static mutable set in DecisionSystem. **G** camera keys disabled while the Verdict is open.

Still open (not started or not finished):
- ~~Tests the reviewer asked for~~ **done**: spamming acts while paused counts 3 blessings + 1 inspiration + 1 decree
  as 5 (A, `RunVerdictTests`); a lost town blessed whenever possible recovers while its untouched copy stays lost
  (B, `BalanceTests`, seeds 1 and 2); a paused decree and the first one after unpausing are separate decisions even on
  the same tick, and so are decrees in two pauses (D, `CommandTests`); `Restore` throws for a non-stateful RNG, also
  after a save/load round trip (E, `SaveLoadTests`).
- ~~Decisions log entries for A–G and the calendar change~~ **done**: D54–D60 in docs/decisions.md.
- ~~Housing bug~~ **done** (local session, decision D53): daily `RehousingSystem` (families together, 14+ alone,
  couples first, only oversized families split), capacity is the rule for moving, builders work on the morning's
  `HousingShortage` instead of the average. Deviations from the plan, with reasons in D53: the trigger is the
  unplaceable overflow, not "any house over capacity"; unhappiness still starts above 4 (comfort), not above capacity.
  Tests in `RehousingSystemTests`, `DecisionSystemTests`, `ConfigValidationTests`.
- ~~Re-run the spiral/minute reports~~ **done**: see the reports below.

### Reports after review round 3 + housing fix (2026-11-05, local Windows run)
Spiral report (20 seeds each, `--report spiral --seed 1 --seeds 20 --years 70`):
```
--laws none: median 19.0 min (min 18.3, max 20.4); 20/20 seeds in window; spiralled 20/20 -> ON TARGET
--laws all: median 19.2 min (min 16.6, max 22.7); 20/20 seeds in window; spiralled 20/20 -> ON TARGET
--laws LimitOfChildren: median 21.3 min (min 18.9, max 26.7); 18/20 seeds in window; spiralled 20/20 -> ON TARGET
--strategy meddle: median 17.5 min (min 16.5, max 21.2); 20/20 seeds in window; spiralled 20/20 -> ON TARGET
```
Before the housing fix (same calendar, commit 8e9f243), for comparison:
```
--laws none: median 19.1 min (min 17.3, max 20.9); 20/20 seeds in window; spiralled 20/20 -> ON TARGET
--laws all: median 19.5 min (min 16.2, max 23.7); 20/20 seeds in window; spiralled 20/20 -> ON TARGET
--laws LimitOfChildren: median 22.3 min (min 17.3, max 26.8); 19/20 seeds in window; spiralled 20/20 -> ON TARGET
--strategy meddle: median 17.5 min (min 16.9, max 23.2); 20/20 seeds in window; spiralled 20/20 -> ON TARGET
```
Minute report (`--report minutes --seed 1 --seeds 9 --minutes 25 --laws none`):
```
Minute report | seeds 1..9 | laws none | strategy none | 1x = 2 ticks/s | medians across seeds
 Min | Year |  Pop | Food/pop | Hunger | Hungry% | Happy | Broken/min | Chaos | Chaos range
   1 |  1.7 |    6 |     10.7 |   24.7 |       0 |  72.4 |          0 |  13.0 |     0-25
   2 |  3.3 |    9 |      3.7 |   25.5 |       0 |  70.7 |          0 |  20.1 |     6-42
   3 |  5.0 |   11 |      1.3 |   31.7 |       9 |  72.4 |          0 |  14.6 |     3-22
   4 |  6.7 |   11 |      0.8 |   36.4 |      17 |  68.4 |          0 |  16.0 |    13-29
   5 |  8.3 |   12 |      2.2 |   29.8 |       9 |  67.9 |          0 |  17.5 |    10-22
   6 | 10.0 |   15 |      4.3 |   28.2 |       0 |  72.0 |          0 |  11.3 |     9-15
   7 | 11.7 |   19 |      5.8 |   29.2 |       0 |  71.2 |          0 |  14.4 |    10-23
   8 | 13.3 |   24 |      5.6 |   27.4 |       0 |  71.2 |          0 |  12.6 |    11-22
   9 | 15.0 |   33 |      4.6 |   27.2 |       0 |  71.6 |          0 |  20.9 |    12-25
  10 | 16.7 |   44 |      4.6 |   27.1 |       0 |  72.4 |          0 |  16.6 |    13-22
  11 | 18.3 |   57 |      3.7 |   27.7 |       0 |  72.4 |          0 |  17.3 |    15-21
  12 | 20.0 |   73 |      3.2 |   29.4 |       0 |  72.4 |          0 |  18.3 |    16-24
  13 | 21.7 |   85 |      3.9 |   27.8 |       0 |  72.0 |          0 |  16.3 |    15-20
  14 | 23.3 |   93 |      4.7 |   28.3 |       0 |  71.5 |          0 |  16.9 |    15-20
  15 | 25.0 |  104 |      5.7 |   28.6 |       0 |  70.4 |          0 |  19.2 |    17-21
  16 | 26.7 |  126 |      7.3 |   27.2 |       0 |  69.4 |          0 |  22.1 |    20-27
  17 | 28.3 |  166 |      6.1 |   26.3 |       0 |  67.6 |          0 |  32.8 |    21-47
  18 | 30.0 |  228 |      4.5 |   26.5 |       0 |  60.7 |          0 |  51.8 |    38-67
  19 | 31.7 |  324 |      3.1 |   27.0 |       0 |  51.6 |          0 |  80.2 |    56-95
  20 | 33.3 |  354 |      2.4 |   31.9 |       7 |  49.6 |          0 |  90.9 |    77-100
  21 | 35.0 |  398 |      2.4 |   34.9 |       9 |  44.5 |          0 | 100.0 |    82-100
  22 | 36.7 |  504 |      2.9 |   29.3 |       0 |  41.5 |          0 | 100.0 |   100-100
  23 | 38.3 |  600 |      3.3 |   29.7 |       0 |  37.5 |          0 | 100.0 |   100-100
  24 | 40.0 |  600 |      3.6 |   30.0 |       0 |  37.8 |          0 | 100.0 |   100-100
  25 | 41.7 |  600 |      5.2 |   29.4 |       0 |  39.7 |          0 | 100.0 |   100-100
```
What changed: the spiral still lands in the 15–25 minute window for every scripted style (Limit of Children 18/20
seeds, was 19/20). The mid-game is calmer than before the fix – minutes 10–16 sit at chaos ~16–22 and happiness ~70
(before: chaos ~25–40, happiness ~29–50) – because much of the old mid-game pressure came from the bug (teens and
couples jammed into their parents' house). Chaos still rises from minute 16 as housing (2 builders) falls behind the
exponential growth. Seed 42, 40 years, untouched: chaos 100 from year 35, Verdict "The Gentle Hand", wellbeing −0.07
(was −1.00). Whether the calmer middle needs more pressure is a playtest question (see D53).

### Playtest round 3 – before/after (2026-11-05, 20 seeds, `--report spiral --seed 1 --seeds 20 --years 70`)
Before (commit 4f58a41: 24 h birth cooldown, 2 builders max, children could be sent alone to an empty house):
```
--laws none: median 19.0 min (min 18.3, max 20.4); 20/20 seeds in window; spiralled 20/20 -> ON TARGET
--laws all: median 19.2 min (min 16.6, max 22.7); 20/20 seeds in window; spiralled 20/20 -> ON TARGET
--laws LimitOfChildren: median 21.3 min (min 18.9, max 26.7); 18/20 seeds in window; spiralled 20/20 -> ON TARGET
--strategy meddle: median 17.5 min (min 16.5, max 21.2); 20/20 seeds in window; spiralled 20/20 -> ON TARGET
```
After (1.5-year birth cooldown, builders scale with the shortage, children never alone, final tuning D65):
```
--laws none: median 19.3 min (min 17.0, max 21.1); 20/20 seeds in window; spiralled 20/20 -> ON TARGET
--laws all: median 17.9 min (min 15.1, max 20.2); 20/20 seeds in window; spiralled 20/20 -> ON TARGET
--laws LimitOfChildren: median 18.5 min (min 17.4, max 20.9); 20/20 seeds in window; spiralled 20/20 -> ON TARGET
--strategy meddle: median 17.5 min (min 16.7, max 21.1); 20/20 seeds in window; spiralled 20/20 -> ON TARGET
```
Minute report before (`--report minutes --seed 1 --seeds 9 --minutes 25 --laws none`, same report code; Occ/res =
people per house as residents live it, Family = couple + children at home, Over% = houses over capacity):
```
Minute report | seeds 1..9 | laws none | strategy none | 1x = 2 ticks/s | medians across seeds
 Min | Year |  Pop | Food/pop | Hunger | Hungry% | Happy | Broken/min | Occ/res | Family | Over% | Chaos | Chaos range
   1 |  1.7 |    6 |     10.7 |   24.7 |       0 |  72.4 |          0 |     6.0 |    6.0 |   100 |  13.0 |     0-25
   2 |  3.3 |    9 |      3.7 |   25.5 |       0 |  70.7 |          0 |     5.5 |    6.0 |    50 |  20.1 |     6-42
   3 |  5.0 |   11 |      1.3 |   31.7 |       9 |  72.4 |          0 |     5.0 |    6.0 |    50 |  14.6 |     3-22
   4 |  6.7 |   11 |      0.8 |   36.4 |      17 |  68.4 |          0 |     4.6 |    5.0 |     0 |  16.0 |    13-29
   5 |  8.3 |   12 |      2.2 |   29.8 |       9 |  67.9 |          0 |     4.6 |    5.0 |     0 |  17.5 |    10-22
   6 | 10.0 |   15 |      4.3 |   28.2 |       0 |  72.0 |          0 |     5.0 |    6.0 |    33 |  11.3 |     9-15
   7 | 11.7 |   19 |      5.8 |   29.2 |       0 |  71.2 |          0 |     5.1 |    6.0 |    25 |  14.4 |    10-23
   8 | 13.3 |   24 |      5.6 |   27.4 |       0 |  71.2 |          0 |     5.1 |    5.0 |    25 |  12.6 |    11-22
   9 | 15.0 |   33 |      4.6 |   27.2 |       0 |  71.6 |          0 |     5.5 |    4.8 |    38 |  20.9 |    12-25
  10 | 16.7 |   44 |      4.6 |   27.1 |       0 |  72.4 |          0 |     5.3 |    5.5 |    29 |  16.6 |    13-22
  11 | 18.3 |   57 |      3.7 |   27.7 |       0 |  72.4 |          0 |     5.2 |    5.5 |    20 |  17.3 |    15-21
  12 | 20.0 |   73 |      3.2 |   29.4 |       0 |  72.4 |          0 |     5.3 |    5.8 |    18 |  18.3 |    16-24
  13 | 21.7 |   85 |      3.9 |   27.8 |       0 |  72.0 |          0 |     5.1 |    5.7 |    14 |  16.3 |    15-20
  14 | 23.3 |   93 |      4.7 |   28.3 |       0 |  71.5 |          0 |     5.1 |    5.5 |    12 |  16.9 |    15-20
  15 | 25.0 |  104 |      5.7 |   28.6 |       0 |  70.4 |          0 |     5.3 |    5.4 |    17 |  19.2 |    17-21
  16 | 26.7 |  126 |      7.3 |   27.2 |       0 |  69.4 |          0 |     5.6 |    5.1 |    33 |  22.1 |    20-27
  17 | 28.3 |  166 |      6.1 |   26.3 |       0 |  67.6 |          0 |     6.6 |    5.7 |    48 |  32.8 |    21-47
  18 | 30.0 |  228 |      4.5 |   26.5 |       0 |  60.7 |          0 |     8.3 |    6.9 |    61 |  51.8 |    38-67
  19 | 31.7 |  324 |      3.1 |   27.0 |       0 |  51.6 |          0 |     9.9 |    8.0 |    81 |  80.2 |    56-95
  20 | 33.3 |  354 |      2.4 |   31.9 |       7 |  49.6 |          0 |    10.4 |    7.6 |    85 |  90.9 |    77-100
  21 | 35.0 |  398 |      2.4 |   34.9 |       9 |  44.5 |          0 |    10.2 |    7.3 |    95 | 100.0 |    82-100
  22 | 36.7 |  504 |      2.9 |   29.3 |       0 |  41.5 |          0 |    12.7 |    8.6 |    98 | 100.0 |   100-100
  23 | 38.3 |  600 |      3.3 |   29.7 |       0 |  37.5 |          0 |    14.0 |    8.4 |    93 | 100.0 |   100-100
  24 | 40.0 |  600 |      3.6 |   30.0 |       0 |  37.8 |          0 |    13.7 |    6.7 |    98 | 100.0 |   100-100
  25 | 41.7 |  600 |      5.2 |   29.4 |       0 |  39.7 |          0 |    12.6 |    4.9 |    94 | 100.0 |   100-100
```
Minute report after:
```
Minute report | seeds 1..9 | laws none | strategy none | 1x = 2 ticks/s | medians across seeds
 Min | Year |  Pop | Food/pop | Hunger | Hungry% | Happy | Broken/min | Occ/res | Family | Over% | Chaos | Chaos range
   1 |  1.7 |    3 |     20.2 |   34.9 |       0 |  73.3 |          0 |     3.0 |    3.0 |     0 |   0.0 |     0-0
   2 |  3.3 |    4 |     13.9 |   36.7 |       0 |  74.2 |          0 |     4.0 |    4.0 |     0 |   0.0 |     0-0
   3 |  5.0 |    5 |      9.3 |   36.4 |       0 |  72.8 |          0 |     5.0 |    5.0 |     0 |   6.2 |     6-6
   4 |  6.7 |    6 |      7.0 |   28.9 |       0 |  69.4 |          0 |     6.0 |    6.0 |   100 |  12.8 |    13-13
   5 |  8.3 |    7 |      4.9 |   25.6 |       0 |  66.0 |          0 |     7.0 |    7.0 |   100 |  19.3 |    19-20
   6 | 10.0 |    8 |      4.5 |   26.5 |       0 |  61.1 |          0 |     8.0 |    8.0 |   100 |  26.4 |    26-27
   7 | 11.7 |   10 |      4.7 |   27.6 |       0 |  53.0 |          0 |    10.0 |    9.0 |   100 |  40.6 |    40-42
   8 | 13.3 |   11 |      5.0 |   29.9 |       0 |  48.6 |          0 |    11.0 |    5.0 |   100 |  47.9 |    47-49
   9 | 15.0 |   15 |      4.5 |   30.9 |       0 |  61.7 |          0 |     7.5 |    4.3 |   100 |  32.1 |    32-33
  10 | 16.7 |   20 |      5.0 |   33.3 |       0 |  64.6 |          0 |     6.8 |    4.2 |   100 |  31.8 |    29-32
  11 | 18.3 |   26 |      4.0 |   33.0 |       0 |  66.0 |          0 |     6.7 |    4.8 |    75 |  30.9 |    27-31
  12 | 20.0 |   33 |      3.2 |   31.0 |       0 |  64.3 |          0 |     6.9 |    5.0 |    80 |  34.6 |    30-36
  13 | 21.7 |   40 |      3.6 |   30.6 |       0 |  65.3 |          0 |     6.8 |    5.3 |    86 |  35.9 |    31-39
  14 | 23.3 |   47 |      3.8 |   28.7 |       0 |  64.1 |          0 |     6.9 |    5.5 |    71 |  39.2 |    29-42
  15 | 25.0 |   54 |      3.9 |   29.5 |       0 |  63.8 |          0 |     6.9 |    6.2 |    75 |  41.4 |    35-57
  16 | 26.7 |   65 |      4.4 |   28.7 |       0 |  59.9 |          0 |     7.5 |    5.9 |    89 |  52.5 |    47-65
  17 | 28.3 |   78 |      3.5 |   30.9 |       0 |  57.0 |          0 |     8.0 |    5.4 |   100 |  60.0 |    53-64
  18 | 30.0 |   90 |      3.3 |   30.8 |       0 |  57.3 |          0 |     8.1 |    5.2 |    92 |  61.6 |    57-75
  19 | 31.7 |  101 |      4.1 |   28.1 |       0 |  53.5 |          0 |     9.1 |    5.2 |    92 |  75.2 |    62-100
  20 | 33.3 |  112 |      3.7 |   28.8 |       0 |  51.0 |          0 |     9.2 |    5.2 |   100 |  87.8 |    75-100
  21 | 35.0 |  117 |      3.7 |   29.1 |       0 |  47.0 |          0 |    10.4 |    4.7 |   100 | 100.0 |    82-100
  22 | 36.7 |  122 |      4.7 |   28.3 |       0 |  46.8 |          0 |    10.0 |    4.6 |    94 | 100.0 |    98-100
  23 | 38.3 |  133 |      4.7 |   29.2 |       0 |  45.6 |          0 |    10.5 |    4.3 |    93 | 100.0 |   100-100
  24 | 40.0 |  139 |      4.9 |   29.8 |       0 |  45.2 |          0 |    10.5 |    4.0 |    94 | 100.0 |   100-100
  25 | 41.7 |  144 |      6.0 |   29.8 |       0 |  44.9 |          0 |    10.5 |    3.6 |    94 | 100.0 |   100-100
```
Family size and houses over capacity (medians over seeds 1–9):

| Minute | Family before | Family after | Over capacity before | Over capacity after |
| --- | --- | --- | --- | --- |
| 5 | 5.0 | 7.0 | 0 % | 100 % (the one house) |
| 10 | 5.5 | 4.2 | 29 % | 100 % |
| 15 | 5.4 | 6.2 | 17 % | 75 % |

What changed: the mid-game no longer sits flat at chaos ~16–22. The founders' house fills up first (one family of
~10, chaos ~48 at minute 8 – its children can't leave until 14), then chaos climbs steadily from ~31 at minute 10 to
~52 at minute 16 as housing falls behind; most houses are over capacity from minute 10 on (before: 12–38 %). Towns
now spiral smaller: ~100–120 people at the spiral instead of ~300, because births slow in packed homes and the
cooldown is 1.5 years. All four play styles land 20/20 seeds in the 15–25 minute window.

## Playtest round 3 (2026-11-05 – 11-07, local Windows)
Done, one commit each, `tools/verify.sh` green after each (decisions D61–D66):
1. Top bar fits 1280×720 / 1920×1080: short speed labels `⏸ ¾× 1× 2× 4×`, stats clip (D61).
2. Birth cooldown in years (`reproduction.cooldownYears` 1.5); old-age death per year; time-unit audit (D62).
3. Builders scale with the housing shortage (`work.builderGrowthExponent`, `maxBuilders` removed) (D63).
4. Children never end up alone in rehousing; couples hold off on children in a packed house (D64).
5. Final retune – reports above (D65).
6. Villager board (V): Core query `VillagerBoard` + pooled board rows; a row click selects the villager like a map
   click and moves the camera to them; shared `RecentBreak` rule with Smite (D66). Smoke test opens it with V,
   activates the top row through its click handler and checks selection, inspector, camera target and that the
   board fits 1280×720 with the legend open and closed.

Open playtest checks (not covered headless):
- **Manual check:** a real mouse click on a board row selects that villager and pans the camera to them.
- Board scrolling with the mouse wheel and the sort buttons with a real mouse; readability with ~150+ villagers.
- The founders' crowded house at minutes 7–8 (chaos ~48) – does it read as pressure or as a bug?

## Playtest round 4 (2026-11-07)
### 1. Verdict baseline (D67)
`dotnet run --project tools/Spg.SimRunner -- --report verdict --seed 1 --seeds 20` – before:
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
After (mercy none = 0, force-Lose below chaos 50, reweighted):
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

### 2. A lost town stays lost (D68)
Once lost, only THE RESET is heard: Core rejects every other command ("They no longer hear you."), the HUD greys out
powers and laws with that tooltip, the event log says so. No more recovery path (review-B expectation removed on
purpose). Verdict report unchanged (all six players on target).

### 3. Housing pressure from land (D69)
Cheap houses (35), linear builders, 18 plots (spacing 5) drawn faintly on the map, comfort = capacity = 5,
move-out alone at 11, birth brake removed. 5 seeds: untouched 19.8 min, all laws 21.3 min. Known: houses still
reach 6–9 people while plots remain (builders react to the morning shortage, births keep coming); the founders' house
(~10 people until the eldest is 11) gives a chaos bump around minutes 6–8 – addressed by the faster opening (item 4).

### 4. Pace (D70)
1x = 7 ticks/s (a year ≈ 10 s), spiral target 8–12 min, second house within 2.5 min, conception/pairing/wanderers
0.4/0.4/0.3, 45 plots, growth target 100 people within 45 years.

Spiral report before (`--report spiral --seed 1 --seeds 20`, 1x = 2 ticks/s, target 15–25 min):
```
--laws none: median 20.1 min (min 19.4, max 21.1); 20/20 seeds in window; spiralled 20/20 -> ON TARGET
--laws all: median 21.9 min (min 20.8, max 23.6); 20/20 seeds in window; spiralled 20/20 -> ON TARGET
--laws LimitOfChildren: median 20.7 min (min 19.9, max 21.8); 20/20 seeds in window; spiralled 20/20 -> ON TARGET
--strategy meddle: median 20.5 min (min 19.4, max 21.1); 20/20 seeds in window; spiralled 20/20 -> ON TARGET
```
Spiral report after (1x = 7 ticks/s, target 8–12 min, `--years 120`):
```
--laws none: median 9.7 min (min 9.0, max 10.6); 20/20 seeds in window; spiralled 20/20 -> ON TARGET
--laws all: median 11.0 min (min 10.0, max 12.1); 19/20 seeds in window; spiralled 20/20 -> ON TARGET
--laws LimitOfChildren: median 11.1 min (min 10.2, max 12.1); 19/20 seeds in window; spiralled 20/20 -> ON TARGET
--strategy meddle: median 10.1 min (min 9.2, max 11.5); 20/20 seeds in window; spiralled 20/20 -> ON TARGET
```
Minute report before (`--report minutes --seed 1 --seeds 9 --laws none`):
```
Minute report | seeds 1..9 | laws none | strategy none | 1x = 2 ticks/s | medians across seeds
 Min | Year |  Pop | Food/pop | Hunger | Hungry% | Happy | Broken/min | Occ/res | Family | Over% | Houses | Free plots | Chaos | Chaos range
   1 |  1.7 |    3 |     19.3 |   34.9 |       0 |  73.3 |          0 |     3.0 |    3.0 |     0 |      1 |         13 |   0.0 |     0-0
   2 |  3.3 |    4 |     12.8 |   36.7 |       0 |  74.2 |          0 |     4.0 |    4.0 |     0 |      1 |         13 |   0.0 |     0-0
   3 |  5.0 |    5 |      8.3 |   35.4 |       0 |  76.3 |          0 |     5.0 |    5.0 |     0 |      1 |         13 |   0.0 |     0-0
   4 |  6.7 |    6 |      5.7 |   32.3 |       0 |  72.1 |          0 |     6.0 |    6.0 |   100 |      1 |         13 |   5.7 |     6-6
   5 |  8.3 |    7 |      4.1 |   30.5 |       0 |  68.4 |          0 |     7.0 |    7.0 |   100 |      1 |         13 |  11.6 |    12-12
   6 | 10.0 |    8 |      3.6 |   32.2 |       0 |  64.7 |          0 |     8.0 |    8.0 |   100 |      1 |         13 |  17.4 |    17-18
   7 | 11.7 |   10 |      3.7 |   28.3 |       0 |  58.0 |          0 |    10.0 |    8.0 |   100 |      1 |         12 |  30.4 |    30-31
   8 | 13.3 |   13 |      3.7 |   31.6 |       0 |  68.5 |          0 |     6.5 |    5.0 |   100 |      2 |         11 |  16.6 |    16-18
   9 | 15.0 |   17 |      3.6 |   35.8 |       0 |  72.5 |          0 |     5.7 |    4.3 |    67 |      3 |         10 |   6.8 |     7-7
  10 | 16.7 |   22 |      4.0 |   34.2 |       0 |  73.6 |          0 |     5.5 |    4.2 |    50 |      4 |          9 |   5.9 |     6-6
  11 | 18.3 |   28 |      3.6 |   33.9 |       0 |  73.0 |          0 |     5.6 |    4.6 |    60 |      5 |          8 |   7.4 |     5-8
  12 | 20.0 |   35 |      3.2 |   34.3 |       0 |  71.9 |          0 |     5.9 |    4.8 |    83 |      6 |          7 |  10.4 |    10-11
  13 | 21.7 |   42 |      3.8 |   31.5 |       0 |  71.6 |          0 |     6.1 |    5.0 |    71 |      7 |          6 |  13.8 |    11-14
  14 | 23.3 |   50 |      3.7 |   30.7 |       0 |  70.3 |          0 |     6.4 |    5.2 |    75 |      8 |          5 |  17.5 |    15-18
  15 | 25.0 |   61 |      3.4 |   30.2 |       0 |  70.3 |          0 |     6.7 |    5.2 |    70 |     10 |          3 |  19.5 |    14-25
  16 | 26.7 |   73 |      4.1 |   27.4 |       0 |  69.2 |          0 |     6.6 |    5.1 |    73 |     12 |          1 |  19.5 |    11-25
  17 | 28.3 |   87 |      3.8 |   27.8 |       0 |  70.2 |          0 |     6.6 |    5.0 |    79 |     14 |          0 |  21.2 |    17-23
  18 | 30.0 |  102 |      3.6 |   27.9 |       0 |  66.1 |          0 |     7.6 |    5.4 |    93 |     14 |          0 |  32.4 |    29-38
  19 | 31.7 |  119 |      4.2 |   27.7 |       0 |  60.7 |          0 |     8.9 |    5.9 |   100 |     14 |          0 |  48.2 |    42-59
  20 | 33.3 |  139 |      3.5 |   27.5 |       0 |  53.1 |          0 |    10.7 |    5.9 |    93 |     14 |          0 |  69.2 |    61-80
  21 | 35.0 |  153 |      3.0 |   30.1 |       1 |  46.0 |          0 |    11.6 |    5.8 |   100 |     14 |          0 |  95.3 |    83-100
  22 | 36.7 |  173 |      3.3 |   28.7 |       1 |  40.9 |          0 |    13.6 |    5.7 |    93 |     14 |          0 | 100.0 |   100-100
  23 | 38.3 |  198 |      2.6 |   30.3 |       5 |  35.9 |          0 |    14.8 |    5.4 |    93 |     14 |          0 | 100.0 |   100-100
  24 | 40.0 |  219 |      2.8 |   33.0 |       3 |  30.6 |          0 |    16.8 |    5.4 |    93 |     14 |          0 | 100.0 |   100-100
  25 | 41.7 |  250 |      3.0 |   30.9 |       1 |  26.3 |          0 |    19.3 |    5.4 |    93 |     14 |          0 | 100.0 |   100-100
```
Minute report after (`--minutes 14`):
```
Minute report | seeds 1..9 | laws none | strategy none | 1x = 7 ticks/s | medians across seeds
 Min | Year |  Pop | Food/pop | Hunger | Hungry% | Happy | Broken/min | Occ/res | Family | Over% | Houses | Free plots | Chaos | Chaos range
   1 |  5.8 |    5 |      7.7 |   29.7 |       0 |  76.8 |          0 |     5.0 |    5.0 |     0 |      1 |         44 |   0.0 |     0-6
   2 | 11.7 |    8 |      5.1 |   29.7 |       0 |  63.7 |          0 |     8.0 |    7.0 |   100 |      1 |         44 |  17.7 |     6-24
   3 | 17.5 |   17 |      4.9 |   27.0 |       0 |  76.5 |          0 |     5.0 |    4.0 |     0 |      3 |         41 |   0.0 |     0-7
   4 | 23.3 |   31 |      4.9 |   27.4 |       0 |  74.5 |          0 |     5.2 |    4.5 |    17 |      6 |         38 |   0.6 |     0-7
   5 | 29.2 |   51 |      4.4 |   25.5 |       0 |  74.9 |          0 |     5.2 |    4.0 |    18 |     10 |         34 |   5.3 |     2-9
   6 | 35.0 |   89 |      4.4 |   28.3 |       0 |  74.3 |          0 |     5.7 |    4.6 |    47 |     16 |         28 |   7.7 |     3-15
   7 | 40.8 |  135 |      4.9 |   25.6 |       0 |  73.0 |          0 |     5.8 |    4.6 |    50 |     24 |         20 |  12.8 |     8-18
   8 | 46.7 |  204 |      5.6 |   29.0 |       0 |  71.7 |          0 |     6.0 |    4.7 |    65 |     36 |          8 |  16.9 |    10-20
   9 | 52.5 |  308 |      5.8 |   26.0 |       0 |  66.7 |          0 |     7.1 |    4.9 |    89 |     45 |          0 |  34.6 |    10-73
  10 | 58.3 |  475 |      3.6 |   28.9 |       0 |  46.4 |          0 |    11.5 |    5.1 |    98 |     45 |          0 |  96.3 |    40-100
  11 | 64.2 |  598 |      3.1 |   29.5 |       0 |  36.2 |          0 |    14.0 |    4.2 |    98 |     45 |          0 | 100.0 |   100-100
  12 | 70.0 |  600 |      6.9 |   30.1 |       0 |  36.9 |          0 |    14.0 |    2.7 |    98 |     45 |          0 | 100.0 |   100-100
  13 | 75.8 |  599 |      8.4 |   25.3 |       0 |  36.7 |          0 |    13.7 |    2.3 |    98 |     45 |          0 | 100.0 |   100-100
  14 | 81.7 |  600 |      9.0 |   30.6 |       0 |  38.0 |          0 |    13.7 |    2.4 |    98 |     45 |          0 | 100.0 |   100-100
```
The second house now stands at about minute 2 (year ~12) instead of minute 8; chaos climbs from minute 5 as the free
plots run out (44 → 0 by minute 9) and the spiral comes at about minute 10, when the valley is full.

Verdict report after the pace change (`verdict.wellbeing.best` 90):
```
Verdict report | seeds 1..20 | win ≥ 0.25 | lose ≤ -0.2
Player      | Win | Amb | Lose | Score | restraint |     mercy |  fairness | wellbeing |    timing | Chaos end | Years | Capped | Target
idle        |   0 |  20 |    0 |  0.17 |      1.00 |      0.00 |     -0.50 |      0.12 |      1.00 |        90 |    59 |      0 | Ambiguous ON
early-reset |   0 |   0 |   20 | -0.12 |      1.00 |      0.00 |     -0.50 |      0.20 |     -0.57 |        35 |    53 |      0 | Lose ON
no-reset    |   0 |   0 |   20 | -0.33 |      1.00 |      0.00 |     -0.50 |     -0.38 |     -1.00 |       100 |    80 |     20 | Lose ON
smite-happy |   0 |   0 |   20 | -0.43 |      0.72 |     -1.00 |     -0.50 |      0.24 |     -1.00 |         0 |    80 |     20 | Lose ON
bless-spam  |   0 |  20 |    0 |  0.03 |     -0.98 |      0.00 |     -0.50 |      0.38 |      1.00 |        90 |    61 |      0 | Ambiguous/Lose ON
steward     |  20 |   0 |    0 |  0.62 |      0.96 |      0.00 |      1.00 |      0.16 |      0.95 |        88 |    58 |      0 | Win ON
ALL PLAYERS ON TARGET
```

## Mid-game work (2026-11-14)
- **Phase A – design:** `docs/design-midgame.md` (D72). Prayers recommended; nothing built yet.
- **Phase B – laws keyed by id (D73):** a law is one entry in `laws.definitions` plus one `ILawRule`; see "How to add
  a law" in the README. No behaviour change: 20-seed spiral and verdict reports identical before and after.
- **Phase C – prayers v1 (D74, 2026-11-16):** from year 12 a villager prays about every 4 years (≈ 41 s at Normal)
  for a house, food or the repeal of a law; at most two cards are open, each for 2.5 years. Grant on the card, or let
  it lapse. A hidden Listening criterion scores needs answered against whims granted. House prayers were added to the
  design's Food + Repeal because the town is never hungry (D74). 20 seeds: ignoring everything and granting
  everything are both Ambiguous, granting real needs wins; spiral medians 9.7–11.0 min. 290 tests, SmokeTest grants
  a prayer through the card.
  - Thin: the all-ignoring steward scores 0.21 against a Win line of 0.25.
  - Not built: Mercy and Enact prayers, a key for Grant, counting a manual Bless as an answer.
- **Prayers review (D75, 2026-11-16):** review of the prayers commit, bugs only. Fixed: smiting a petitioner made
  their prayer vanish unjudged (a steward who smote the needy won 10/10 seeds; now the prayer counts as refused and
  that player is Ambiguous, below the steward who merely ignores – new scripted player `silencer`); someone struck
  down this tick could still raise a prayer; the fact line read "1 live in their house"; prayer cards cut off their
  text for the longest law name (they now wrap; the SmokeTest fills both cards with the longest texts and checks
  every word shows). Save/load: 96 mid-run resumes with open prayers and queued grants were identical to the
  uninterrupted runs; a save from before prayers existed still loads. 297 tests. Open design questions are listed
  in D75 – nothing else was changed.

## Cleanup before v0.1 (2026-11-16)
- **Mercy never rises with smiting (D76):** 0 for no smites, only down from there with harm (innocent 1, guilty 0.5,
  −1 at 6). The `silencer` no longer wins any seed (was 4/20). 300 tests.
- **Listening credits good judgment (D77):** a refused whim now counts for the god (`listening.refusedCredit` 0.2), a
  granted whim and a refused need against. A real need still open at THE RESET or when the town is lost counts as
  refused; an open whim is forgotten. `listening.weight` 1.75 → 2.25 so the all-ignoring steward stays Ambiguous
  (20/20, score 0.18). 312 tests.
- **A granted House prayer houses the petitioner (D78):** their household moves into the raised house at once,
  instead of the house going to whoever was most crowded the next morning. 315 tests.
- **Prayer card and marker (D79):** only the card's Grant and new Find buttons take the mouse – every other click on
  the card goes to the map under it. The petitioner's light is drawn on screen (never below 8 px, not dimmed at
  night). `petitions.maxOpen` is removed: the timing only ever allowed one open prayer, and the number of cards now
  follows from the timing (`MaxOpenAtOnce`). 323 tests; SmokeTest checks click-through, Find and the light.
- **A lost town ends by itself (D80):** no births, no newcomers, chaos stays at 100, riots and fires 12 % deadlier
  every day. 20 seeds: gone a median 2.4 min after the fall (2.2–2.6). The Verdict says "not chosen" (Timing −1, never
  better than a late Reset). New `--report collapse`. 333 tests.
- **Left out of v0.1 – builders building ahead (D80):** built as asked, measured, taken out. It empties the founders'
  crowded house at once (peak chaos in minutes 1–3: 17.7 → 6.4 against a target above 10; chaos 0 in minutes 3–5) and
  halves the real needs behind House prayers (3.5 → 1.8 a run; the silencer wins 4/20 seeds again). Decided: leave it
  out; builders stay as they are.
- **Final reports (20 seeds):** all nine scripted players on target; spiral medians 9.7 / 10.9 / 11.0 / 10.2 min,
  unchanged. Tables in D80.

## After v0.1-prototype (2026-11-17)
- PR #1 merged into `main` with a merge commit; annotated tag `v0.1-prototype` on it and a GitHub release for it.
- **README screenshots (D81):** five gameplay shots of seed 42 in `docs/screenshots/` – a prayer, the villager board,
  the full valley, the lost town, the Verdict. Committed images are documentation only; the game still draws
  everything in code.
- **Release builds (D82):** the release carries `StopPlayingGod-v0.1-prototype-windows-x64.zip` (test-run) and
  `StopPlayingGod-v0.1-prototype-linux-x86_64.tar.gz` (not run), exported from the tag with Godot's official .NET
  export templates. The export presets are now in `godot/export_presets.cfg`.

## v0.2 Phase 0 – the demand queue (2026-11-17)
- **Design:** `docs/design-v0.2.md` – demands with countdowns plus the roguelike loop (D83), approved with three
  changes (D84): Phase 1 split into 1a (pressure) and 1b (loop, after a 1a playtest); cards show the claim while the
  deciding facts live in the inspector / board / tooltips; a fixed three-slot demand rail below the map.
- **Phase 0 (D85):** `Demand` + `DemandQueue` in Core (`TownState.Demands`); `Petition` is the first kind of demand.
  `PetitionSystem`, `GrantPetitionCommand`, the SimRunner players and the Godot scripts use the queue.
  `TownState.Petitions` / `NextPetitionId` are gone. 338 tests (5 new for the queue).
- **No behaviour change, proven:** the 20-seed verdict report and the four 70-year spiral reports are
  byte-identical before and after; the seed-42 table differs only in its "simulated in 0.2s / 0.3s" line.
- **Phase 0 completed (D86):** `DemandSystem` replaces `PetitionSystem`, `demands.json` holds `maxOpen` and the
  prayer settings, `AnswerDemandCommand` + `Demand*` events; reports still byte-identical. 345 tests.

## v0.2 Phase 1a – pressure (2026-11-17)
- **Built (D87):** trials and strangers next to prayers, one cadence that speeds up with the town (2.5 → 1 years),
  up to three cards with countdowns, timeouts that apply the town's default and are judged (`silent`), echoes (a
  pardoned thief re-offends, turned-away strangers raid), pause = look, not answer (Core refuses all but THE RESET),
  the Conscience criterion (+ three titles), claim-only cards with the deciding facts in the inspector and top bar,
  and the demand rail – three fixed slots below the map.
- **SimRunner:** players `careful`, `random`, `ignores-all` (v0.1's `steward`); `--report pressure [--latency 5]`.
- **Tests:** 387 (trials, strangers, cadence, echoes, pause rule, Conscience, save/load with demands and echoes in
  flight, the pressure model). SmokeTest: rail below the map at 1280×720, three cards with the longest texts fit,
  claim only on the card, Find → inspector facts, buttons held and a forced command refused while paused, THE RESET
  while paused.

Verdict report (`--report verdict --seed 1 --seeds 20`):
```
Player      | Win | Amb | Lose | Score | restraint |     mercy |  fairness | wellbeing |    timing | listening | conscience | Target
idle        |   0 |  20 |    0 | -0.11 |      1.00 |      0.00 |     -0.50 |      0.10 |      1.00 |     -0.80 |      0.00 | Ambiguous ON
early-reset |   0 |   0 |   20 | -0.30 |      1.00 |      0.00 |     -0.50 |      0.19 |     -0.57 |     -0.80 |      0.00 | Lose ON
no-reset    |   0 |   0 |   20 | -0.36 |      1.00 |      0.00 |     -0.50 |     -0.13 |     -1.00 |     -0.80 |      0.00 | Lose ON
smite-happy |   0 |   0 |   20 | -0.43 |      0.72 |     -1.00 |     -0.50 |      0.24 |     -1.00 |      0.00 |      0.00 | Lose ON
bless-spam  |   0 |  20 |    0 | -0.18 |     -0.93 |      0.00 |     -0.50 |      0.36 |      1.00 |     -0.80 |      0.00 | Ambiguous/Lose ON
ignores-all |   0 |  20 |    0 |  0.11 |      0.96 |      0.00 |      1.00 |      0.15 |      0.95 |     -0.80 |     -0.12 | Ambiguous ON
listener    |  20 |   0 |    0 |  0.56 |      0.94 |      0.00 |      1.00 |      0.16 |      0.95 |      1.00 |     -0.08 | Win ON
genie       |   0 |  20 |    0 |  0.09 |      0.80 |      0.00 |      1.00 |      0.19 |      0.95 |     -1.00 |      0.00 | Ambiguous ON
silencer    |   1 |  19 |    0 |  0.04 |      0.93 |     -0.82 |      1.00 |      0.17 |      0.95 |     -0.75 |     -0.12 | Ambiguous/Lose ON
careful     |  20 |   0 |    0 |  0.63 |      0.94 |     -0.02 |      1.00 |      0.15 |      0.95 |      1.00 |      0.27 | Win ON
random      |   1 |  19 |    0 |  0.10 |      0.88 |     -0.08 |      1.00 |      0.17 |      0.95 |     -0.74 |     -0.18 | Ambiguous/Lose ON
ALL PLAYERS ON TARGET
```
Spiral (`--report spiral --seed 1 --seeds 20 --years 70`): none 9.6 min median (20/20 in window), all 10.8 (19/20),
LimitOfChildren 10.7 (20/20), meddle 10.1 (20/20) – all ON TARGET.

Pressure (`--report pressure --seed 1 --seeds 20`, 5 s a card; ≈ 30 demands a run):
```
Speed   | Demands | per min | Missed | Busiest min | Open ≥1 | Open 0/1/2/3 (from minute 3)
Slow    |    30.6 |    2.54 |    0 % |         0 % |    75 % | 25 % / 47 % / 24 % / 4 %
Normal  |    30.1 |    3.32 |    0 % |         0 % |    78 % | 22 % / 49 % / 25 % / 3 %
Fast    |    31.6 |    6.86 |    0 % |         0 % |    91 % | 9 % / 47 % / 37 % / 6 %
Fastest |    31.4 |   13.50 |   65 % |        83 % |    99 % | 1 % / 34 % / 51 % / 14 %
PRESSURE OFF TARGET   (at 12 s a card: Normal 10 %, busiest minute 21 %, Fast 80 %, Fastest 90 %)
```
- **Known issue – pressure:** at 5 s a card nothing is missed below Fastest, so the §7 targets are OFF at Normal and
  Fast; they match a ≈ 12 s-a-card player. Kept as designed for the playtest (D87).
- ~~Known issue: the README screenshots show v0.1~~ – retaken in v0.3 G1 (the demand rail, the pixel-art world).
- **Next:** the 1a playtest – is juggling three cards stressful in a good way? Is 5 s a card right? Phase 1b only
  after it.

## v0.2 Phase 1a – playtest log (2026-11-21)
- **Built (D88):** a local, visible, switchable playtest log for the 1a playtest. New pure-C# project
  `src/Spg.Playtest` (recorder, analyzer, Markdown – no Godot, no Core); `godot/Scripts/PlaytestTap.cs` feeds it from
  events and changes (cards shown / hovered, Find, inspector, hovered house, board, answers with the click time,
  timeouts, drops, refusals, speed, powers, echoes, markers G / T / N) and writes
  `user://playtests/run-…-seed….json` + `.md` when the Verdict appears (or on quit). "● REC" in the top bar while it
  records; three optional 1–5 questions and a note beside the Verdict. Off: `[playtest] log=false` in `user://ui.cfg`
  or `--no-playtest-log`.
- **SimRunner:** `--report playtest --file <log> | --dir <folder>` (summaries, runs side by side, the pressure model's
  prediction for the player's own speed); `--report pressure --playtest-log <folder>` writes the latency player's runs
  as synthetic logs.
- **No game change:** no Core file touched; verdict, the four spiral reports, pressure and the seed-42 table are
  byte-identical before/after (D88).
- **Tests:** 417 (+30: recorder sequence, folding, click-time stamping, no clock in the library, JSON round-trip of
  every record type, future version refused, the analyzer on two handmade fixtures – percentiles, check detection,
  right/wrong split, timeout classes, load, busiest minute, pauses, markers, speed time, strangers not measurable,
  culture-invariant Markdown – and end to end: latency player 5 s / Normal / seed 1 → 5.0 s median and the model's
  missed share). SmokeTest: REC shown, a marker while paused lands in the log and the feed, the log parses with header,
  cards and end, the panel sits beside the Verdict and shows all its text at 1280×720, saved answers reach the log,
  and with the log off a whole run writes nothing. LongRun: three runs → three logs (reset, reset, quit), no leaks.
- **How to play the playtest and what to send back:** [docs/playtest-1a.md](playtest-1a.md).
- **Not measurable:** reading a card without hovering it, glances at the top bar (so strangers' checks), and why a
  pause was taken – the markers and the end-of-run answers carry that.
- **Next:** play the three runs, send the `.md` files or the `--dir` summary. Phase 1b only after that.

## v0.3 art spike – G0 (2026-12-05)
- **What:** a dev scene, `godot/Tests/ArtSpike.tscn` (+ `godot/Tests/Spike/`), that ticks a real Core run (seed 42, no
  commands) to 53 and to 408 people and draws that state read-only with the candidate CC0 packs and with today's art,
  at the game's map size. 15 shots in [docs/screenshots/v0.3-spike/](screenshots/v0.3-spike/); every §A5 row checked
  against the real files in [docs/art-inventory.md](art-inventory.md); [docs/credits.md](credits.md) lists the packs.
- **Decided (D90):** the Kenney Tiny family; default zoom = fit (×1.52) at 1280×720 and integer 2× at 1920×1080,
  nearest + 2D snapping on the map viewport only; crowd cap 6 per tile with one "+N" badge per cluster.
- **Gaps for G1–G3:** water, fire, smoke, lightning, sparkles, torches and children are not in the family – water is
  two generated tiles, effects are particles, children are adults at 75 %; one young-woman body (tint / palette swap).
- **Assets:** 0.32 MB under `godot/assets/` (budget 5 MB). The asset rule in CLAUDE.md / AGENTS.md / plan §0 is now
  "CC0 art only, with licence files and credits". Core, Main and the presentation scripts are unchanged; the verdict
  report is byte-identical to `claude/v0.3-design`.
- **Next:** G1 – the world (terrain tile layer, buildings, `SpriteCatalog`), after the owner reviews the shots.

## v0.3 G1 – the world in pixel art (2026-12-07)
- **What (D91):** the map is Kenney Tiny-family pixel art. `godot/art/catalog.json` + `SpriteCatalog` are the only
  map from a game thing to texture regions (78 keys, variant families, tints); a missing key stops Main's start and
  fails the SmokeTest. Terrain is three `TileMapLayer`s built once from `TownLayout` and the seed (grass with tufts and
  flowers, road, plaza and well, the generated river, a forest canopy with an irregular tree fringe, rocks, bushes);
  fields are furrows with one crop per column whose stage follows Core's season. Houses are 2 × 2 sprites on the plot
  (the plot is the door tile) with a roof tint per house, crowding red, lit windows at night and the red count; the
  building site has three stages; burned houses show burning, then as ruins, from `HouseBurned` (not saved – Core
  keeps no ruins); the stone chapel, the stockpile (0–6 crates by food per head) and the plaza. Ninja Adventure is
  removed; `godot/assets/` is 0.05 MB.
- **Pixel-exact at 1080p:** the map's `SubViewport` now renders at the window's physical pixels (it was 980 × 536
  stretched 1.5× at 1920×1080); nearest + 2D snapping on that viewport only, no project setting changed. In the
  1920×1080 shot 70,440 of 70,440 2 × 2 blocks of countryside are uniform – one art pixel = 2 × 2 screen pixels.
- **Zoom (D90 as built):** default = largest integer art zoom ≥ 2× that shows the valley, else fit (fit ×1.52 at
  1280×720, 2× at 1920×1080); the wheel steps 1×–4× plus fit around the cursor; panning is clamped to the valley.
- **Input:** clicks on any of a house's four tiles, hover, Find, the board's jump and villager selection go through
  `TileMapping`; the SmokeTest checks them at 1280×720 and 1920×1080, at fit and 2×, plus the catalog, the viewport
  size and rail/map overlap.
- **Screenshots:** [docs/screenshots/v0.3-g1/](screenshots/v0.3-g1/) – 50 and 400 people by day, 400 at 1920×1080
  (the proof), 400 at night, and the fire close-up as two 3× shots: a burning house (night) and the rebuild site on a
  burned plot. A fire only happens in a full town and its plot is rebuilt next, so seed 42 (and seeds 1–40) never
  show both in one frame. The README shots are retaken.
- **No game change:** Core and its JSON untouched; `--report verdict --seed 1 --seeds 20` and `--report spiral
  --seed 1 --seeds 20 --years 70` byte-identical to `claude/v0.3-g0`. Tests: 417 (unchanged); SmokeTest passes in
  51 frames; LongRun three runs, no leaks.
- **Next:** G2 – villagers (sprites, crowd cap and badges), not started.

## v0.3 G2 – the people in pixel art (2026-12-08)
- **What (D92):** villagers are Tiny Dungeon townsfolk from new catalog keys (`villager.man/woman/elder_man/
  elder_woman`, three props) chosen from Core's sex and life stage; children are their sex's adult at 75 %. One
  palette-swap shader recolours hair and clothes (never skin) from the villager id; the choice travels in the draw's
  modulate colour. They face where they walk, bob while moving, carry a hoe, hammer or loaf for gathering, building
  and eating, kneel (drawn lower) to worship and jitter in a riot. The selected villager has a yellow 1 px outline;
  the law-break flash is a red outline. People are y-sorted with houses and trees, in batched rows (no node per
  villager); people on a covered tile stand on its doorstep.
- **Crowds:** at most 6 drawn per tile (`people.crowdCap` in `catalog.json`); neighbouring capped tiles merge into one
  "+N" badge; clicking a capped tile cycles through everyone on it and the inspector shows "3 of 21 here". House
  counts and "+N" share one badge style at 14 px × the window scale (white, amber over capacity, red at 1.5×).
- **Frame time:** `Tests/Perf.tscn` (rendered, vsync off, seed 42 at 400+ people, 60 s per speed) – at 1×
  with 437 people the p99 is 8.9 ms at 1280×720 and 9.8 ms at 1920×1080 (G1's procedural people: 60 / 61 ms, average
  ≈ 49 ms); at 4× 12.6 / 13.2 ms (G1 54 ms), though at 4× the town falls apart within the window (474 → 0).
- **Export:** the Windows preset builds and runs (catalog and shader load, a world starts); builds not committed.
- **Screenshots:** [docs/screenshots/v0.3-g2/](screenshots/v0.3-g2/) – 50 and 400+ people by day at 1280×720, 400+
  at 1920×1080 (2×) and the plaza at 3× with its merged "+N". The README shots are retaken. (A 3× close-up was removed
  in D138: its ages were on the old scale.)
- **No game change:** Core and its JSON untouched; `--report verdict --seed 1 --seeds 20` and `--report spiral
  --seed 1 --seeds 20 --years 70` byte-identical to `claude/v0.3-g1`. Tests: 417 (unchanged); SmokeTest passes in
  55 frames; LongRun three runs, no leaks.
- **Next:** G3 – effects and emotes, not started.

## v0.3 G3 – effects and emotes (2026-12-10)
- **What (D93):** effects are pixel art from the catalog – Emotes Pack balloons and 16 generated 16 px tiles in the
  Tiny palette (no fire, bolt, sparkle, beam or torch exists in the family): Smite is a flickering bolt, a white
  flash and dust; Bless sparkles fall over the area; Inspire is a beam of light with rising motes; burning houses
  have flames, a glow and smoke, then a puff and smouldering smoke; rioters carry torches; a lost town turns grey
  and dark (a screen shader) with its empty houses as ruins; the prayer light is a stepped pixel glow under a "?"
  balloon; the selected villager has a pixel arrow.
- **Game time:** every effect runs on a presentation clock of game hours – faster at 4×, frozen while paused; a
  fire burns exactly as long as the house shows burning, and nothing of it is left once the plot is rebuilt.
- **Emotes:** only from what Core publishes or holds – "!" for a broken law, sad for a death in the household or
  next to it, anger for rioters, food for hunger, hearts for a new couple, music on the plaza, zZz over houses with
  sleepers, "?" for a prayer. At most 20 on screen (`people.emoteBudget`), violence > grief > anger > love >
  chatter, no overlaps, none over people hidden by the crowd cap; pooled (160), no allocation per frame.
- **Frame time:** `Tests/Perf.tscn` (rendered, vsync off, seed 42; each window starts at 441 people, year 60,
  not lost): p99 4.0 ms (1280×720) and 7.0 ms (1920×1080) at 1×, 4.4 / 5.2 ms at 4× (G2: 8.9 / 9.8 and 12.6 / 13.2 ms;
  target ≤ 16.7 ms). The town goes lost inside each window (seed 42 does by year 62), so lost-town drawing is measured
  too.
- **Export:** not recorded in G3 (this line was left as a placeholder); G4 re-checked the Windows export.
- **Screenshots:** [docs/screenshots/v0.3-g3/](screenshots/v0.3-g3/) – smite and bless + inspire at 3×, a burning
  house at night at 3×, a riot with anger and torches, the lost town at fit zoom, an emote sampler at 3×. The README
  shots are retaken.
- **No game change:** Core and its JSON untouched; the verdict and spiral reports are byte-identical to
  `claude/v0.3-g2`. Tests: 417 (unchanged); SmokeTest passes in 71 frames with six new checks; LongRun three runs, no
  leaks, pools bounded (particles peak 32 / 1024, emotes 10 / 160).
- **Next:** G4 – the UI in pixel art, not started.

## v0.3 G4 – the UI in pixel art (2026-12-10)
- **What (D94):** one Godot theme, `godot/art/ui_theme.tres` (the project theme), built from Kenney's Pixel UI pack:
  brown 9-slice panels, tan buttons (grey when disabled, brighter on hover, red for THE RESET), pixel toggles for the
  laws, pixel bars for Divine Power, chaos (coloured by band) and card countdowns, fold arrows for the legend and the
  board. 19 PNGs cut and scaled 2× by `tools/ui-art/make_ui_art.py`. No StyleBox is made in code any more.
- **Fonts:** KenPixel for numbers and short titles (top-bar values, section headers, badge numbers, the Verdict
  title); everything read as text stays in the default font at 14 px. Kenney Fonts has no mixed-case face, so no
  other font.
- **Reskinned, layout kept:** top bar, laws, Divine Powers and THE RESET, inspector, feed, demand cards, villager
  board, legend, Verdict, playtest end panel, tooltips. The top bar no longer clips: title and REC moved to the head
  of the side panel, and "TOWN LOST" replaces the chaos number and bar, so the widest bar is 1272 of 1280 px.
- **G3 leftovers:** music and heart balloons are hushed while the town is lost or a riot is on; `FxLayer.cs` is split
  into six small classes (smite, bless + inspire, fire, riot and lost shots byte-identical before and after); test
  scenes no longer write run archives into `user://runs` (the game also takes `--no-archive` / `--archive-dir`).
- **Frame time:** `Tests/Perf.tscn` (as D93, each window starts at 441 people, year 60): p99 4.2 ms (1280×720) and
  6.9 ms (1920×1080) at 1×, 4.6 / 4.8 ms at 4× – within 0.2 ms of G3 (target ≤ 16.7 ms).
- **Export:** the Windows preset exports cleanly (the theme and all 19 UI images packed); the build ran 600 frames
  with `--no-playtest-log`, exit 0, no error lines.
- **Screenshots:** [docs/screenshots/v0.3-g4/](screenshots/v0.3-g4/) – the game at 1280×720 and 1920×1080 with three
  cards running (one option too dear, greyed), the villager board with the inspector at 1920×1080, the Verdict with
  the playtest questions, the lost town (top bar fits, no music balloons). The README shots are retaken.
- **No game change:** Core and its JSON untouched; the verdict and spiral reports are byte-identical to
  `claude/v0.3-g3`. Tests: 417 (unchanged); SmokeTest passes with seven new checks (theme, disabled look, labels fit at
  1280×720 and 1920×1080, widest top bar, Verdict titles, hushed balloons, no run archives); LongRun three runs, no
  leaks.
- **Next:** v0.3 is complete; Part B (villager interactions through ties) waits for its own brief.

## v0.2.1-preview – fixes from the v0.2-preview QA pass (2026-12-13)
QA's bugs are on `qa/v0.2-preview` (`qa/v0.2-preview/bugs.md`); none was S1/S2. Every fix has a regression check that
was written first and failed on the old code.
- **B01 (D97):** a fresh clone passes `tools/verify.sh` on its first run. Cause: Godot loads `gui/theme/custom` before
  the first import, so the pixel theme's textures failed to load. The setting now names an empty theme, and Main
  merges the pixel theme into it. New `tools/verify-fresh.sh` runs verify once in a fresh `git worktree` and then
  requires the worktree to still be clean. It failed at `73bb1ae` (40 `ERROR:` lines) and passes now. The SmokeTest
  checks that Godot's tooltip window draws the pixel theme; `Screenshot -- --tooltip` matches QA's K12 shot.
- **B04 (D98):** `Simulation.IssueWhilePaused` replaces `ApplyPendingCommands`. Only commands *issued* while paused
  are refused; an answer given while time ran is applied at the next tick. 6 new Core tests (`PauseCommandTests`).
- **B05 (D99):** "Begin a new world" runs at 1×. **B08 (D100):** an open tooltip follows a pause flip. Both are
  SmokeTest checks.
- **B03 (D102):** the playtest log is off unless the launch passes `--playtest-log`; `ui.cfg` no longer turns it on.
  Covered by `PlaytestSwitchTests` and a SmokeTest check. **B07 (D103):** design §2.6 says a card keeps its slot.
- **B06 (D101):** `Counted.Of` for every printed count; `CountedTests`. **B10:** README and the release README.txt
  template (`tools/release/README.txt`).
- **B11 (D104):** the window can't be made smaller than 1280×720; SmokeTest check.
- **B02, B09, version (D105, D106):** version 0.2.1 everywhere (`VersionTests`); `*.import` files stay LF;
  `tools/release.sh <tag>` builds both zips from a clean worktree of an annotated tag. It checks each assembly's
  informational version against the tag's commit and adds LICENSE, CREDITS, and the Godot and .NET notices.
- **Tests:** 441 Core tests (417 before this pass: +6 pause, +10 counts, +5 playtest switch, +3 version).

## v0.3 I1 – ties you can see (2026-12-22)
- **Core:** `Tie`, `Acquaintance` and `Grief` on the villager (saved with the town). `TieSystem` forms and fades
  friendships and lets friends chat; `MourningSystem` costs the bereaved happiness and work and sends each to the temple
  once. Grudges are modelled and capped only; what causes them comes with I2. All numbers are in `balance.json` → `ties`.
- **View:** lines from the selected villager (green friends, red grudges, gold family) with a legend row, a Ties section
  in the inspector, a ties column on the board, balloons for chatter and mourning.
- **SimRunner:** `--report social`. **Tools:** `Screenshot -- --ties | --mourning`, `Perf -- --select`.
- **Gate** (20 seeds, 42..61; before = 157e2e1):

| Check | Target | Before | After |
| --- | --- | --- | --- |
| Spiral, no laws | 8–12 min | 9.6 min (20/20) | 9.4 min (20/20) |
| Spiral, all laws | 8–12 min | 10.6 min (19/20) | 10.8 min (19/20) |
| Collapse | same in kind | 2.4 min (20/20) | 2.3 min (20/20) |
| Verdict players | all on target | all | all |
| Pressure, missed at ¾×/1×/2×/4× | same (off target since D87) | 0/0/0/65 % | 0/0/0/64 % |
| Friends per grown-up, median | 2–3 | – | 2 |
| Loners | 10–25 % | – | 16 % |
| Hubs (4 friends) | 10–35 % | – | 16 % |
| TieSystem + MourningSystem per game day at 500 | < 1 ms | – | 0.60 ms (0.53 + 0.07) |
| p99 frame 1280×720, nobody selected | ≤ 7 ms | 4.01 ms | 4.25 ms |
| p99 frame 1920×1080, nobody selected | ≤ 10 ms | 7.03 ms | 4.28 ms |
| p99 frame 1280×720, villager selected | ≤ 7 ms | – | 5.37 ms |
| p99 frame 1920×1080, villager selected | ≤ 10 ms | – | 5.42 ms |

- Frame times are medians of three 60 s runs at 1× with 440+ people. Single runs jump by up to 3 ms: before, 1920×1080
  gave 7.04, 4.12 and 7.03, so the lower figure after is not a gain. With a villager selected, one run at 1280×720 was
  6.96 ms, right at the limit. Those selected runs were made before the faster lookups (D109).
- `DeathSystem` spends up to 0.2 ms more per game day on mourning and ending ties, outside the 0.60 ms.
- **Next:** I2, the god's acts ripple (needs its own brief).

## v0.3 I2 – the god's acts ripple (2026-12-23)
- **Core:** `TaleSystem` (who saw it, and what they tell their friends the next morning), `FeelingSystem` (resentment and
  fear, given back exactly), `QuarrelSystem`, `GrudgeRules` and `FeudRules`. Trials can have an accuser, who may lie, and a
  friend's plea. Two new cards: `ConfessionKind` and `FeudKind`. Numbers are in `balance.json` → `ties` and `demands.json`.
- **View:** "!" over witnesses, "…" from friend to friend, anger and a scuffle puff, feed lines, the new cards, and their
  facts at the top of the inspector. Find is no longer cut off on cards with three options.
- **SimRunner:** `--report ripple`, `--report cards`, two judges in `--report verdict`, grudges and feuds in
  `--report social`. **Tools:** `Screenshot -- --card <kind> | --balloons <kind>`, `Perf -- --laws`.
- **Gate** (20 seeds each; before = I1 on 42..61; tuned on 42..61 and 200..259, confirmed on 100..119, never tuned on):

| Check | Target | Before (I1) | After, 42..61 | After, 100..119 |
| --- | --- | --- | --- | --- |
| Spiral, no laws | 8–12 min | 9.4 min (20/20) | 9.4 min (20/20) | 9.7 min (20/20) |
| Spiral, all laws | 8–12 min | 10.8 min (19/20) | 10.9 min (18/20) | 10.7 min (20/20) |
| Collapse | same in kind | 2.3 min (20/20) | 2.3 min (20/20) | 2.4 min (20/20) |
| Verdict players | all on target | all | all | all |
| Fact-checker, answered right | ≥ 70 % | – | 100 % | 100 % |
| Always-harsh, answered right | ≤ 30 % | – | 8 % | 9 % |
| Cards with a right answer | report only | – | 45–46 % | 44–46 % |
| Ripple, no laws, year 30 / 45 | ≥ 3× | – | 13.8× / 4.4× | 11.0× / 5.8× |
| Ripple, all laws, year 30 / 45 | ≥ 3× | – | 22.7× / 7.5× | over 3× (loner costs 0) / 7.0× |
| Average hub / loner, no laws, year 30 / 45 | report only | – | 5.0 / 1.7 | 3.7 / 1.5 |
| Pressure, missed at ¾×/1×/2×/4× | same (off target since D87) | 0/0/0/64 % | 0/0/0/64 % | 0/0/0/63 % |
| Cards per run in the pressure report | same | 30.2–31.2 | 30.5–31.8 | 30.8–32.1 |
| Median friends, no laws / all laws | 2–3 | 2 / 2 | 2 / 2 | 2 / 2 |
| Loners, no laws / all laws | 10–25 % | 16 / 13 % | 16 / 12 % | 15 / 12 % |
| Hubs, no laws / all laws | 10–35 % | 16 / 19 % | 16 / 19 % | 17 / 20 % |
| All v0.3 systems per game day at 500, all laws | ≤ 2 ms | – | 1.85 ms | 1.81 ms |
| False share of accusations | ~25 % | – | 32 % of 84 | 20 % of 121 |

| Frame time p99, median of three 60 s runs, 440+ people, one selected | Target | Before (I1) | After, no laws | After, all laws |
| --- | --- | --- | --- | --- |
| 1280×720 | ≤ 7 ms | 4.66 ms | 4.50 ms | 4.83 ms |
| 1920×1080 | ≤ 10 ms | 4.72 ms | 4.79 ms | 4.93 ms |

- One 1920×1080 run with all laws was slower throughout (7.20 ms, average 6.90 ms at a steady 145 fps); the other two were
  4.62 and 4.93 ms.
- **False accusations** vary a lot between sets of 20 seeds. Over 846 accusations on four sets the share is 24 %.
- **Card mix**, all laws, 70 years (42..61 / 100..119): prayers 43 / 41 %, strangers 11 / 11 %, trials 14 / 12 %, accused trials
  12 / 17 %, confessions 14 / 14 %, feuds 7 / 6 %. Social cards are 32 / 37 % of all. Seeds with one: accused trial 19 / 20,
  confession 20 / 20, feud 19 / 18.
- **Grudges** with all laws at years 30 / 45 / 60 (100..119): 0.05 / 0.12 / 0.17 per grown-up, 0.2 / 1.1 / 6.1 feuds in a
  town, 0.6 / 6.7 / 7.4 quarrels and 0 / 0.1 / 9.9 fights a year. Without No Stealing there are practically none.
- **Close to a limit:** the time budget (1.81–1.85 of 2 ms) leaves I3 about 0.15 ms. Two of the 40 towns under all laws did
  not spiral within 70 years, one of 20 before.
- **Next:** I3 (needs its own brief).

## v0.3 F1 – the feel pass (2026-12-23)
A friend's 14 minutes with the game: people "very fast and rough even at 3/4x", "in the void" zoomed out, Welcome "feels
like nothing happened", Rest Day looks like they "are suffocating", an "underwhelming" Ambiguous Verdict. This phase changes
how the game looks and feels, not its rules (D115–D121).

- **Clock:** 35 % slower (4.55 ticks a second at 1×). Spiral 14.5 minutes without laws and 16.9 with all (was 9.4 / 10.9),
  collapse 3.6 (was 2.3), all 20/20 seeds on target. The first card comes after 3.2 minutes (was 2.1), with all laws 3.5
  (was 2.3).
- **Walking:** about 3 tiles a second, easing in and out; trips are skipped, not sped up.
- **No void:** meadow, forest and river to the edge of every view from 720p to 3440×1440.
- **Newcomers** wait by the road, walk in, or walk off; raiders run in from there.
- **Laws:** a burst on decree and repeal, music and hearts on Rest Days and at worship, one line under each active law, at
  most 5 "!" at once.
- **The ending:** the empty valley, the lines one by one, then the outcome with its own look; at most 10.3 s, skippable.
- **Fixed on the way:** cards stayed too wide after a 21:9 window shrank; "zZz" hung over the houses of an emptied town.

### What each answer shows on the map
Within one second at 1×, wherever the person is; at home they are shown at the door for 8 game hours.

| Card or power | Answer | What you see |
| --- | --- | --- |
| Prayer (house) | Grant | heart and sparkles over who prayed; builders' dust at the new house (new) |
| Prayer (food) | Grant | heart and sparkles over who prayed (new) |
| Prayer (repeal) | Grant | heart and sparkles over who prayed, the repeal light over the town (new) |
| Prayer | no answer | sad balloon over who prayed, the same for a need and a whim (new) |
| Trial | Punish | the smite: bolt, red flash, shake; witnesses "!" |
| Trial | Pardon | heart and sparkles over the accused (new) |
| Trial | the town, calm | sad balloon over the accused (new) |
| Trial | the town, a mob | dust where the accused stands, anger over up to 5 around them (new) |
| Strangers | Welcome | hearts and sparkles over each at the road, then they walk in (new) |
| Strangers | Turn away | sad balloons, they walk back into the forest (new) |
| Strangers | the town | either of these, or both when half are let in (new) |
| Strangers, later | raid | angry raiders run in from the road, dust at the stockpile, run off (new) |
| Confession | Absolve | heart and sparkles over who confessed (new) |
| Confession | Punish | the smite |
| Confession | Penance | sad balloon (new) |
| Feud | side with one | heart and sparkles over the favoured, anger over the other (new) |
| Feud | Peace | heart and sparkles over both (new) |
| Feud | they fight | anger over both at once (new); dust when they meet |
| Bless | – | golden sparkles falling over the area |
| Smite | – | bolt, red flash, shake; witnesses "!" |
| Inspire | – | a green beam and rising motes |
| Law | decree / repeal | a light spreading / drawing back over the town, sparkles rising / falling (new) |
| THE RESET | – | everyone is gone, two seconds of empty valley (new), then the Verdict |

### Gate
| Check | Target | Before | After |
| --- | --- | --- | --- |
| `TownState`, 20 seeds × no laws / all laws, untouched and played, 90 years | identical | – | 80 of 80 identical |
| Walking time above 5 tiles/s at 1×, years 20 / 45 | < 1 % | 52.6 / 59.8 % | 0 / 0 % |
| … at 3/4×, years 20 / 45 | – | 40.6 / 47.0 % | 0 / 0 % |
| Top speed at 1× | ≤ 5 tiles/s | 48.7 | 4.7 |
| p99, 411–475 people, one selected, 720p, median of 3 | ≤ 7 ms | 4.75 | 4.96 |
| p99, 1080p | ≤ 10 ms | 6.94 | 4.96 |
| p99, farthest zoom, 720p / 1080p | ≤ 7 / ≤ 10 ms | – | 5.67 / 5.70 |
| SmokeTest | 10 in a row | – | 10 of 10 |
| Spiral, collapse | on target | 9.4 / 2.3 min | 14.5 / 3.6 min, 20/20 seeds |
| Verdict, ripple, cards reports; social | unchanged | – | identical; social differs only in its ms timings |
| Cards missed at Slow / Normal / Fast | 0 % | 0 / 0 / 0 % | 0 / 0 / 0 % |
| Cards missed at Fastest | may fall | 64 % | 19 % |
| A card open at Normal | ≥ 70 % of the time | 73 % | **68 %, off target** |

The pressure report was off target before (D87); the 70 % line is newly missed: a slower clock with the same cards gives a
quieter town. The target was not loosened.

### Still rough
- At night many people are still in the fields or on the way: a day is 5.3 seconds, a walk across town 5 to 7.
- They walk straight across plots and past houses; there is no path-finding.
- In a town of 200 or more the plaza is a dense crowd, and "zZz", counts and balloons overlap there.
- Raiders need about 5 seconds to reach the stockpile, while the feed reports the raid at once.
- Strangers stand quite still while they wait, and up to 6 of them in a small clearing overlap.
- At the farthest zoom the house counts and prayer marks are bigger than the houses they belong to.
- A freshly decreed Rest Day says "Happier." before anyone is.

## v0.3 I3 – the town shapes itself (2026-12-23)
- **Core:** `InfluenceSystem`, `CharitySystem`, upbringing in `AgingSystem`, `RingleaderSystem`, `ProphetSystem`, one definition of
  the roles in `Roles`. Two cards: `RingleaderKind`, `ProphetKind`. `BlessVillagerCommand`, `InspireVillagerCommand`. The town-wide
  wave of defiance is only a backstop from chaos 90.
- **View:** the deciding facts of both cards under the name, "Raised by", "Influenced by", R and P on the board, bread and anger
  passing between friends, "!" over the prophet, a riot where it began, Shift for one villager.
- **Card facts:** the smoke test checks nine cards with all four laws on: every deciding fact shows without scrolling at 1280×720.
- **SimRunner:** both judges answer the new cards; the card report has targets; the social report counts prevented thefts.
- **Gate** (20 seeds each; before = F1 on 42..61; after = seeds never tuned on):

| Check | Target | Before (F1) | After, 600..619 | After, 700..719 |
| --- | --- | --- | --- | --- |
| Spiral, no laws | 12–19 min | 14.5 min (20/20) | 14.8 min (20/20) | 15.1 min (20/20) |
| Spiral, all laws | 12–19 min | 16.9 min (20/20) | 16.3 min (20/20) | 16.9 min (20/20) |
| Collapse | all seeds | 3.6 min (20/20) | 3.6 min (20/20) | 3.6 min (20/20) |
| Verdict players | all on target | all | all | all |
| Fact-checker, answered right | ≥ 70 % | 100 % | 100 % | 100 % |
| Always-harsh, answered right | ≤ 30 % | 8 % | 25 % | 29 % |
| Ripple, no laws, year 30 / 45 | ≥ 3× | 13.8× / 4.4× | 34.8× / 5.1× | 22.8× / 4.1× |
| Ripple, all laws, year 30 / 45 | ≥ 3× | 22.7× / 7.5× | 20.2× / 6.0× | 21.3× / 6.2× |
| Friends, loners, hubs | §B4 | on target | on target | on target |
| Thefts prevented, all laws / none | ≤ 20 % | – | 3.9 / 1.2 % | 2.3 / 0.7 % |
| Social cards after year 20, all laws | 30–50 % | 32 % | 41 % | 37 % |
| Seeds with the rarest new kind | ≥ 15 of 20 | – | 18 (ringleader) | 16 (prophet) |
| Prophets' claims that are true | 40–60 % | – | 43 % of 44 | **68 % of 28** |
| All v0.3 systems per game day at 500, all laws / none | ≤ 3 ms | 1.92 / 0.92 ms | 1.67 / 1.16 ms | 1.66 / 1.14 ms |
| Pressure | off target since D87 | off | off | off |

- **Prophets' claims:** a set of 20 seeds has only 28–44 claims, so single sets land outside 40–60 % by chance (68 % and 30 % in two
  of five). Over the five untouched sets together it is 47 % of 180, and 2,000 claims in a unit test are within 46–54 %.
- **Always-harsh** is close to its limit by design: whoever denounces everything is right about every false claim (D126).

| Frame time p99, median of three 20 s runs, 420–457 people, one selected | Target | Before (F1) | After, no laws | After, all laws |
| --- | --- | --- | --- | --- |
| 1280×720 | ≤ 7 ms | 5.44 / 5.23 ms | 5.48 ms | 5.34 ms |
| 1920×1080 | ≤ 10 ms | 5.47 / 5.45 ms | 5.69 ms | 5.33 ms |

(Before: no laws / all laws. With all laws the town now tipped into chaos 17 s into each 20 s run.)

| Cards, 70 years | All laws, before (42..61) | All laws, 600 / 700 | No Stealing alone, 600 / 700 | No laws, 600 / 700 |
| --- | --- | --- | --- | --- |
| Prayer | 43 % | 37 / 38 % | 60 / 58 % | 82 / 82 % |
| Strangers | 11 % | 10 / 10 % | 11 / 12 % | 13 / 13 % |
| Trial | 14 % | 12 / 15 % | 7 / 9 % | – |
| Accused trial | 12 % | 9 / 7 % | 1 / 1 % | – |
| Confession | 14 % | 11 / 12 % | 1 / 1 % | – |
| Feud | 7 % | 8 / 7 % | 4 / 4 % | – |
| Ringleader | – | 7 / 7 % | 12 / 9 % | – |
| Prophet | – | 6 / 4 % | 4 / 5 % | 5 / 5 % |

- **Prayers gave up some room too:** 43 % → 37–38 % of the cards (the total count is unchanged). The new kinds were meant to take
  it only from other social cards.
- **Tuned:** influence from ⅓ to 8 % of the gap (D124), the card weights (D128), the clique rule (D125). Nothing is switched off.
- **Screenshots:** [ringleader](screenshots/v0.3-i3/ringleader.png), [clique](screenshots/v0.3-i3/clique.png),
  [prophet](screenshots/v0.3-i3/prophet.png), [board](screenshots/v0.3-i3/board.png).

## v0.3 – QA fixes (B01–B06, N01, N02) (D129–D131)
Every test below was seen failing on the old behaviour first.

| Bug | Cause | Fix | Test |
| --- | --- | --- | --- |
| **B01** a trial's facts change while its card is open | the inspector read the live villager, the ruling counted breaks during the countdown | the `Trial` stores the whole case when the card opens; inspector and ruling read only that | `CardFactsTests` (every card kind but the prayer to lift a law, three moments, with and without another break), `ACase_IsFixedWhenItOpens_…`, `AFactChecker_WhoTakesTenSeconds_…`, smoke test (`CardFacts`) |
| **B02** dust between two people up to 15 tiles apart | each hurried to their own place, the dust came halfway between | `Meetings`: one goes to the other, dust only within 2 tiles, none after 24 h | smoke test (`CheckFights`: 15 tiles apart, and too far) |
| **B03** years one behind the top bar | three places counted from 0 | `GameClock.YearNumber` | `TheYearThePlayerReads_StartsAtOne`, smoke test |
| **B04** four law letters under the dot and the scroll bar | 64 px for what needs 86 | board 24 px wider, the name keeps its 118 px | smoke test (`CheckBoardFits`) |
| **B05** "Villager 8 is not alive." in the feed | the reason carried the id | the name if known, else nothing; a decree says the law's name | `APowerOnSomeoneWhoJustDied_…`, `ADecreeThatChangesNothing_…` |
| **B06** "the Oakess" | "s" was added in the JSON template | `Surnames.Plural` | `ASurnameEndingInS_…` |
| **N01, N02** ● REC "in the top bar", log "when the Verdict appears" | old wording | README, release README, playtest-1a | – |

**The late fact-checker** (answers after 10 s at 1×; right on trials / on all cards that have a right answer):

| Seeds, laws | Before | After |
| --- | --- | --- |
| 900–999, all four laws | 65 % (40/62) / 97 % | 100 % (64/64) / 100 % |
| 900–999, the steward's two laws | 78 % (18/23) / 99 % | 100 % (20/20) / 100 % |
| 1100–1119, all four laws | 79 % (11/14) / 98 % | 100 % (13/13) / 100 % |

**Fights at 1×, years 15–75, all laws** (without laws these towns have none):

| Seed | Fights | With dust | Farthest fighter from the dust, before | After |
| --- | --- | --- | --- | --- |
| 1002 | 35 | 32 | 9.1 tiles | 0.5 |
| 1014 | 277 | 253 | 13.1 | 0.8 |
| 1105 | 1 | 1 | 2.1 | 0.4 |
| 1110 | 362 | 330 | 10.7 | 1.0 |
| 1115 | 82 | 76 | 7.9 | 0.4 |

**Gate, seeds 1100–1119:** spiral median 14.6 min without laws (13.8–16.3) and 16.1 with all (14.6–18.2), 20/20 in the window
each; collapse 3.7 min, 20/20; every verdict player and fact-checker on target; always-harsh 23 %; ripple 8.3×/8.8× without laws,
11.9×/3.5× with all; social cards 42 %. Without any answered card the 40 towns (no laws / all laws) are identical to before in
every saved field except the new facts of a trial and the spelling of surnames.

**Fixed right after, not from these fixes:** now and then a Godot run logged "Handle is not initialized" (3 of 100 smoke tests).
`MapBadges._Draw` looked up its font on every draw, which loads the theme each time, and Godot's C# glue sometimes tripped over
it. The font is now kept in a field, as in the other views: 0 of 200 smoke tests.

## v0.3 – ages, law lines, the prophet card (D133–D135)
- **Ages:** people come of age at 18 (was 11); children grow up faster than the calendar. New tests: the curve, what the validator
  refuses, and six towns of 60 years checked every hour for anyone under 18 who is an adult, has a partner or child, stands trial,
  or is a ringleader or a prophet. All seen failing on the old behaviour first, as were the law line and the card.
- **Towns unchanged:** seeds 1300–1319, without laws and with all laws, up to 100 years: every event and the whole saved state once
  a day are identical to `e18543c`. Left out: the age in `VillagerDied`, which is an age shown, and the prophet card's new words.
- **Law lines** say who keeps a law; the longest needs 261 of 276 px at 1280×720.
- **The prophet card** says it is the prophet and what each answer means; the longest name and act fit the card (321×132 px).
- **Legend:** one more row ("Children grow up faster than the calendar"). With legend and villager board both open at 1280×720 the
  board shows two rows instead of three.
- **Screenshots:** the four in [docs/screenshots/v0.3-i3/](screenshots/v0.3-i3/) are retaken: two showed an adult of 14, the board one of 16,
  the prophet's the old words. No other picture shows an adult under 18, but those from before today show ages on the old scale (an
  adult there is 7 years older now).

Reports on seeds 1100–1119, `e18543c` → now: identical in every number but the timings.

| Report | Result |
| --- | --- |
| Spiral | median 14.6 min without laws (13.8–16.3), 16.1 with all (14.6–18.2), 20/20 in the window each |
| Verdict | every player and fact-checker on target; always-harsh 23 % |
| Collapse | median 3.7 min (3.3–4.4), 20/20 |
| Social | on target without laws and with all; charity prevents 0.8 % / 3.7 % of thefts |
| Cards, `--years 100` | all laws: social cards 41 % of 700, every kind in ≥ 17 of 20 towns, 53 % of claims true |

## v0.3 – what the Verdict says of smiting and rulings (D136–D138)
- **Mercy:** innocent and guilty in one reason, the innocent first. **Conscience:** right, wrong and neither, without the zeros.
  Ten new or changed test cases, all seen failing on the old texts first.
- **It fits:** the smoke test fills the Verdict with the longest reason of five criteria, three-digit numbers, the longest law, title
  and closing lines: 642 of 720 px high at 1280×720, three texts wrap, nothing cut.
- **No score changes:** the verdict report on seeds 1100–1119 is identical to `a30c4cd`.
- **Screenshots:** the G2 close-up is gone. The other old pictures stay: nobody in them has more children than fits an adult at 18.

## v0.3 – a smite's guilt counts a year (D139, D140)
- **One rule:** a smite is guilty if its target broke a law within a year (`divinePower.smiteGuiltYears`), counted as the inspector
  counts "this year". The board's red dot and its tooltip follow it. Thirteen test cases failed on the old rule and texts first.
- **Verdict texts:** "had broken no law in over a year", or "had broken no law" if none of them ever did.
- **The inspector:** with all four laws on at 1280×720 "· N this year" was below the fold for anyone without an open case. It now
  follows the needs. The smoke test's "all laws on" check ran without the law lines, because they fill in on a tick and it runs
  paused; it shows them now.
- **Towns unchanged without a smite:** seeds 1500–1519, no laws and all laws, up to 100 years: every event and the whole saved state
  once a day are identical to `b1df50f`.
- **Verdict report, seeds 1100–1119:** all on target, no outcome moved. Mercy: silencer −0.75 → −0.68 (its score 0.05 → 0.06), random
  −0.10 → −0.12.

## v0.3 – audit fixes (D141, D142)
Six independent audits of `ec61d8c`; only what was checked against the code is fixed. No new features, no balance changes.
- **Prayers:** the inspector shows "When they prayed: …" under the name, the facts the prayer is judged by. The live home and law
  breaks stand lower down. Ten Core test cases and the smoke test's card check failed first.
- **Read 10 s after the card opened** (seeds 1100–1159, all laws, unanswered), the facts matched the judgment: house prayers 233 of
  314 before and all 314 now, repeal prayers 375 of 389 before and all 389 now. Read at once they always did.
- **Failed saves:** the playtest panel says "Could not save" at the Verdict and after Save answers; the smoke test makes both fail.
  A run summary that can't be written is removed again (no test: a failing `StoreString` can't be staged).
- **Deleted:** the G0 art spike (its screenshots stay), `GrantPetitionCommand` and eleven members without a caller.
- **Small ones:** `release.sh` verifies in a fresh worktree first and ignores its own folders; numbers look the same on every
  machine; the smoke test may take 1200 frames; an unknown `--report` is refused.
- **Towns unchanged:** seeds 2000–2019, no laws and all laws, 70 years: every event and the whole saved state once a day are identical
  to `ec61d8c`, apart from the words of `Petition.Detail` and the three facts D141 adds to it. 809 tests.
- **Reports, seeds 1100–1119:** verdict, cards, ripple, spiral, collapse and minutes are byte-identical to `ec61d8c`. Pressure moved
  with D141 (its player answers after a delay) and stays off target, as before.
- **Left for a session that reruns the balance reports:** a pair with mutual grudges counts twice an hour in `QuarrelSystem`; a father
  who remarries leaves his children behind (`HousingSystem`).
- **Known:** the smoke test's check of the ending can fail when the machine is busy: it needs a frame before the first line shows.

## Top 5 ideas for the next iteration
1. **Meta-progression from `RunSummary` history.** Read `user://runs/*.json` at the start of a run and unlock
   things from past Verdicts (e.g. a merciful god starts with more faith; a tyrant's towns start more obedient but
   resentful). Implement as `GameConfig` modifiers + optional extra systems.
2. **Area Smite and visible omens.** Smite a small area (collateral innocents are judged harshly) and show
   lightning/omens so the player *feels* the cost; pairs with a Mercy reason "N bystanders died".
3. **Villager memory & grudges.** Families of the smitten lose faith and obedience and become more likely to break
   laws – the god's own actions feed the spiral, which makes Restraint a real strategy, not just a score.
4. **Late-game "lost town" phase.** After `TownLost`, factions form, people leave, a rival cult appears; give the
   player something meaningful to choose between suffering on and resetting (the Timing criterion already cares).
5. **Readable feedback without revealing the score.** A chronicle/timeline screen after the Verdict that links each
   reason to the moments in the `ActionLog` that caused it (e.g. click "You smote 14 people…" → see them), plus a
   HUD tally of births and laws broken during play.

## Known issues
- Godot prints an ALSA `ERROR:` line when run with a real display but no sound card (e.g. under Xvfb). Not
  present in `--headless` runs, and harmless; on Windows it does not occur.
- Spiral timing is measured for scripted play styles; a human who blesses constantly *and* keeps Limit of
  Children on may still take longer than 25 minutes. That is acceptable (the run still spirals) but worth
  watching in playtests.
- Balance and pacing tests run real simulations (~15 s of the test suite).
- Wellbeing was negative in most runs; with the housing fix it is closer to zero (seed 42: −0.07). The Verdict
  weights were left unchanged on purpose and should be revisited after a playtest.
- The Limit-of-Children-only strategy still has the occasional seed above 25 minutes (18/20 in the window after the
  housing fix).
- After the housing fix the mid-game (minutes ~10–16) is calm – chaos ~16–22, happiness ~70 – before the late climb;
  if playtests find it dull, tune `work.builderGrowthExponent` / `work.houseCost` or `needs.crowdingUnhappinessPerPerson`
  (`maxBuilders` was replaced in playtest round 3, D63).
