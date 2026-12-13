# Bugs – v0.2-preview

Build: tag `v0.2-preview` = `73bb1ae` (source), release zips in `C:\dev\spg-media\release\` (built from `ca4ff1e`,
see B02). Engine/platform: Godot 4.7.2 .NET (mono, GL Compatibility), Windows 11, NVIDIA GTX 1070, 3840×2160 screen.
"Scripted" input = `godot/Tests/QaRun.cs` pushing key/mouse events through `Input.ParseInputEvent` (the user declined
desktop control of the game window, so no physical mouse/keyboard was used). All open; no fixes applied.

Severity: S1 crash / softlock / can't finish / data where it shouldn't be · S2 documented rule or number wrong, major
visual or input break · S3 minor · S4 polish.

No S1 or S2 found.

---

### B01 — A fresh clone fails `tools/verify.sh`: first `godot --import` prints 64 `ERROR:` lines   [S3] [open]
Build: 73bb1ae   Platform: Windows 11, Git Bash, Godot 4.7.2 mono console
Steps: 1. `git worktree add … v0.2-preview` (no `.godot/` folder)  2. `GODOT=…console.exe bash tools/verify.sh`
Expected: `ALL CHECKS PASSED` (CLAUDE.md: any `ERROR:` line is a failure)
Actual: dotnet build/test/SimRunner pass, then `godot --import` logs `ERROR: Failed loading resource:
res://assets/pixel-ui-pack/ui/panel.png` (and the other 18 Pixel UI textures, each twice), so the script exits 1.
A second run of the same script passes (`ALL CHECKS PASSED`). Looks like the project theme
(`gui/theme/custom = res://art/ui_theme.tres`) loads its textures before they have been imported.
Evidence: evidence/S00_verify_run1_fresh_clone.txt, evidence/S00_first_import.txt, evidence/S00_verify_run2.txt
Frequency: 1/1 fresh checkouts (run 2 on the same checkout passes). Player impact: none; CI / new contributors hit it.

### B02 — The release zips were built from `ca4ff1e`, a commit on no branch or tag, not from the tag `73bb1ae`   [S3] [open]
Build: release zips dated 2026-12-10 23:24
Steps: 1. Unzip the Windows zip  2. Read the product version of `Spg.Core.dll` / `StopPlayingGod.Godot.dll`
3. `git branch -a --contains ca4ff1ee`
Expected: the published `v0.2-preview` binaries are built from the tagged commit, so the release is reproducible.
Actual: all three assemblies report `1.0.0+ca4ff1ee97bc…`; that commit is reachable from no branch or tag. Its tree
differs from `73bb1ae` only by 7 extra files, `godot/Tests/Trailer*.cs` (1,140 lines of trailer tooling), which are
compiled into the shipped `StopPlayingGod.Godot.dll`. Game code (`src/`, `godot/Scripts/`, data) is identical, so the
behaviour tested here is the same. The playtest log also stamps the build as `0.1.0+ca4ff1e` (version still 0.1.0).
Evidence: evidence/S01_release_provenance.txt, evidence/U04_default_launch_files.txt
Frequency: 3/3 assemblies.

