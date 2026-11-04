# Progress

| Milestone | Status |
| --- | --- |
| M1 – Scaffold | ✅ done |
| M2 – Core simulation | ✅ done |
| M3 – Laws, chaos & divine powers | ✅ done |
| M4 – Judgment | ✅ done |
| M5 – Godot presentation | ✅ done |
| M6 – Balance & polish | ⏳ next |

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

## Next (M6 – balance & polish)
- Tune so a typical run spirals in 15–25 real minutes at 1x (currently chaos passes 75 around in-game year
  45–50 ≈ 27–30 min at 8 ticks/s – slightly slow; either raise `TicksPerSecondAt1x` to ~10 or speed growth).
- Divine Power is scarce early (≈ 1–2 acts per in-game year) – consider a higher base regen.
- Fix the Restraint wording next to many smites; consider a "births" counter and law-break tally in the HUD.
- List the top 5 ideas for the next iteration.

## Known issues
- Godot prints an ALSA `ERROR:` line when run with a real display but no sound card (e.g. under Xvfb). Not
  present in `--headless` runs, and harmless; on Windows it does not occur.
- Restraint's "low" wording ("the town mostly ran itself") can appear next to many smites when the overall
  intervention *rate* is still low; Mercy carries that judgment. Polish candidate for M6.
