# Bugs – v0.3-preview

All: build `0aa9691`, Godot 4.7.2, Windows 11. All open.

### B01 — A trial's facts in the inspector change while its card is open, so the right answer reads as the wrong one   [S2] [open]
Steps: 1. All four laws on from tick 0, seed 1005  2. At tick 2398 "Finn Wicker accuses Pella Gristle of theft."  3. Press Find and read the inspector  4. Punish, as "Last break: not hungry" suggests
Expected: the inspector shows the facts the trial is judged on (made hungry → pardoning is right)
Actual: it shows the accused's *latest* break ("last: Limit of Children", "not hungry"), and Punish is judged Wrong. Breaks after the charge also turn a false charge's "0 this year" into "1 this year" (seed 1001, tick 4519, Kip Oakes).
Frequency: 34 of 169 trials on seeds 1000–1019 show a wrong fact at some moment (7 of 12 hungry, 4 of 8 false charges, 23 of 149 others), half of them within 8.6 s at 1×. A player who follows the facts is right on trials with a right answer 100 % of the time at once, 80 % after 5 s, 65 % after 10 s, 45 % after 20 s (seeds 1000–1099). The other new cards stay at 100 %.
Evidence: `evidence/B01_trial_fact_drift.png`, `evidence/B01_latency_100_seeds.txt`, `[DRIFT]` lines in `evidence/qa_scene_output.txt`
Why S2: §B6 and D85 rest on facts that decide the answer and "cannot drift" (`TrialKind.cs:17`). The hunger half was already in v0.2.1; the false-charge half is new. `--report verdict` answers instantly, so its 100 % fact-checker hides this.
Suspected area: `DemandFacts.LastBreakMadeHungry` and the yearly count are live for a Trial; `Trial.MadeHungry` and `IsFalse` are fixed when it is raised.

### B02 — A fight's dust puff can appear on empty ground, far from both fighters   [S3] [open]
Steps: 1. All laws, seed 1014  2. Play from tick 3000 at 1×  3. Leave the feud card between the Thatchers and the Oakes family unanswered
Expected: the puff where the two are fighting
Actual: the fighters stand 11–15 tiles apart and the puff is halfway between them, on bare ground
Frequency: 4 of 5 fights in two small towns (seeds 1002, 1014). In big towns about a quarter of puffs had the two over 4 tiles apart, a rough figure because several fights overlap there.
Evidence: `evidence/B02_puff_between_fighters.png`, `[PUFF]` lines in `evidence/qa_scene_output.txt`
Suspected area: `EmoteTriggers` puts the puff at the midpoint once each has reached their *own* spot; nothing brings them together.

### B03 — Years in the inspector are one behind the clock   [S3] [open]
Steps: 1. All laws, seed 1009, tick 3890  2. Select Tova Juniper, who holds a grudge formed at tick 3661
Expected: "year 51", what the top bar said when it happened
Actual: "Grudge: Tilde Alder (saw them steal, year 50)". Grudges, accusers and feuds share it; the order of events is still right.
Frequency: always
Evidence: `[YEAR]` line in `evidence/qa_scene_output.txt`
Suspected area: `Hud.cs:263` shows `YearAt + 1`; lines 686 and 721 show `YearAt`.

### B04 — Board: a row with all four law letters runs under the scroll bar   [S3] [open]
Steps: 1. Open the board (V)  2. Find someone who broke all four laws
Expected: C S R W readable
Actual: the W touches or runs under the scroll bar, and the red "recent" dot covers the last letter, also on some three-letter rows
Frequency: every four-letter row (2 of 323 people on seed 1009)
Evidence: `evidence/B04_board_letters.png` (Nella Hollow, Lune Alder), `docs/screenshots/v0.3-i3/board.png` first row

### B05 — The feed says "Villager 8 is not alive."   [S4] [open]
Steps: 1. Select someone  2. Press X, Shift+B and X in the same frame
Expected: a name, or nothing
Actual: an internal id in the feed, twice. No power is charged.
Frequency: only when a power follows a smite within the same game hour
Evidence: `evidence/B05_villager_id.png`

### B06 — "The Thatchers and the Oakess fought it out."   [S4] [open]
Steps: any feud with the Oakes family (seed 1014, tick 3060)
Expected: "the Oakeses"
Actual: "the Oakess", in the feed, on the card and on its button
Frequency: always for that surname
Evidence: `evidence/B06_oakess.png`
Suspected area: `demands.json` `familyName` and `sideLabel` add a bare "s".
