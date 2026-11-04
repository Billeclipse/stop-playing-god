# Progress

| Milestone | Status |
| --- | --- |
| M1 – Scaffold | ✅ done |
| M2 – Core simulation | ✅ done |
| M3 – Laws, chaos & divine powers | ⏳ next |
| M4 – Judgment | – |
| M5 – Godot presentation | – |
| M6 – Balance & polish | – |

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

## Known issues
- none
