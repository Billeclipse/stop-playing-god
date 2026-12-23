# STOP PLAYING GOD!

**A free proof-of-concept god sim. A town starts with two people – it always spirals, and only after THE RESET do you learn if you were a good god.**

### ▶ [Play free on itch.io](https://billeclipse.itch.io/stop-playing-god) &nbsp;·&nbsp; ▶ [Download the latest release](https://github.com/Billeclipse/stop-playing-god/releases/latest)

**v0.3.0 preview – early prototype** · Windows + Linux · free · code MIT

![STOP PLAYING GOD! – the town at night, houses on fire as the spiral takes hold](docs/media/showcase.gif)

🎬 **[Watch the trailer (45 s)](https://www.youtube.com/watch?v=a70mkR3OtJk)** · Shorts: [They start with two…](https://www.youtube.com/watch?v=jLSA9bLSgzc) · [You only find out after the reset…](https://www.youtube.com/watch?v=QquyFoKEUWM) · more on [@BilleclipseProd](https://www.youtube.com/@BilleclipseProd) and [billeclipseprod.online](https://billeclipseprod.online)

Two people. They multiply. They break your laws. They pray, they demand, they wait.
You bless or smite – and it always spirals, until you wipe everyone out with **THE RESET**.
Only then does a hidden **Verdict** tell you whether you were a good god.

## What makes it different
- **No score, no hints – you're judged only at the end.** The hidden Verdict weighs 7 virtues (Restraint, Mercy, Fairness, Wellbeing, Timing, Listening, Conscience), and the game never says which answer was right.
- **You can't win the town, only how you handle it.** Chaos always rises; the question is what kind of god you were while it did.
- **Real-time demands with consequences.** Prayers, trials and strangers at the gate arrive as cards with countdowns. The facts that make an answer right are one click away – but checking costs time.
- **Built like software, not a jam hack.** A pure C# simulation core, seeded and deterministic, 750 tests, and a headless balancing tool that tunes the spiral over many seeds.

## Controls
| Input | Action |
| --- | --- |
| Mouse click | Inspect a villager / answer a card |
| Space | Pause (look, don't act – only THE RESET works while paused) |
| 1 / 2 / 3 / 4 | Speed: Slow / Normal / Fast / Fastest |
| B · X · I | Bless · Smite (the selected villager) · Inspire |
| Shift + B / I | Bless or Inspire only the selected villager, for less |
| Mouse wheel · right-drag / WASD / arrows | Zoom · pan |
| C | Re-centre the view |
| L | Legend |
| V | Villager board |
| Esc | Deselect |
| THE RESET (click twice) | End the run and face the Verdict |

More detail in [How to play](#how-to-play) below.

## Tech stack
- **Godot 4.7 .NET**, **C# / .NET 8**, **xUnit**
- Pure C# simulation core (`src/Spg.Core`, no Godot) with a thin Godot view (`godot/`)
- Seeded and deterministic
- Headless balancing tool (`tools/Spg.SimRunner`): spiral, pacing, Verdict, pressure, social, ripple and card reports over many seeds
- 784 tests; an independent QA pass and a re-check before release

## How it was built
Designed and built with AI – game design, architecture and direction by me ([Vasilios](https://billeclipse.online/portfolio)); implemented with [Claude Code](https://claude.com/claude-code) as an AI pair programmer.
STOP PLAYING GOD! is the first game from my indie label **[Billeclipse Prod](https://billeclipseprod.online)**.

## Credits and licence
- **Art:** [Kenney](https://kenney.nl) (CC0) – Tiny Town, Tiny Farm, Tiny Dungeon, Emotes Pack, Pixel UI pack, KenPixel; full list in [docs/credits.md](docs/credits.md)
- **Music (trailer and Shorts):** "Fable's Edge", "Button Mash Blitz", "Clockwork Secret" – Made with ElevenMusic
- **Video font:** Press Start 2P (OFL)
- **Code and docs:** MIT – see [LICENSE](LICENSE). Art stays CC0 by Kenney.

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

Design and status: [docs/plan.md](docs/plan.md) · [docs/progress.md](docs/progress.md) · [docs/decisions.md](docs/decisions.md) · screenshots in [docs/screenshots/](docs/screenshots/)

## Build & test
```bash
dotnet build StopPlayingGod.sln
dotnet test StopPlayingGod.sln
dotnet run --project tools/Spg.SimRunner -- --seed 42 --years 40
dotnet run --project tools/Spg.SimRunner -- --seed 42 --years 50 --laws all   # or --laws RestDay,Worship
```
All balance numbers live in `src/Spg.Core/Data/balance.json`, the demands (prayers, trials, strangers, confessions, feuds, ringleaders, prophets, the cadence)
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
Social report (friends per grown-up, loners, hubs and tie churn at year 30, and what the ties cost per game day):
```bash
dotnet run -c Release --project tools/Spg.SimRunner -- --report social --seeds 20
```
Ripple report (what smiting the most connected grown-up costs the town in faith against the least connected) and card
report (the mix of demand cards, and how many accusations are false):
```bash
dotnet run -c Release --project tools/Spg.SimRunner -- --report ripple --seeds 20 [--laws all]
dotnet run -c Release --project tools/Spg.SimRunner -- --report cards --seeds 20 --years 70 --laws all
```
`--playtest-log` (pressure report) also writes each of the latency player's runs as a playtest log, in the format the game writes
(see "Playtest log" below).

## How to add a law
A law is one entry in the config plus one rule class. Everything else (toggle, tooltip, event feed, villager board,
`--laws`, the Verdict's reasons, validation) finds it by id.

1. **Register it** in `src/Spg.Core/Data/balance.json` under `laws.definitions`. The position in the list is the
   order in which laws are checked each tick, so append new laws at the end to keep old seeds unchanged.
   ```jsonc
   { "id": "Curfew", "name": "Curfew", "initial": "U", "verdictPhrase": "Curfew",
     "charge": "being out after dark", "benefit": "Quiet nights.",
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
  ~5.3 s and a year ~16 s). With the cursor on a villager, time runs a little slower so you can click them.
- **Camera:** mouse wheel zoom · right-drag (or middle-drag) / WASD / arrows pan · **C** re-centre. The view pulls
  back by itself as the town grows, and never past the woods around the valley.
- **Powers:** click a villager to select · **B** bless · **X** smite the selected villager · **I** inspire · Esc deselect.
  **Shift** with B or I (or their buttons) reaches only the selected villager: *Bless one* gladdens their house and ends
  their mourning, *Inspire one* leaves them more obedient for good. Cheaper, but still a miracle.
- **Pause is for looking, not answering:** while paused you can look at everything (map, board, inspector, cards,
  Find), but no power, law or answer is applied – only THE RESET.
- **Demands:** from year 8 the town asks things of you, more often as it grows – up to three cards at once in the
  rail along the bottom of the screen, each with a countdown in real seconds (faster speeds leave you less time).
  When a countdown runs out the town acts by itself, and that is judged like any answer.
  - **Prayers** – a house, food, or a law lifted. **Grant** answers (a house costs 30 power, food the price of a
    Bless, a repeal is free); letting it run out refuses, and so does smiting the one who prays.
  - **Trials** – someone broke an active law again within a year. **Punish** (a Smite), **Pardon**, or **Let them
    judge** (a calm town shames them; a restless one sends a mob). Someone with a grudge may bring the case ("Bram
    accuses Tom of theft") – and may be lying – and a friend may beg for mercy.
  - **Confessions** – a believer whose theft a friend saw owns up. **Absolve**, **Punish** (a Smite), or let the town
    set a **Penance**.
  - **Feuds** – two families with grudges against each other. Side with either, make **Peace** (the price of a Bless),
    or say nothing and they fight it out.
  - **Ringleaders** – someone turns their friends against your laws. **Smite**, **Inspire** them, or **Let it burn**.
  - **The prophet** – says you forbid, or allow, something. **I said so**, **I never did**, or **Say nothing**. No answer
    changes a law.
  - **Strangers** – 3–6 people wait by the road and ask to settle. **Welcome**, **Turn away** (they may come back as raiders), or **Let
    them decide**.
  - A card shows only the claim. The facts that make an answer right or wrong are one click away: **Find** selects
    who it is about (a light stands over them) and the inspector shows their home ("7 in a house for 5"), law breaks
    this year, whether the last break was made hungry, how hungry they prayed, who accuses them and why, which family
    was wronged first, how many friends a ringleader has stirred, or whether the law stood when the prophet spoke; plots left and food a head are on
    the top bar. Checking takes time while the countdown runs. The game never says which answer was right.
- **Ties:** people who spend time together become friends, and drift apart when they don't. Select a villager to see
  lines to their friends (green) and grudges (red); close family gets a short gold bar. The inspector names them.
  Friends who meet cheer each other up. A death costs family and friends happiness and some of their work for a while.
- **Ages:** people come of age at 18. Children grow up faster than the calendar: 11 years on the calendar take them there, and
  after that one year is one year.
- **Laws:** under each active law stands what it gives and who kept it ("Less theft. 62 of 74 kept it this year.").
- **What you do gets around:** people nearby see a theft, a smite or a pardon ("!") and tell their friends the next
  morning ("…"). The friends and family of someone you strike down resent it, strangers who saw it obey out of fear.
  Seeing a theft can leave an honest villager with a grudge, and grudges lead to quarrels, fights and feuds.
- **The town shapes itself:** friends slowly grow alike, and children take after the parents who raised them ("Influenced
  by", "Raised by" in the inspector). The devout share a meal with a hungry friend. A ringleader (**R** on the board)
  stirs up one friend a day, and a circle of friends can start a riot. One of the most devout may become the town's
  prophet (**P**).
- Hover anything for a tooltip; **L** (or the legend's header) collapses/expands the legend.
- **V** (or the tab at the top left) opens the **villager board**: everyone in town, sorted by laws broken (most
  recent first), unhappiness or age, with the town's mood at the top. A red dot means they broke a law this year (what the
  Verdict counts when you smite; the inspector shows how often). Click a row to select that villager and move the camera to them – then
  smite, bless or inspire as usual.
- Food is tight and dips every lean season; crowding, hunger and your laws weigh on happiness.
- A house has room for 5; more than that is crowded. Every morning households move out of overfull houses into ones
  with room (families together, grown-ups on their own; a child never ends up alone in an empty house).
  Builders are called when someone can't be fitted in and more join as the shortage grows – they keep up until the
  valley runs out of land. Free plots are drawn faintly on the map; once they are gone, people only crowd in.
- Chaos rises from the first minutes and always wins in the end – typically past 75 within 12–19 minutes at 1x.
  When you've had enough, click **THE RESET** twice. Only then are you judged (a click or key skips to the end of it) – or when a lost town you would not
  end has torn itself apart: nobody is born there any more, the riots get deadlier by the day, and three to five
  minutes later nobody is left.
- Finished runs are saved as JSON under `user://runs/`; launch with `--no-archive` to save none or
  `--archive-dir <path>` to save them elsewhere. The test scenes (SmokeTest, LongRun, Screenshot, Perf) never save
  runs there.
- Playtest markers (while the playtest log records): **G** good tension · **T** too much / unfair · **N** bored.

### Playtest log
Started with **`--playtest-log`**, the game keeps a **local** playtest log (D88): what you do with the demand cards – when
each appears, when you hover, Find, inspect, answer, pause, change speed, and the markers above – so a playtest gives
numbers, not only a feeling. A small **● REC** at the top of the side panel shows it is on; nothing about right or wrong answers is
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
GODOT="/c/Program Files/Godot/Godot_v4.7.2-stable_mono_win64_console.exe" tools/release.sh v0.3.0-preview
```

Screenshot helper (needs a display, e.g. `xvfb-run` on Linux):
```bash
godot --path godot res://Tests/Screenshot.tscn -- --years 30 --out /abs/path/shot.png [--laws] [--verdict] [--board] [--prayer] [--card trial|confession|feud|ringleader|prophet] [--balloons Alert|Gossip] [--hour 12] [--playtest] [--people 400] [--size 1920x1080] [--zoom 3] [--fire | --rebuild | --plaza | --lawbreak] [--smite | --bless | --riot | --lost | --emotes | --cards | --ties | --mourning] [--tooltip]
```
The G3 shots: `--years 30 --hour 12 --smite --zoom 3`, `--years 30 --hour 11 --bless --zoom 3`, `--fire --zoom 3`,
`--years 58 --riot --zoom 3`, `--years 60 --lost`, `--years 30 --emotes --zoom 3`. Screenshots record no playtest
log unless `--playtest` is passed. `--tooltip` rests the cursor on Bless so Godot's tooltip window is in the shot (D97).

Frame-time probe (D92; a real window, vsync off; fast-forwards seed 42 to `--people`, then prints the average and p99
frame time per speed, the population range and whether the town went lost; run one speed per process so each
window starts at `--people` – D93):
```bash
godot --path godot res://Tests/Perf.tscn -- --people 400 --size 1280x720 --seconds 60 --speeds 1,4 [--far]
```

v0.3 art spike (G0, D90; needs a display; since G1 re-renders only the 11 Tiny shots into `docs/screenshots/v0.3-spike/`):
```bash
godot --path godot res://Tests/ArtSpike.tscn [-- --only tiny-1280x720]
```
Third-party art is CC0 only, under `godot/assets/`, credited in [docs/credits.md](docs/credits.md).
