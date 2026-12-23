# QA test plan – v0.3-preview

Build `0aa9691` (`claude/v0.3`), Windows 11, Godot 4.7.2, GTX 1070. Sources: `docs/design-v0.3.md` Part B, D107–D128 (later decisions win).
Seeds 1000–1019 unless noted. "Scene" = a throwaway Godot scene that plays the real main scene with synthetic mouse and keyboard input
(not committed); "probe" = a throwaway console program on `Spg.Core`.

| Id | Source | Check | Kind | How | Pass if |
|---|---|---|---|---|---|
| C01 | AGENTS.md | Full verify, also in a fresh clone | integration | `tools/verify.sh`, `tools/verify-fresh.sh` | all pass, no ERROR or leak line |
| C02 | §B7 | Spiral, collapse, verdict players, ripple, social, charity, cards, system cost | logic | SimRunner reports | targets of §B7 / D112–D128 |
| C03 | §B7 | Rendered p99, 420+ people, one selected | performance | `Perf.tscn`, median of 3 | ≤ 7 ms at 720p, ≤ 10 ms at 1080p |
| C04 | §B6 | Every option of every card gets the designed tag; no criterion added | logic | probe; diff against v0.2.1 | 0 mismatches |
| C05 | §B6 | The inspector's facts decide the right answer | logic, UI | probe, scene | following the facts is never judged Wrong |
| C06 | §B4 | Tie caps, no ties to the dead, value ranges | logic | probe | 0 violations |
| C07 | plan | State round-trips with each kind of card open | logic | probe | same future after 400 ticks |
| V01 | §B4 (9) | A riot begun by a clique | visual | scene | torches, anger, "It began with…" |
| V02 | §B4 (4) | A fight's scuffle puff | visual | scene | dust where the two fight |
| V03 | §B4 | Every interaction shows on the map | visual | scene, 3 seeds × Normal and Fast | its balloon is seen |
| V04 | D119 | An effect for every answer | visual | scene, 19 card/option pairs | balloon or burst within 1 s |
| V05 | §B5 | Lines, legend, Ties, R/P marks, emote budget ≤ 20 | UI | scene | shown, readable, within budget |
| V06 | F1 | No black at any zoom, 1280×720 to 3440×1440 | visual | pixel scan, 8 sizes, every zoom, 5 positions | none |
| V07 | F1 | Staged Verdict, and skipping it at each stage | visual | scene | complete in about 10 s; a click completes it |
| V08 | F1 | Version line, app icon, exported .exe | visual | export, launch, close | right version and icon, clean log |
| V09 | F1 | Clock and calm walking | visual | repo smoke test only | see report |
| V10 | brief | Readable at 1280×720 with 400+ people | visual | scene, 421 people | nothing unreadable beyond the known v0.4 items |
| H01–H10 | brief | Careless player: rail spam, pause, dead selection, single-target powers, Shift, decree flip, smite with the card open, resets, key mash | UI/input | scene | no crash, softlock or wrong charge |
| R01 | v0.2.1 list | B01–B11, N01–N03 | regression | scene, scripts, reading | still fixed |