### B03 — The public release records a playtest log for every player by default (● REC, files on every quit, questionnaire)   [S3] [open]
Build: release zip (ca4ff1e)   Platform: Windows
Steps: 1. Run `StopPlayingGod.exe` with no arguments (as a stranger from itch.io would)  2. Play ~20 s  3. Close the window
Expected: (design question) the private 1a playtest instrument is either off in a public build, or the release's own
README.txt says plainly that it records and where.
Actual: `ui.cfg` gets `[playtest] log=true`; on quit the game writes `playtests/run-…-seed….json` and `.md` into
`%APPDATA%\Godot\app_userdata\STOP PLAYING GOD!\` (also after every Verdict, with the 1–5 questions panel). The
release README.txt only says "Optional: --no-playtest-log (no local playtest log)". Local only, nothing is sent, and
the repo README documents it – hence S3, not S1.
Evidence: evidence/U04_default_launch_files.txt
Frequency: 1/1.

### B04 — An answer clicked just before pausing is thrown away if anything else is done while paused   [S3] [open]
Build: 73bb1ae   Input: scripted (same frame); timing window in real play ≈ one tick (≈ 140 ms at 1×, ≈ 190 ms at ¾×,
longer with the 0.6× aiming slow-down)
Steps: 1. Running, with a card open  2. Click an option (e.g. Grant on a prayer for food)  3. Press Space before the
next tick  4. While paused, press B (or toggle a law / click another option)  5. Unpause
Expected: the answer given while time ran is applied (design 2.1: "an answer queued on the tick a countdown ends
wins"; 2.4: only commands *issued* while paused are refused).
Actual: Core's `ApplyPendingCommands` rejects every queued non-Reset command, including the earlier answer:
`AnswerDemandCommand: Time stands still. Let it run to answer.`; the card stays open after unpausing and may time out.
Evidence: evidence/QA_hunt_log.txt (H03b), evidence/H03b_answer_then_pause_then_bless.png
Frequency: 2/2 (scripted).

### B05 — A new world starts paused when the old run ended paused   [S4] [open]
Build: 73bb1ae
Steps: 1. Pause (Space)  2. THE RESET twice (allowed while paused)  3. On the Verdict, click "Begin a new world"
Expected: a fresh world that runs (or at least an obvious "paused" cue).
Actual: the new world starts paused: speed 0, powers greyed, only the pause button highlighted in the top bar.
Evidence: evidence/L13_new_world.png, evidence/QA_main_log.txt (L14)
Frequency: 1/1.

### B06 — Singular/plural: "You inspired 1 villagers.", "1 divine acts"   [S4] [open]
Steps: Inspire with one villager in range; end a run with one divine act.
Expected: "1 villager", "1 divine act". Actual: plural.
Evidence: evidence/K12_hover_tooltip_bless.png (feed), evidence/L16_verdict_after_lost_town.png (stats line)
Frequency: 2/2.

### B07 — Rail slots are not ordered by time left   [S4] [open]
Source: design-v0.2 §2.6 "Slots are ordered by time left (most urgent on the left); a card keeps its slot while open".
Steps: play to three open cards.
Actual: slots read 15 s / 1 s / 25 s – the most urgent card is in the middle. The two rules in §2.6 conflict once a
slot frees up; the build keeps the slot (no reshuffle), so "most urgent on the left" does not hold. Doc or design call.
Evidence: evidence/D01_three_cards.png, evidence/QA_main_log.txt (D01)
Frequency: 1/1 observed.

### B08 — A tooltip shown while paused keeps its paused text after unpausing   [S4] [open]
Steps: 1. Pause  2. Rest the cursor on Bless (tooltip: "Time stands still… (THE RESET still works.)")  3. Unpause
with Space without moving the mouse
Actual: the paused tooltip stays up while time runs and the button is enabled again.
Evidence: evidence/D01_three_cards.png (tooltip over the side panel while running at 1×)
Frequency: 1/1 (scripted cursor; a real cursor that does not move behaves the same way in Godot).

### B09 — The shipped build carries no Godot / third-party licence notices   [S3] [open]
Steps: list the Windows zip (README.txt, exe, data folder only).
Expected: Godot's MIT licence asks for its copyright and licence text to ship with the game (plus the third-party
notices of the engine and the .NET runtime); README.txt promises "Credits and licence".
Actual: README.txt names "Made with Godot Engine (MIT licence)" and points to the repository for the rest; no licence
text is in either zip, and the game has no credits screen. The Kenney art is CC0 (no notice needed) and
`docs/credits.md` + `godot/assets/*/License.txt` are complete in the repo (C01 passes).
Evidence: evidence/C02_zip_listing_non_dll.txt
Frequency: 2/2 zips.

### B10 — README at the tag is stale for this release   [S4] [open]
Actual: README.md says "Latest release: **v0.1-prototype**" and that the playtest log runs "on the v0.2 playtest
branch" (it runs in the public build, B03). Release README.txt says "Saves and run archives go to Godot's user data
folder" – there are no saves.
Evidence: README.md lines 5 and 189 at 73bb1ae; release README.txt
Frequency: n/a.

### B11 — Small windows downscale text badly; no minimum window size   [S4] [open]
Steps: resize the window to 800×600 or 640×360.
Actual: layout holds (no overlap, no cut card text – R checks pass), but prose is downscaled with dropped pixels
("Worsh p", "Limit of Ch ldren") and is barely readable at 640×360. Nothing stops the window going smaller.
Evidence: evidence/R_800x600.png, evidence/R_640x360.png
Frequency: 2/2 sizes below 1280×720 width.

---

## Notes for the human playtest (not bugs)

- On first launch the expanded legend covers about a third of the map at 1280×720 (L01).
- The Verdict of a run where the god answered nothing said "3 of your 18 rulings fell on the wrong side" – the
  rulings were all timeouts. Consistent with design 2.1 (silent answers are judged), but "your rulings" may read
  as unfair.
- The first card came in year 12 (seed 42), later than "from year 8" in README – `minPopulation 8`
  in `demands.json` also gates it, so this is config, not a bug.
- `G`/`T`/`N` markers do nothing with `--no-playtest-log` (as documented); not tested with the log on.
