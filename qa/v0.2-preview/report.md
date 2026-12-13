# QA report – v0.2-preview (release gate)

Tester: a fresh Claude session that did not build the game (the builder's notes, `docs/progress.md` and
`docs/decisions.md`, were not opened). Date: 2026-12-12. Source: tag `v0.2-preview` = `73bb1ae`, worktree
`C:\dev\spg-qa`, branch `qa/v0.2-preview`. Release under test: `StopPlayingGod-v0.2-preview-windows-x64.zip`
(sha256 `028c87a5…`), built from `ca4ff1e` (B02). Machine: Windows 11, i7-9700K, GTX 1070, 3840×2160 screen.

How it was run:
- `tools/verify.sh` with `GODOT` = the 4.7.2 mono console binary.
- The release exe, launched with `APPDATA` pointed at a scratch folder, so "first launch" really had no user data
  and nothing reached the player's real `user://`.
- A QA-only scene, `godot/Tests/QaRun.tscn`/`.cs` (parts `main`, `hunt`, `hunt2`, `sizes`, `arrows`). It plays
  `Main.tscn` (seed 42) in a real rendered window with `--no-playtest-log --no-archive`. It sends synthetic key and
  mouse events through `Input.ParseInputEvent` (the same input path a player's events take), screenshots the window
  and logs `[qa] ID PASS|FAIL|INFO`.
- `Perf.tscn` for frame times.
- The user declined desktop control of the game window, so **no physical mouse or keyboard input was used**.
  Real-hardware input on the exported exe is "not run" (see R-INPUT below). The exe itself was launched, rendered
  and quit cleanly.

## Verdict: **PASS WITH NOTES**

No S1 or S2 bug was found. The whole loop worked in a real window:
- play, pause and resume, every speed, laws, Bless, Smite, Inspire, answers and timeouts;
- THE RESET armed by the first click and ending the run on the second;
- the Verdict, a new world, and a second run in the same session;
- a lost town ending by itself.

Still open: 5 S3 and 6 S4 bugs. A few checks are "not run": physical input on the release exe, the Linux build's
visuals, and the playtest markers with the log on. The S3s worth fixing before strangers get the build:
- B02 (rebuild the zips from the tag);
- B03 (the public build records a playtest log by default);
- B09 (no Godot licence text in the zips);
- B04 (an answer can be lost when pausing right after it).

## Bug counts

| Severity | Open | Fixed | Verified |
|---|---|---|---|
| S1 | 0 | 0 | 0 |
| S2 | 0 | 0 | 0 |
| S3 | 5 (B01, B02, B03, B04, B09) | 0 | 0 |
| S4 | 6 (B05, B06, B07, B08, B10, B11) | 0 | 0 |

Details in [bugs.md](bugs.md).

## Results

`QA_main_log.txt` ends with "2 failed checks". Neither is a game bug:
- K08b failed because the helper pressed Left at the fit zoom, where the horizontal axis is clamped by design. It was
  redone zoomed in and passes (`QA_arrows_log.txt`).
- D12 was checked after run 1, before any trial had come up. A trial did come up in run 2 (see SUMMARY).

The event counters in `QA_main_log.txt` are doubled (the helper subscribed twice; fixed before the hunt runs).

Evidence files are in `evidence/`. `QA_main` / `QA_hunt` / `QA_hunt2` / `QA_sizes` / `QA_arrows` are the full Godot
logs of each QaRun part (the same lines are also in `qarun_<part>.txt`).

| Id | Check | Result | Evidence |
|---|---|---|---|
| S00 | `tools/verify.sh` | **fail on a fresh clone** (64 `ERROR:` in first import, B01); **pass** on the second run: 417/417 tests, SimRunner, import, Godot build, `SMOKE TEST PASSED`, `LONG RUN PASSED` | S00_verify_run1_fresh_clone.txt, S00_first_import.txt, S00_verify_run2.txt |
| S01 | Windows release launches, same commit | **pass with note**: exe opens, renders seed world, quits on WM_CLOSE with exit 0 and no error lines; built from `ca4ff1e` – game code identical to the tag (B02) | S01_release_launch_log.txt, S01_release_provenance.txt |
| S02 | Linux release | **not run (visual)**: under WSL2/WSLg (Mesa llvmpipe) the binary starts, runs its C# (writes `ui.cfg`) and exits 0 on SIGINT; no screenshot possible in WSL, game prints not captured; only `ERROR:` is ALSA "can't open" – WSL has no audio device (environment) | S02_linux_wslg_log.txt |
| L01 | First frame: 2 people, 1 house, full HUD | pass | L01_first_frame.png |
| L02 | Pause stops time and countdowns | pass (tick 10→10 over 1.5 s; card reads "paused") | L02_paused.png, D08_paused_card_tooltip.png |
| L03 | Resume | pass | QA_main_log.txt |
| L04 | Keys 1–4 = 0.75/1/2/4× | pass | L04_speed_4x.png |
| L05 | Law toggle on/off by click | pass | L05_law_on.png |
| L06 | Bless (B) | pass (power 100→88, "+48 food") | L06_bless.png |
| L07 | Smite (X) | pass (pop 4→3) | L07_smite.png |
| L08 | Inspire (I) | pass | L08_inspire.png |
| L09 | Answer by clicking an option | pass ("A house rises…") | L09_before_click.png, L09_after_answer.png |
| L10 | Timeout applies default + feed | pass ("Mira Fallow sulks: no new house came.") | D03_after_timeout_feed.png |
| L11 | THE RESET: first click arms, second ends | pass (done paused with 2 cards open) | L11_reset_armed.png, L12_verdict.png |
| L12 | Verdict: outcome, title, 3–5 reasons, stats, button | pass (5 reasons) | L12_verdict.png |
| L13 | New world from the Verdict | pass (2 people, tick 0, new seed) – starts paused if run 1 ended paused (B05) | L13_new_world.png |
| L14 | Second run, no leftovers | pass (rail empty, no selection, board closed, laws off, no fx/emotes, feed reset) | QA_main_log.txt |
| L15 | Quit | pass (release exe and every QA run exit cleanly, no `leaked`) | S01_release_launch_log.txt, QA_*_log.txt |
| L16 | Lost town ends itself → Verdict | pass (lost year 66, empty year 79, "The Distracted Ear") | A03_lost_town.png, L16_verdict_after_lost_town.png |
| L17 | Population 0 ends the run | pass (same run, "the town died out") | L16_verdict_after_lost_town.png |
| D01 | ≤ 3 cards | pass (max 3 over ~79 years) – order not by urgency (B07) | D01_three_cards.png |
| D02 | Real seconds at current speed | pass (23 s at 1× → 6 s at 4×) | D04_first_card_1x.png, D02_card_4x.png |
| D03 | Timeout feed text | pass | D03_after_timeout_feed.png |
| D04 | Card shows only the claim | pass (title + speech + options; no need/whim or hint) | D04_first_card_1x.png, D01_three_cards.png |
| D05 | Find → inspector facts | pass ("Home: 9 in a house for 5", "Laws broken: never") | D05_find_inspector.png |
| D06 | Top bar: plots left, food a head | pass | D01_three_cards.png |
| D07 | Rail below map, 3 slots, faint empty slots, no overlap | pass | L01_first_frame.png, R_*.png |
| D08 | Paused: buttons greyed with reason, Reset works | pass | D08_paused_card_tooltip.png, D08_paused_bless_tooltip.png, L11_reset_armed.png |
| D09 | Core refuses commands while paused | pass (click + B while paused: nothing applied, "Time stands still") – but see B04 | QA_main_log.txt, H03b_answer_then_pause_then_bless.png |
| D10 | Open cards on Reset | pass (rail and Core empty on the Verdict and in run 2) | QA_main_log.txt |
| D11 | Open cards when a lost town dies | pass | QA_main_log.txt |
| D12 | Prayer, Trial, Strangers appear | pass (all three over the session; trial only in run 2) | QA_main_log.txt (SUMMARY) |
| D13 | Echoes | pass ("The strangers you sent away came back as raiders." in-game; pardoned-thief echo by unit tests `TrialKindTests`) | QA_main_log.txt |
| D14 | Conscience + 3 titles | pass (verdict report: 11/11 players on target, conscience column scored; titles in `verdict.json`) | D14_verdict_report.txt |
| D15 | First demand ≈ year 8 | pass with note (year 12 – `minPopulation 8` also gates it) | QA_main_log.txt |
| K01–K04 | Space, 1–4, B/X/I, Esc | pass | QA_main_log.txt |
| K05 | C re-centre | pass | K05_recentred.png |
| K06 | L legend | pass | K06_legend_toggled.png |
| K07 | V board | pass | K07_board_open.png |
| K08 | WASD / arrows pan | pass (arrows re-tested zoomed in – at fit zoom the horizontal axis is clamped by design) | QA_main_log.txt, K08b_arrows_zoomed.png |
| K09 | Wheel zoom | pass | QA_main_log.txt |
| K10 | Right/middle drag pan | pass | QA_main_log.txt |
| K11 | Click a villager | pass | K11_villager_selected.png |
| K12 | Hover tooltips | pass (HUD buttons and cards; map hover not shot) – stale-tooltip polish (B08) | K12_hover_tooltip_bless.png |
| K13 | G/T/N markers | **not run** with the log on (documented to do nothing with `--no-playtest-log`; confirmed) | QA_main_log.txt |
| R-INPUT | Physical mouse/keyboard on the release exe | **not run** – desktop control declined; all input checks used engine-level synthetic events on the source build | – |
| R01 | 1280×720 | pass | R_1280x720.png |
| R02 | 1920×1080 | pass (pixel-exact map) | R_1920x1080.png |
| R03 | Small / resized windows | pass for layout (no overlap, no cut card text at 1024×600, 800×600, 640×360, 1600×1200); poor text below 1280 wide (B11) | R_*.png, QA_sizes_log.txt |
| R04 | Fullscreen toggle | not offered (no key, no option, not documented); maximise works | R04_maximised.png |
| U01 | First launch, no user data | pass (writes only `ui.cfg`, `logs/`, shader cache) | U01_U03_first_launch_flags.txt |
| U02 | Launch after a previous run | pass (QA parts reused one scratch user folder 6×; release relaunch) | QA_*_log.txt |
| U03 | `--no-playtest-log --no-archive` write nothing | pass (no `runs/`, no `playtests/`) | U01_U03_first_launch_flags.txt |
| U04 | Default launch (a stranger) | pass with note: playtest log on by default (B03) | U04_default_launch_files.txt |
| P01 | Pause mid-effect | pass (smite burst frozen 2 s, gone after resume) | P01_paused_mid_smite.png |
| P02 | Pause with a card open | pass (see D08/D09) | D08_paused_card_tooltip.png |
| P03 | Keys on the Verdict screen | pass (nothing leaks through) | P03_verdict_after_keys.png |
| F01 | LongRun: 3 worlds, no leaks | pass | S00_verify_run2.txt |
| F02 | Frame time at 400+ people, 1× and 4× | pass (p99 4.0 ms at both speeds) | F02_perf_400_speed1.txt, F02_perf_400_speed4.txt |
| A01 | Catalog loads | pass (SmokeTest; release log "108 sprites loaded") | S00_verify_run2.txt |
| A02 | World/people pixel art, "+N" | pass | A02_town_year45.png, A03_lost_town.png |
| A03 | Lost-town look | pass | A03_lost_town.png |
| A04 | Emotes | pass (balloons visible, LongRun peak 8/20 shown) | A02_town_year45.png, S00_verify_run2.txt |
| A05 | Pixel UI skin | pass | L12_verdict.png, D01_three_cards.png |
| C01 | `docs/credits.md` + licence files | pass | repo |
| C02 | Licences in the shipped build | **fail** (B09) | C02_zip_listing_non_dll.txt |
| H | Careless-player hunt | done, see below | QA_hunt_log.txt, QA_hunt2_log.txt |

### Careless-player hunt (≈ 20 min of scripted play)
- H01, three powers on one frame: applied in order, no error.
- H02, pause then answer on the same frame: refused, as designed.
- H03/H03b, answer then pause: B04.
- H04, answer on the countdown's last tick: the answer wins, no timeout.
- H05, 600 random key presses (bound and unbound): no error, state sane.
- H06, clicks on the top bar, side panel, empty rail and outside the window: nothing happens.
- H07, an answer plus 4 Reset clicks in two frames: one clean Verdict.
- H08, double-clicking "Begin a new world" then Reset ×2: one new world, then a Verdict for a 1-tick run. No crash.
- H09, ten resets in a row: no leftover effects or emotes, clean shutdown.
- H10, minimise and restore mid-run: fine.
- H11, 60 s of real time at 4×: 120 FPS, 57 MB static memory.
- Board in a lost town: opens.
- Window resizes mid-run: R checks.
- No `ERROR`/`Exception`/`FATAL`/`leaked` line from the game in any run; the only failures in the QA logs are the
  helper's own early bugs, fixed and re-run.

### F02 – performance
Rendered window 1280×720, vsync off, seed 42 fast-forwarded to 441 people (year 60), one speed per process:

| Speed | Frames in 60 s | Avg | p99 | Max | People | Note |
|---|---|---|---|---|---|---|
| 1× | 21,201 | 2.83 ms (353 fps) | 4.03 ms | 15.28 ms | 441 → 445 (≤ 475) | lost after 11 s |
| 4× | 25,719 | 2.33 ms (429 fps) | 4.03 ms | 27.10 ms | 441 → 0 | lost after 3 s, town died out (Lose – The Deaf God) |

Memory: the game process's working set ≈ 294 MB at 441 people (tasklist, during the 1× probe). Godot static memory
was 57 MB after 60 s at 4× in a small town (H11). LongRun: 3 worlds, no leaks. **Pass** – far below the 33 ms budget
on this machine. A weaker machine was not tested.

## Next actions (priority order, nothing fixed here)

1. Rebuild both zips from the tag `v0.2-preview` (or move the tag to the build's source) so the published binaries
   match a reachable commit; bump the version string from `0.1.0` (B02).
2. Decide whether the public build records the playtest log by default. Either ship it off, or say plainly in the
   release README.txt that it records locally, where, and how to turn it off (B03).
3. Add the Godot (and .NET runtime) licence/third-party notices to the zips, e.g. a `LICENSES.txt` next to
   README.txt (B09).
4. B04: apply answers already queued before a pause instead of refusing them (or refuse only commands issued while
   paused).
5. B01: make the first `--import` on a fresh clone clean (e.g. import twice in `verify.sh`, or stop the project theme
   loading textures that aren't imported yet). CI and new contributors hit it.
6. S4 polish: B05 (new world inherits pause), B06 (plurals), B07 (slot order vs. doc), B08 (stale tooltip),
   B10 (README "Latest release"), B11 (minimum window size / text at small sizes).
7. Still to run by a person: physical mouse/keyboard on the release exe (playtest-1a's manual checks), the Linux
   build on a real desktop, and the G/T/N markers with the log on.

## Files written outside the repo

Nothing was deleted or moved outside the repo. Written:
- `C:\dev\spg-qa\` – this git worktree (branch `qa/v0.2-preview`, registered in `C:\dev\stop-playing-god\.git\worktrees\spg-qa`).
  Its untracked `qa-scratch\` (not to be committed) holds:
  - the unzipped Windows and Linux release builds;
  - the redirected user-data folders `appdata-u01`, `appdata-u04`, `appdata-qa`, `xdg-linux`;
  - `verify.sh` logs, launch logs and the Linux run logs.
- `%APPDATA%\Godot\app_userdata\STOP PLAYING GOD!\logs\godot.log` and two dated `godot2026-12-12T21.04.*.log` – Godot's
  own file logging from the `verify.sh` Godot steps (those were not redirected). The SmokeTest and LongRun cleared
  their own `playtests-smoke` / `playtests-longrun` folders; `runs\` and `playtests\` were not touched.
- `%APPDATA%\Godot\editor_settings-4.7.tres` – rewritten by `godot --import`.
- Nothing inside the WSL distro (`XDG_DATA_HOME` pointed at `qa-scratch\xdg-linux`).
