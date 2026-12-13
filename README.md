# STOP PLAYING GOD!

Proof of concept: a god sim where the town always spirals out of control – and you only learn *after* the run
whether you were a good god. See [`docs/plan.md`](docs/plan.md) for the full design and
[`docs/progress.md`](docs/progress.md) for status. Latest release:
**[v0.2.1-preview](https://github.com/Billeclipse/stop-playing-god/releases/tag/v0.2.1-preview)** (Windows and Linux
zips; fixes from the v0.2-preview QA pass, see [`docs/decisions.md`](docs/decisions.md) D97–D106).

**Next: v0.2 – pressure and the roguelike loop** ([`docs/design-v0.2.md`](docs/design-v0.2.md)). Everything the
town asks of its god – prayers, trials, strangers at the gate – goes through one demand queue and up to three cards
with countdowns. Phase 1a (pressure) is built and waits for a playtest – with a local playtest log you switch on with
`--playtest-log` ([`docs/playtest-1a.md`](docs/playtest-1a.md)); Phase 1b (codex, revelations) comes after it.

**v0.3 – the look** ([`docs/design-v0.3.md`](docs/design-v0.3.md)) is built: G1, the world in CC0 pixel art (D91),
G2, the people (D92), G3, effects and emotes (D93), and G4, the UI (D94).

## Screenshots
The world and its people are CC0 pixel art from Kenney's Tiny family (Tiny Town, Tiny Farm, Tiny Dungeon), mapped to
game concepts in one place, `godot/art/catalog.json` (D91, D92): villagers are Tiny Dungeon townsfolk with clothes and
hair recoloured per person by a shader, children at 75 %, at most six drawn per tile with one "+N" badge per crowded
cluster. Effects (D93) are pixel art too and run in game time: a lightning bolt for Smite, falling sparkles for
Bless, a beam of light for Inspire, fire and smoke on burning houses, torches in a riot, a grey palette for a lost
town, and Emotes Pack balloons over people for what Core reports (a broken law, grief, anger, hunger, love, music at
the plaza, sleep, prayer) – at most 20 at once, the most important kept. The UI (D94) is Kenney's Pixel UI pack
through one Godot theme – brown panels, tan buttons that turn grey when disabled, pixel toggles and bars – with
KenPixel for numbers and short titles and a plain readable font for everything you read. All from seed 42 at
1280×720, taken with the screenshot helper (see the end of this file); more in
[docs/screenshots/v0.3-g1/](docs/screenshots/v0.3-g1/) (the world, a pixel-exact 1920×1080 shot),
[docs/screenshots/v0.3-g2/](docs/screenshots/v0.3-g2/) (the people, close-ups at 3×) and
[docs/screenshots/v0.3-g3/](docs/screenshots/v0.3-g3/) (smite, bless and inspire, a fire at night, a riot, the lost
town and an emote sampler) and [docs/screenshots/v0.3-g4/](docs/screenshots/v0.3-g4/) (the UI at 1280×720 and
1920×1080, the board, the Verdict with the playtest questions, the lost town).

**The valley early on (year 32).** Eleven houses around the chapel and the plaza, fields on both sides, the forest and
the river beyond. Four strangers ask to settle – the god answers from the card below the map.

![The valley with eleven houses, fields, forest and river, and a strangers card below the map](docs/screenshots/prayer.png)

**The villager board (V) and the inspector (year 42).** Everyone in town, sorted by laws broken, with each one's
mood; the selected villager's needs and traits on the right; two prayers wait below the map.

