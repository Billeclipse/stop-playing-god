# Test plan – v0.2-preview (release gate)

Build under test: tag `v0.2-preview` = `73bb1ae`, worktree `C:\dev\spg-qa`, branch `qa/v0.2-preview`.
Release artefact: `C:\dev\spg-media\release\StopPlayingGod-v0.2-preview-windows-x64.zip` (+ linux-x64 zip).
Tester: a fresh Claude session that did not build the game. Written from `docs/plan.md`, `docs/design-v0.2.md` §2 + §4
(Phase 0, 1a), `docs/design-v0.3.md` Part A, `docs/playtest-1a.md`, `README.md`, `CLAUDE.md` and the release's own
`README.txt` / `notes.md` (what a player gets). `docs/progress.md` and `docs/decisions.md` not opened before this plan.
Disclosure: the session context showed the last five commit subject lines before this plan was written (not opened
deliberately).

Every game launch: `--no-playtest-log --no-archive` (or `--archive-dir` inside `qa-scratch/`), and `APPDATA` pointed
at `qa-scratch/appdata-*` so the player's real `user://` is never touched and "first launch" really has no user data.
Log rule: any `ERROR:`, `SCRIPT ERROR:`, `Exception`, `FATAL` or `leaked` line fails that run.

Kinds: logic, integration, visual, UI/input, config/data, performance. Sources: P = plan.md, V2 = design-v0.2.md,
V3 = design-v0.3.md, PT = playtest-1a.md, RM = README.md, RZ = release README.txt / notes.md, QA = QA prompt §2–3.

