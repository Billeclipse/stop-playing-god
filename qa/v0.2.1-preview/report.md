# QA re-check – v0.2.1-preview

Tester: a fresh Claude session that did not build the fixes. To decide pass/fail it used only the v0.2 QA files
(`qa/v0.2-preview/` on `origin/qa/v0.2-preview`), the design docs, the release folder and the tag.
`docs/decisions.md`, `docs/progress.md` and the fix commits' messages were not opened.
Date: 2026-12-13.
- Source: tag `v0.2.1-preview` = `bd4090e`, worktree `C:\dev\spg-qa21`, branch `qa/v0.2.1-preview`.
- Release: `C:\dev\spg-media\release-v0.2.1\` (both zips + `notes.md`).
- Machine: Windows 11, GTX 1070, 3840×2160 screen.

How it was run:
- `tools/verify-fresh.sh v0.2.1-preview`, with `GODOT` set to the 4.7.2 mono console binary and `APPDATA` pointed into
  `qa-scratch/`.
- The release exe was launched four times (no flags, `--playtest-log`, both flags, and an old `ui.cfg` with
  `log=true`). Each launch had its own empty scratch `APPDATA` and was closed with WM_CLOSE.
- Playing the game used the v0.2 QA helper, `godot/Tests/QaRun.tscn`, brought over unchanged, plus one QA-only file,
  `godot/Tests/QaRecheck.cs`. The helper got:
  - new parts `recheck`, `log`, `hunt3` and `tooltip`;
  - a `--respect-flags` switch, so the `log` part uses the launch's own playtest flags instead of forcing the log off;
  - three helper race fixes, described below.

  Input is synthetic (`Input.ParseInputEvent`) in a real rendered 1280×720 window, as in the v0.2 pass, because
  desktop control was declined. The exe itself got no input. All game runs used `--no-archive`; every part except
  `log` also used `--no-playtest-log`.
- No file under `src/`, `godot/Scripts/`, `godot/art/`, config JSON, `tests/` or `tools/` was changed.

## Verdict: **PASS**

All 11 v0.2 bugs are verified fixed, including the owner's calls on B03 (log off by default, on with
`--playtest-log`) and B07 (a card keeps its slot).

A fresh clone passes `verify.sh` on the first run. The release contents and provenance are right. The full loop, the
window sizes, the 60 s run at 4× and the careless-player hunt found no `ERROR:`, `SCRIPT ERROR:`, `Exception`, `FATAL`
or `leaked` line from the game.

Three new S4 polish notes were found (no S1, S2 or S3). Two are doc wording, and one is a tooltip that closes instead
of updating.

Strictly, the skill's definition of PASS needs every check run, and two checks were not run (below):
- physical input on the release exe;
- the Linux build's visuals.

Both were also "not run" at v0.2 and neither touches a fix. Read the verdict as **PASS (with three S4 notes)**.

## B01–B11

| Bug | Sev | Status | Evidence (re-run of the v0.2 repro) |
|---|---|---|---|
| B01 fresh clone fails `verify.sh` (first import errors) | S3 | **verified** | `verify-fresh.sh v0.2.1-preview` in a new worktree with no `.godot/`, `bin/` or `obj/`: 441/441 tests, SimRunner, import with 0 error lines, Godot build, `SMOKE TEST PASSED`, `LONG RUN PASSED`, `ALL CHECKS PASSED`, tree clean, `FRESH CLONE VERIFY PASSED (bd4090e)`, exit 0 – S00_verify_fresh_clone.txt |
| B02 zips built from an unreachable commit, version 0.1.0 | S3 | **verified** | `Spg.Core`, `Spg.Playtest` and `StopPlayingGod.Godot` in both zips report `0.2.1.0` / `0.2.1+bd4090e441f7…`. That is the tag's commit, on `main`. The zip sha256s match notes.md. The playtest log stamps `0.2.1+bd4090e`. No trailer tooling is compiled in (the test scenes listed are the repo's own) – B02_assembly_versions.txt, U05_playtest_summary.md |
| B03 playtest log on by default | S3 | **verified** | Release exe, no flags, empty APPDATA: only `ui.cfg` (`[legend] seen=true`), `logs/` and the shader cache were written; no `playtests/` (U01_default_exe_launch.txt). An old `ui.cfg` with `[playtest] log=true` is not read: nothing recorded (U07_*). In game with no flag: no ● REC, no questions panel beside the Verdict, no log file (U01_running_no_rec.png, U01_verdict_no_questions.png, QA_log_off_log.txt). `--playtest-log` turns it on; see "Playtest log" below |
| B04 answer lost if something is done while paused | S3 | **verified** | Repro × 4 variants. Each time an option was clicked and Space pressed on the same frame (same tick, 1 command pending). While paused one of four things happened: B pressed (refused: "Time stands still…"), a law clicked, another card's option clicked, or nothing. On resume the earlier answer applied **exactly once** in all four: card closed, no timeout, outcome in the feed. Two full runs – QA_recheck_log.txt, B04_bless_paused.png, B04_nothing_paused.png. Hunt H03b and H25 (40 rounds of random answer/pause mashing) also found no lost, doubled or answered-then-timed-out cards |
| B05 new world starts paused after a paused end | S4 | **verified** | Pause → THE RESET ×2 → "Begin a new world" gave speed 1×, ticks advancing, powers not held (B05_new_world_after_paused_end.png). The same holds after a run ended paused at 4× (H23: 1×) and in the main loop (L14: speed 1) |
| B06 "1 villagers", "1 divine acts" | S4 | **verified** | Inspire on a villager with nobody else within 6 tiles shows the feed line "You inspired 1 villager." (B06_inspire_one_villager.png). A run with one Bless (or one Inspire) then Reset shows "1 divine act" in the stats (B06_verdict_one_divine_act.png). Seen elsewhere: "You stepped in only 1 time", "0 laws broken", "3 villagers" |
| B07 slots not ordered by time left | S4 | **verified** (doc) | design-v0.2 §2.6 now says a card keeps its slot. A new card takes the leftmost free slot, so slots are *not* ordered by time left, and each card's bar shows its own time. That matches what the build does (B07_three_cards.png, QA_main_log.txt) |
| B08 paused tooltip keeps its text after unpausing | S4 | **verified** | Pause, rest on Bless (tooltip "Time stands still…"), Space without moving the mouse. The paused text no longer stays up while time runs, and the button's tooltip text switches back to the cost text (B08_paused_tooltip.png → B08_after_unpause_no_mouse_move.png). New S4: the tooltip closes on each flip and shows again only after a mouse move – **N03** |
| B09 no Godot / third-party licence notices in the zips | S3 | **verified** | Both zips: `README.txt`, `LICENSE.txt` (MIT), `CREDITS.txt` (Kenney CC0 packs), `GODOT-LICENSE.txt`, `GODOT-COPYRIGHT.txt` (the engine's third-party notices) and `DOTNET-THIRD-PARTY-NOTICES.txt`. README.txt's "Credits and licences" section names each file – C02_zip_listing.txt, B10_release_README.txt |
| B10 stale README | S4 | **verified** | README.md: "Latest release: v0.2.1-preview", playtest log "you switch on with `--playtest-log`", "Off by default". Release README.txt: "There are no saves", flags and folders match the behaviour (U01/U05/U06/U07). Remaining nits in the same docs are new: N01, N02 |
| B11 small windows downscale text, no minimum | S4 | **verified** | Asking for 800×600, 640×360, 1024×600 or 1279×719 leaves the window at 1280×720 (min size 1280×720), also while paused and after maximise/restore (H26). Larger sizes still work (1920×1080, 1600×1200) – B11_asked_640x360.png, R_1600x1200.png, QA_sizes_log.txt |

Counts – v0.2 bugs: 0 open, 11 verified. New: 3 open (S4: N01, N02, N03), see [bugs.md](bugs.md).

| Severity | Open | Verified fixed |
|---|---|---|
| S1 | 0 | 0 |
| S2 | 0 | 0 |
| S3 | 0 | 5 (B01, B02, B03, B04, B09) |
| S4 | 3 (N01, N02, N03) | 6 (B05, B06, B07, B08, B10, B11) |

## Release contents

| Check | Result | Evidence |
|---|---|---|
| Both zips list the game, README.txt, LICENSE.txt, CREDITS.txt and the Godot and .NET notices | pass (201 entries each; same README.txt in both) | C02_zip_listing.txt |
| Assemblies carry 0.2.1 and the tag's commit | pass (`0.2.1+bd4090e…`, Windows and Linux). The exe's own version resource is Godot's (4.7.2) – normal for a Godot export | B02_assembly_versions.txt |
| sha256 of the zips = notes.md | pass (`e56d69dc…` Windows, `752d02ba…` Linux) | B02_assembly_versions.txt |
| README.txt matches the behaviour: flags, where files go, no "saves" | pass, with two wording nits: REC is not in the top bar (N01); the log is also written on quit (N02). `runs/` archiving at a Verdict was not exercised on the exe (no input), and its code is unchanged since v0.2 | B10_release_README.txt, U0*_exe_launch.txt |

## Default launch of the release exe, and the playtest log

| Id | Check | Result | Evidence |
|---|---|---|---|
| U01 | Exe, no arguments, empty scratch user data | pass: exit 0, no error line, writes only `ui.cfg`, `logs/godot.log` and the shader cache. In-game (source build, no flag): no ● REC, no questions panel, no log after a whole run and a second run | U01_default_exe_launch.txt, U01_running_no_rec.png, U01_verdict_no_questions.png, QA_log_off_log.txt |
| U05 | `--playtest-log` | pass. Exe: on quit it writes `playtests/run-…-seed….json` + `.md`, stamped `0.2.1+bd4090e`. In game: ● REC shows; G/T/N each say "Marked: good tension / too much / bored" in the feed, also while paused; the questions panel shows beside the Verdict; answers save into the `.md`; the second run still records. "Not run" at v0.2 – now run | U05_playtest_log_exe_launch.txt, U05_running_with_rec.png, U05_verdict_with_questions.png, U05_playtest_summary.md, QA_log_on_log.txt |
| U06 | `--playtest-log --no-playtest-log` | pass: nothing recorded (off wins) | U06_both_flags_exe_launch.txt |
| U07 | Old `ui.cfg` with `[playtest] log=true`, no flags | pass: nothing recorded; the key is left in the file but ignored | U07_old_cfg_log_true_exe_launch.txt, U07_old_ui_cfg.txt |
| U-VIS | Screenshot of the exe's own window | **not run**: the exe window opened behind the desktop app, and a passive screen capture got the app, not the game. Bringing it to the front would need desktop control (declined). The same visuals were captured from the source build at the tag (same assemblies' code) | – |

## Regression sweep

| Id | Check | Result | Evidence |
|---|---|---|---|
| S00 | `tools/verify-fresh.sh v0.2.1-preview` | **pass** on the first run (see B01) | S00_verify_fresh_clone.txt |
| L01–L17 | The full loop: launch → play → pause → speeds → laws → powers → answer and time out cards → THE RESET (first click arms, second ends) → Verdict → keys on the Verdict → new world → second run without leftovers → lost town ending itself → quit | **pass**. The `main` part again prints "2 failed checks", the same two helper limits as at v0.2, not game bugs. K08b presses Left at fit zoom, where the axis is clamped (the `arrows` part redoes it zoomed in: pass). D12 is checked before the first trial (a trial did come up in the second run: SUMMARY kinds prayer, strangers, trial) | QA_main_log.txt, L01_first_frame.png, L11_reset_armed.png, L12_verdict.png, L13_new_world.png, A03_lost_town.png, L16_verdict_after_lost_town.png, D08_paused_card_tooltip.png |
| K | Controls (Space, 1–4, B/X/I, Esc, L, V, C, WASD, arrows, wheel, right/middle drag, click select, Find) | pass | QA_main_log.txt, QA_arrows_log.txt |
| R | Window sizes 1280×720, 1920×1080, 1024×600, 800×600, 640×360, 1600×1200 | pass. The three small ones are held at the 1280×720 minimum; no rail/map overlap; no cut card text | QA_sizes_log.txt, R_1920x1080.png, R_1600x1200.png |
| H11 | 60 s of real time at 4× | pass: year 26, 36 people, 523 FPS, 57 MB static memory, no errors | QA_hunt2_log.txt, H11_after_60s_at_4x.png |
| P01 | Pause mid-smite | pass (effect frozen, gone after resume) | P01_paused_mid_smite.png |
| H01–H09 | v0.2 hunt (powers on one frame, pause/answer same frame, answer on the last tick, 600-key mash, clicks outside, Reset during an answer, double New world + Reset, 10 resets in a row) | pass, no errors. H03b now: the answer given before the pause went through on resume (B04) | QA_hunt_log.txt |
| LOG | Any `ERROR:` / `SCRIPT ERROR:` / `Exception` / `FATAL` / `leaked` from the game in any run | none. The only `Exception` lines in early logs were the helper's own `InvalidOperationException`s (see "Helper fixes"); the logs in `evidence/` are the final re-runs | QA_*_log.txt |

## Careless-player hunt (≈ 10 min of scripted play, around the changed areas)

- **H21:** 7 quick pause flips with the cursor on a card option. No error; card state right. The tooltip closes on
  each flip (N03).
- **H22:** an answer, pause and THE RESET ×2 within two frames. One clean Verdict; the queued answer was applied
  before the end.
- **H23:** a run ended paused at 4×, then a new world. It starts at 1×, unpaused.
- **H24:** "Begin a new world" and Space on the same frame. The new world opens paused, with powers held and the
  pause button lit. That is consistent: the Space press toggles pause in the new world. Not a bug.
- **H25:** 40 rounds of random option clicks and Space presses at 4×. No card was answered twice or answered and also
  timed out; the refused clicks were those made while paused.
- **H26:** while paused, asking for 600×300, then maximise and restore. The window stays at 1280×720 or larger and
  the layout recovers.
- **Both playtest flags:** off wins (U06).
- **Tooltips across pause flips:** see N03 and evidence/B08b_tooltip_across_flips.png.

## Helper fixes during the pass (QA code only)

- `hunt` H03b: on v0.2.1 the H03 answer now applies on resume and closed the card the helper meant to use next. The
  helper now waits for another suitable card. This is the B04 fix showing, not a fault.
- `hunt3` H25 tried to click a card's default option, which has no button. It now picks only options that have one.
- `hunt3` matched demand ids across worlds, but ids restart at 1 in each world. The lists are now cleared per run.
- The `recheck` part was re-run after these fixes; its results did not change.

## Not run, and why

- **Physical mouse and keyboard on the release exe:** desktop control was declined. Every input check used synthetic
  engine events on the source build at the tag.
- **Screenshots of the release exe's own window:** see U-VIS. File-level and log checks on the exe were run.
- **Linux build:** listing, notices, versions and README were checked. Not launched (needs WSL with a display; at
  v0.2 it gave no screenshot either).
- **`runs/` archive on the exe at a Verdict:** needs input to reach a Verdict. Not exercised; the code is unchanged
  since v0.2.

## Next actions (nothing fixed here)

1. N03: decide whether the tooltip should stay up and change text on pause or unpause (what notes.md promises), or
   reword the note to "tooltips no longer keep the paused text".
2. N01 and N02: one wording pass over README.md line 192, docs/playtest-1a.md line 9 and tools/release/README.txt:
   - REC sits next to the title in the side panel, not the top bar;
   - the log is also written when you quit.
3. A person should still play the release exe once with a real mouse and keyboard, and run the Linux zip on a
   desktop.

## Files written outside the repo

Nothing was deleted or moved outside the repo. Written:
- `C:\dev\spg-qa21\`: this git worktree, on branch `qa/v0.2.1-preview` (created in the shared repo, registered in
  `C:\dev\stop-playing-god\.git\worktrees\spg-qa21`). Its untracked folders are not to be committed:
  - `qa-scratch\`: the unzipped release builds, the scratch `APPDATA` folders `appdata-*` (every Godot run, including
    `verify-fresh.sh`, used these), the exe launch captures and the full QaRun screenshots;
  - `scratch\fresh-logs-bd4090e\`, from `verify-fresh.sh`, whose temporary worktree `scratch\fresh-bd4090e` removed
    itself.
- The session scratchpad (`%LOCALAPPDATA%\Temp\claude\…\scratchpad\`): two helper scripts (`launch-exe.ps1`,
  `qarun.sh`) and a copy of the v0.2 QA files.
- dotnet's usual build and NuGet caches.
- Nothing was written under the real `%APPDATA%\Godot\`. The newest files there (04:23) are older than this worktree
  (created 04:26) and are not from this pass.
