# New bugs – v0.2.1-preview re-check

Build: tag `v0.2.1-preview` = `bd4090e` (source) and the release zips in `C:\dev\spg-media\release-v0.2.1\` (assemblies
report `0.2.1+bd4090e…`). Engine/platform: Godot 4.7.2 .NET (mono, GL Compatibility), Windows 11, GTX 1070,
3840×2160 screen. Input is synthetic (`godot/Tests/QaRun.cs` + `QaRecheck.cs`, through `Input.ParseInputEvent`), as in
the v0.2 pass – desktop control of the game window was declined. The status of the old bugs B01–B11 is in
[report.md](report.md); this file holds only what is new. Nothing was fixed.

Severity: S1 crash / softlock / data loss · S2 documented rule or number wrong, major break · S3 minor · S4 polish.

No S1, S2 or S3 found.

---

### N01 — The docs put "● REC" in the top bar; it sits next to the title at the head of the side panel   [S4] [open]
Build: bd4090e and the release zips
Steps: 1. Launch with `--playtest-log`  2. Look for ● REC
Expected (README.md line 192, docs/playtest-1a.md line 9, release README.txt "--playtest-log"): "a small REC in the
top bar shows it is on".
Actual: REC is drawn after "STOP PLAYING GOD!" at the top of the right-hand side panel; the top bar has none.
Easy to find, but the text sends a playtester to the wrong place.
Evidence: evidence/U05_running_with_rec.png
Frequency: 1/1.

### N02 — The release README.txt says the playtest log is written "when the Verdict appears"; it is also written on quit   [S4] [open]
Build: release Windows zip
Steps: 1. `StopPlayingGod.exe --playtest-log` (scratch APPDATA)  2. Wait 15 s  3. Close the window
Expected (release README.txt): files in `playtests/` only when a Verdict appears.
Actual: closing the window mid-run writes `run-…-seed….json` and `.md` (End: "quit"). README.md and
docs/playtest-1a.md say so ("… when you quit"); only the release README.txt leaves it out. Writing on quit is
the documented design – this is a doc gap, not a behaviour bug.
Evidence: evidence/U05_playtest_log_exe_launch.txt
Frequency: 1/1.

### N03 — A tooltip closes when time is paused or resumed; its new text shows only after the mouse moves   [S4] [open]
Build: bd4090e   Input: scripted (cursor resting, no motion events between the steps)
Steps: 1. Running at 1×, rest the cursor on Bless until its tooltip shows  2. Press Space (pause)  3. Wait 1.6 s
4. Press Space again (resume)  5. Wait 1.6 s  6. Nudge the mouse 3 px
Expected (release notes.md: "Tooltips update when you pause or unpause, without moving the mouse"): the tooltip
stays up and switches between the cost text and "Time stands still…".
Actual: after each Space the tooltip is gone (three flips, all screenshots without a tooltip). The control's tooltip
text does switch correctly each time, and a 3 px mouse move brings the tooltip back with the right text. So the old
B08 bug (stale paused text while time runs) is gone; only the "without moving the mouse" part of the note is not met.
The same happens with the cursor resting on a card option (H21).
Caveat: the input is synthetic. In v0.2 the same synthetic Space left the tooltip up (B08), so the closing is new
behaviour, not a quirk of the helper.
Evidence: evidence/B08b_tooltip_across_flips.png (one strip: running hover · paused · running · paused · after the
nudge), evidence/QA_tooltip_log.txt, evidence/B08_after_unpause_no_mouse_move.png
Frequency: 3/3 flips, 2/2 runs.