| Id | Source | Check | Kind | How | Pass if |
|---|---|---|---|---|---|
| S00 | CLAUDE.md Verify | Baseline `tools/verify.sh` (build, tests, SimRunner, import, Godot build, Smoke, LongRun) | integration | `GODOT=… bash tools/verify.sh` | `ALL CHECKS PASSED`, exit 0, no ERROR/FATAL/leaked |
| S01 | QA §3.1, RZ | Windows release zip launches and is the tagged commit | integration | unzip to `qa-scratch/`, run exe, compare `Spg.Core.dll` / behaviour with a build from the tag | exe opens a game window; same content/behaviour as tag; clean console |
| S02 | QA §3.1, RZ | Linux release zip | integration | needs WSL with a display | runs, or "not run" with reason |
| L01 | P 4.1, 4.6 | First frame: valley, 2 adults, 1 house, food; HUD shows pop, food, power, chaos, time, speed, laws, powers | visual | launch exe, screenshot | all present and readable |
| L02 | V2 2.4, RM | Pause stops time and every countdown | UI/input | Space with a card open, wait, screenshot ×2 | clock + countdown unchanged while paused |
| L03 | V2 2.4 | Resume continues | UI/input | Space again | time moves |
| L04 | RM How to play | Speeds 1/2/3/4 = 0.75×/1×/2×/4×, HUD shows current speed | UI/input | keys 1–4 and buttons | speed changes, HUD marks it |
| L05 | P 4.2 | Laws on/off from the panel | UI/input | click each toggle | toggles, feed/tooltip, no error |
| L06 | P 4.4, RM | Bless (B) costs power, shows sparkles | UI/input | select villager, B | power drops, effect shows |
| L07 | P 4.4, RM | Smite (X) kills the selected villager, shake + lightning | UI/input | select, X | villager dies, pop −1 |
| L08 | P 4.4, RM | Inspire (I) | UI/input | I | power drops, beam shows |
| L09 | V2 2.1, RM | Answer a card by clicking an option | UI/input | real mouse click | card closes, effect applied, feed line |
| L10 | V2 2.1 | Timeout applies the default, feed says the town acted | logic + visual | let a card run out | feed line, card closes |
| L11 | P 4.4, RM | THE RESET needs two clicks, white fade, then Verdict | UI/input | click once, then twice | first click arms only; second ends run |
| L12 | P 4.5, 4.6 | Verdict: title, outcome, 3–5 reasons, stats, "Begin a new world" | visual | screenshot | all present, no score during play |
| L13 | P 4.6 | New run from Verdict: fresh town (new seed), 2 people | integration | click button | 2 people, year 0, no cards |
| L14 | QA §3.2 | Second run in same session: no leftover state (speed, pause, selection, board, cards, feed, lost look, effects) | integration | run 1 → Reset → run 2 | run 2 looks like a first run |
| L15 | QA §3.2 | Quit from the window | integration | close window | exits 0, no error/leak lines |
| L16 | RM, P 4.3 | Lost town without Reset ends by itself → Verdict | integration | max speed, no Reset | Verdict appears, no softlock |
| L17 | P 4.5 | Population 0 ends the run → Verdict | logic | SimRunner/tests + game | Verdict |
| D01 | V2 2.1 | At most 3 cards open | logic + visual | late game screenshot; tests | never 4 |
| D02 | V2 2.4 | Card shows real seconds left at current speed | visual | screenshot at 1× and 4× | seconds ≈ halve at 2× |
| D03 | V2 2.1 | Timeout feed text ("No answer came…") | visual | let one run out | text in feed |
| D04 | V2 2.5 | Card shows only claim; no need/whim, right/wrong hint | visual | screenshots of prayer, trial, strangers | claim only |
| D05 | V2 2.5, RM | Find selects subject; inspector shows home "N in a house for 5", breaks this year, made hungry, prayed hungry | UI/input | click Find | inspector open on subject with these lines |
| D06 | V2 2.5 | Top bar: plots left, food a head | visual | screenshot | both shown |
| D07 | V2 2.6 | Rail at the bottom, 3 fixed slots, empty slots faint, no overlap with map, cards don't reshuffle | visual | screenshot 1280×720 | as stated |
| D08 | V2 2.4, PT | Paused: option and power buttons greyed, tooltip says why; THE RESET works | UI/input | pause, hover, click Reset ×2 | greyed + tooltip; Reset ends run |
| D09 | V2 2.4 | Core rejects every command but Reset while paused | logic | unit tests in S00 + in-game click while paused | rejected, nothing logged |
| D10 | QA §3.2 | Open cards on Reset: gone, not carried to next run | integration | Reset with 2–3 open | run 2 rail empty |
| D11 | QA §3.2 | Open cards when a lost town dies out | integration | L16 run | rail empty on Verdict, no error |
| D12 | V2 §4 1a | Prayer, Trial and Strangers all appear | integration | long run / screenshots / SimRunner | each seen |
| D13 | V2 §4 1a, PT | Echo: pardoned thief re-offends, raiders | logic | tests / SimRunner | echo text exists and fires |
| D14 | V2 2.2 | Conscience criterion + 3 titles | logic | tests + `--report verdict` | criterion scored, titles reachable |
| D15 | V2 2.1 | First demand about year 8 | logic | SimRunner/game | first card ≈ year 8 |
| K01–K13 | RM, RZ, legend | Every listed control: Space, 1–4, B, X, I, Esc, C, L, V, WASD/arrows, wheel zoom, right/middle drag, click select, hover tooltip, G/T/N markers | UI/input | real keyboard/mouse on the exe | each does what the docs say |
| R01 | QA §3.2, V2 2.6 | 1280×720 | visual | screenshot | nothing cut off |
| R02 | QA §3.2 | 1920×1080 | visual | screenshot | nothing cut off, pixel art crisp |
| R03 | QA §3.2 | Small / resized window | visual | resize to ~1024×600 and smaller | usable, no overlap |
| R04 | QA §3.2 | Fullscreen toggle | UI/input | look for one; maximize | documented or "not offered" |
| U01 | QA §3.2 | First launch with no user data | integration | fresh `APPDATA` | starts, no error |
| U02 | QA §3.2 | Launch after a previous run | integration | relaunch same `APPDATA` | starts, no error |
| U03 | QA §1, RM | `--no-playtest-log --no-archive` writes no runs/playtests | config/data | list user dir after a run | no `runs/`, `playtests/` files |
| U04 | RM, RZ | Default launch (what a stranger gets): what is written, is the REC log on, is it disclosed | config/data | launch exe with no flags into scratch `APPDATA` | only documented files |
| P01 | QA §3.2 | Pause mid-effect (smite/bless) | visual | pause during effect | effect freezes in game time, no error |
| P02 | QA §3.2 | Pause during a trial card | UI/input | see D08 | consistent |
| P03 | QA §3.2 | Pause key on the Verdict screen | UI/input | Space/keys on Verdict | nothing breaks |
| F01 | V3 A9 | LongRun: 3 full runs, no leaks | performance | S00 log | `LONG RUN PASSED` |
| F02 | V3 A9 | Frame time at 400+ villagers, rendered, 1× and 4×; memory | performance | `Perf.tscn` | note avg/p99; smooth (< 33 ms p99) |
| A01 | V3 A9 | Every catalog entry loads | visual | SmokeTest in S00 | passes |
| A02 | V3 A5–A6 | World, people, crowd cap "+N" in pixel art | visual | screenshot crowded | as described |
| A03 | V3 A5 | Lost-town look | visual | screenshot | grey palette |
| A04 | V3 A5, G3 | Emotes ≤ 20 on screen | visual | screenshot | readable |
| A05 | V3 A5 | Pixel UI skin on HUD, rail, Verdict | visual | screenshots | consistent |
| C01 | V3 A7, RM | `docs/credits.md` lists every pack + licence; licence file per pack | config/data | read files | all present |
| C02 | QA §3.2, RZ | Shipped build: credits/licences reachable by the player | config/data | inspect zip, game | as RZ promises; third-party notices |
| H | QA §3.4 | Careless-player bug hunt, 20 min | UI/input | real window | findings → bugs.md |