![The villager board on the left and a villager's details in the right panel](docs/screenshots/board.png)

**The valley is full (year 59).** Every plot is built on, houses are over capacity (red walls, red counts), the
plaza is so crowded that its people merge into a "+N" badge, three prayers for food at once and chaos at 61.

![A full valley with crowded red-walled houses and three prayer cards](docs/screenshots/crowded.png)

**The town is lost (year 62).** Only THE RESET is still heard; the valley turns grey and dark, houses burn. Left
alone, a lost town tears itself apart within a few minutes.

![The town-lost state: a grey, darkened valley, powers and laws greyed out](docs/screenshots/lost.png)

**The Verdict.** Only after the run does the god learn how they were judged – here a god who decreed every law, then
reset a town still at peace.

![The Verdict screen: LOSE, The Impatient Destroyer, with five reasons](docs/screenshots/verdict.png)

## Art and credits
All art is CC0 by Kenney: Tiny Town, Tiny Farm and Tiny Dungeon (world and people), the Emotes Pack (balloons), the
Pixel UI pack (panels, buttons, toggles, bars) and KenPixel (numbers and titles); a few missing tiles are drawn in
code. Packs, versions, sources and the files used are listed in [docs/credits.md](docs/credits.md).

## License
The code and docs are MIT licensed – see [LICENSE](LICENSE). The art is CC0 (public domain) by Kenney, credited
in [docs/credits.md](docs/credits.md).

## Requirements
- .NET 8 SDK
- Godot **4.7.2 stable, .NET build**

## Layout
| Path | What |
| --- | --- |
| `src/Spg.Core` | Pure C# simulation (no Godot). All rules and state. |
| `src/Spg.Core/Data` | JSON balance config. |
| `src/Spg.Playtest` | Local playtest log: recorder, analyzer, Markdown summary (pure C#, no Godot, no Core). |
| `tests/Spg.Core.Tests` | xUnit tests for Core. |
| `tools/Spg.SimRunner` | Headless console runner for balancing. |
| `tools/ui-art` | Python script that cuts the UI art from Kenney's Pixel UI pack (D94). |
| `godot/` | Godot project – thin presentation layer. |

## Build & test
```bash
dotnet build StopPlayingGod.sln
dotnet test StopPlayingGod.sln
dotnet run --project tools/Spg.SimRunner -- --seed 42 --years 40
dotnet run --project tools/Spg.SimRunner -- --seed 42 --years 50 --laws all   # or --laws RestDay,Worship
```
All balance numbers live in `src/Spg.Core/Data/balance.json`, the demands (prayers, trials, strangers, the cadence)
in `demands.json` and the Verdict in `verdict.json`; try a tuned balance copy with `--config my.json`.

Spiral timing report (when does chaos pass 75, in real minutes at 1x, over many seeds):
```bash
dotnet run --project tools/Spg.SimRunner -- --report spiral --seed 1 --seeds 20 --years 70 --laws all
```
Pacing report (what the player sees each real minute at 1x, medians over seeds):
```bash
dotnet run --project tools/Spg.SimRunner -- --report minutes --seed 1 --seeds 9 --minutes 25 --laws none
```
Scripted players for checking the Verdict: `--strategy none|smite|meddle`.
Collapse report (a god who never resets: how long after the town is lost has it ended by itself?):
```bash
dotnet run --project tools/Spg.SimRunner -- --report collapse --seed 1 --seeds 20 --years 100
```
Verdict report (eleven scripted play styles over many seeds: outcome counts and mean score per criterion):
```bash
dotnet run --project tools/Spg.SimRunner -- --report verdict --seed 1 --seeds 20
```
Six players are the same steward (two laws, a blessing a decade, THE RESET at chaos 88) answering demands
differently: `ignores-all` answers nothing (target Ambiguous), `listener` grants prayers that look like a real need
and ignores the rest (Win), `genie` grants every prayer (Ambiguous), `silencer` smites whoever prays in real need
(Ambiguous or Lose), `careful` answers every card by its deciding facts (Win), `random` answers by a coin (Ambiguous or
Lose).
Pressure report (how many cards a human would miss: one card at a time, most urgent first, 5 s a card, at each speed):
```bash
dotnet run --project tools/Spg.SimRunner -- --report pressure --seed 1 --seeds 20 [--latency 5] [--playtest-log folder]
```
`--playtest-log` also writes each of the latency player's runs as a playtest log, in the format the game writes
(see "Playtest log" below).

## How to add a law
A law is one entry in the config plus one rule class. Everything else (toggle, tooltip, event feed, villager board,
`--laws`, the Verdict's reasons, validation) finds it by id.

1. **Register it** in `src/Spg.Core/Data/balance.json` under `laws.definitions`. The position in the list is the
   order in which laws are checked each tick, so append new laws at the end to keep old seeds unchanged.
   ```jsonc
   { "id": "Curfew", "name": "Curfew", "initial": "U", "verdictPhrase": "Curfew",
     "tooltip": "Nobody is out after {curfewHour}:00.",
     "breakChance": { "baseChance": 0.02, "disobedienceWeight": 0.2, "faithlessnessWeight": 0.05,
                      "greedWeight": 0.0, "unhappinessWeight": 0.1, "crowdingWeight": 0.02 } }
   ```
2. **Write its rule**: `src/Spg.Core/Laws/CurfewLaw.cs` implementing `ILawRule` with the same id
   (`public static readonly LawId Key = new("Curfew")`). `IsRelevant` says when a villager's intention concerns the
   law, `Obey` rewrites that intention; `TooltipValues` fills the tooltip's `{placeholders}`. Add the class to the
   list in `LawRegistry.Rules`.

That is all for a law that only redirects what villagers do. If it also needs a new number (like `worshipHour`), add
it to `LawsConfig` and `ConfigValidator`; if it has an effect of its own (like the Rest Day happiness bonus), that
goes in a system, keyed by `CurfewLaw.Key`. The config is rejected at load if a definition has no rule, and
`LawDefinitionTests` fails if a rule has no definition.

## Godot
Open `godot/project.godot` in the Godot 4.7.2 .NET editor and press Play (build happens automatically).

### How to play
- Two people become a town. Shape it with **laws** (right panel, free) and **divine powers** (cost Divine Power,
  which regenerates from your villagers' faith).
- **Time:** Space pause · **1/2/3/4** = Slow / Normal / Fast / Fastest (0.75x / 1x / 2x / 4x; at Normal a day lasts
  ~3.5 s and a year ~10 s). With the cursor on a villager, time runs a little slower so you can click them.
- **Camera:** mouse wheel zoom · right-drag (or middle-drag) / WASD / arrows pan · **C** re-centre. The view pulls
  back by itself as the town grows.
- **Powers:** click a villager to select · **B** bless · **X** smite the selected villager · **I** inspire · Esc deselect.
- **Pause is for looking, not answering:** while paused you can look at everything (map, board, inspector, cards,
  Find), but no power, law or answer is applied – only THE RESET.
- **Demands:** from year 8 the town asks things of you, more often as it grows – up to three cards at once in the
  rail along the bottom of the screen, each with a countdown in real seconds (faster speeds leave you less time).
  When a countdown runs out the town acts by itself, and that is judged like any answer.
  - **Prayers** – a house, food, or a law lifted. **Grant** answers (a house costs 30 power, food the price of a
    Bless, a repeal is free); letting it run out refuses, and so does smiting the one who prays.
  - **Trials** – someone broke an active law again within a year. **Punish** (a Smite), **Pardon**, or **Let them
    judge** (a calm town shames them; a restless one sends a mob).
  - **Strangers** – 3–6 people ask to settle. **Welcome**, **Turn away** (they may come back as raiders), or **Let
    them decide**.
  - A card shows only the claim. The facts that make an answer right or wrong are one click away: **Find** selects
    who it is about (a light stands over them) and the inspector shows their home ("7 in a house for 5"), law breaks
    this year, whether the last break was made hungry, or how hungry they prayed; plots left and food a head are on
    the top bar. Checking takes time while the countdown runs. The game never says which answer was right.
- Hover anything for a tooltip; **L** (or the legend's header) collapses/expands the legend.
- **V** (or the tab at the top left) opens the **villager board**: everyone in town, sorted by laws broken (most
  recent first), unhappiness or age, with the town's mood at the top. A red dot means they broke a law recently (the
  same window the Verdict uses for Smite). Click a row to select that villager and move the camera to them – then
  smite, bless or inspire as usual.
- Food is tight and dips every lean season; crowding, hunger and your laws weigh on happiness.
- A house has room for 5; more than that is crowded. Every morning households move out of overfull houses into ones
  with room (families together, grown-ups from 11 on their own; a child never ends up alone in an empty house).
  Builders are called when someone can't be fitted in and more join as the shortage grows – they keep up until the
  valley runs out of land. Free plots are drawn faintly on the map; once they are gone, people only crowd in.
- Chaos rises from the first minutes and always wins in the end – typically past 75 within 8–12 minutes at 1x.
  When you've had enough, click **THE RESET** twice. Only then are you judged – or when a lost town you would not
  end has torn itself apart: nobody is born there any more, the riots get deadlier by the day, and two or three
  minutes later nobody is left.
- Finished runs are saved as JSON under `user://runs/`; launch with `--no-archive` to save none or
  `--archive-dir <path>` to save them elsewhere. The test scenes (SmokeTest, LongRun, Screenshot, Perf) never save
  runs there.
- Playtest markers (while the playtest log records): **G** good tension · **T** too much / unfair · **N** bored.

### Playtest log
Started with **`--playtest-log`**, the game keeps a **local** playtest log (D88): what you do with the demand cards – when
each appears, when you hover, Find, inspect, answer, pause, change speed, and the markers above – so a playtest gives
numbers, not only a feeling. A small **● REC** in the top bar shows it is on; nothing about right or wrong answers is
shown during a run. When the Verdict appears, the run is written as two files – `run-YYYYMMDD-HHMMSS-seed<seed>.json`
(the raw log) and `.md` (its summary) – in `user://playtests/` (Windows:
`%APPDATA%\Godot\app_userdata\STOP PLAYING GOD!\playtests\`), and a small panel beside the Verdict asks three optional
1–5 questions. Nothing is sent anywhere.
- **Off by default** (D102): a plain launch records nothing, shows no ● REC and no questions. `--no-playtest-log`
  still turns it off, even next to `--playtest-log`; the `[playtest] log` key older builds wrote into `user://ui.cfg`
  is no longer read.
- **Summaries:** `dotnet run --project tools/Spg.SimRunner -- --report playtest --dir <folder>` (or `--file <log.json>`)
  prints every run plus a side-by-side table and the pressure model's prediction for your own speed.
- How to play the 1a playtest and what to send back: [docs/playtest-1a.md](docs/playtest-1a.md).

Headless checks:
```bash
godot --headless --path godot --import
dotnet build godot/StopPlayingGod.Godot.csproj
godot --headless --path godot --resolution 1280x720 res://Tests/SmokeTest.tscn --quit-after 600
```
Long soak run (decades at max speed, then quit; must print no `leaked` / `ERROR` / `FATAL` lines):
```bash
godot --headless --path godot --resolution 1280x720 --fixed-fps 30 res://Tests/LongRun.tscn
```
`--resolution 1280x720` has no effect in `--headless` runs; the SmokeTest sets its window to 1280×720 itself.

Or run everything at once: `tools/verify.sh`. If Godot isn't on PATH (e.g. Git Bash on Windows), point `GODOT` at the
console binary: `GODOT="/c/Program Files/Godot/Godot_v4.7.2-stable_mono_win64_console.exe" tools/verify.sh`. Without
Godot the script runs the dotnet checks only and ends with `PARTIAL: Godot checks skipped`.

Release builds: `godot/export_presets.cfg` has a Windows x64 and a Linux x86_64 preset (test scenes left out, output
in the git-ignored `builds/`). Install Godot 4.7.2's .NET export templates once (editor: Editor → Manage Export
Templates), then:
```bash
godot --headless --path godot --export-release "Windows Desktop" ../builds/windows/StopPlayingGod.exe
godot --headless --path godot --export-release "Linux" ../builds/linux/StopPlayingGod.x86_64
```
Ship the whole output folder: the `data_…` folder next to the executable holds the .NET runtime and the game's code.
On Windows the export may not exit after printing `savepack` DONE; the files are complete by then (D82).

A public release is built by `tools/release.sh <tag>` (D106), never from a working copy: it exports both presets from a
clean worktree of the annotated tag, refuses a dirty tree, an untagged commit or a tag that doesn't match the game's
version, checks that the exported assemblies' informational version carries the tag's commit, and zips each build with
`README.txt` (from `tools/release/README.txt`), `LICENSE.txt`, `CREDITS.txt` (from `docs/credits.md` and the packs'
licence files) and the engine and runtime notices: `GODOT-LICENSE.txt` and `GODOT-COPYRIGHT.txt`, written by
`res://Tests/Notices.tscn` from the engine itself, and the .NET runtime pack's `THIRD-PARTY-NOTICES.TXT`:
```bash
GODOT="/c/Program Files/Godot/Godot_v4.7.2-stable_mono_win64_console.exe" tools/release.sh v0.2.1-preview
```

Screenshot helper (needs a display, e.g. `xvfb-run` on Linux):
```bash
godot --path godot res://Tests/Screenshot.tscn -- --years 30 --out /abs/path/shot.png [--laws] [--verdict] [--board] [--prayer] [--hour 12] [--playtest] [--people 400] [--size 1920x1080] [--zoom 3] [--fire | --rebuild | --plaza | --lawbreak] [--smite | --bless | --riot | --lost | --emotes | --cards] [--tooltip]
```
The G3 shots: `--years 30 --hour 12 --smite --zoom 3`, `--years 30 --hour 11 --bless --zoom 3`, `--fire --zoom 3`,
`--years 58 --riot --zoom 3`, `--years 60 --lost`, `--years 30 --emotes --zoom 3`. Screenshots record no playtest
log unless `--playtest` is passed. `--tooltip` rests the cursor on Bless so Godot's tooltip window is in the shot (D97).

Frame-time probe (D92; a real window, vsync off; fast-forwards seed 42 to `--people`, then prints the average and p99
frame time per speed, the population range and whether the town went lost; run one speed per process so each
window starts at `--people` – D93):
```bash
godot --path godot res://Tests/Perf.tscn -- --people 400 --size 1280x720 --seconds 60 --speeds 1,4
```

v0.3 art spike (G0, D90; needs a display; since G1 re-renders only the 11 Tiny shots into `docs/screenshots/v0.3-spike/`):
```bash
godot --path godot res://Tests/ArtSpike.tscn [-- --only tiny-1280x720]
```
Third-party art is CC0 only, under `godot/assets/`, credited in [docs/credits.md](docs/credits.md).
