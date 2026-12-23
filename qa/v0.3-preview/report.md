# QA report – v0.3-preview

Build `0aa9691` (`claude/v0.3`), tested 2026-12-23 by a session that did not build it. No game code, data or tests were changed.

## Verdict: FAIL

One open S2 (B01): on trials, the facts the player is told to check can change under them and point to the wrong answer.
Everything else is S3 or S4. With B01 fixed and rechecked, this build would be PASS WITH NOTES.
If you rate B01 S3, because its hunger half already shipped in v0.2.1, it is PASS WITH NOTES today.

| S1 | S2 | S3 | S4 |
|---|---|---|---|
| 0 | 1 (B01) | 3 (B02, B03, B04) | 2 (B05, B06) |

## Results

| Id | Result | Notes |
|---|---|---|
| C01 | pass | also in a fresh clone; no ERROR or leak line |
| C02 | pass, 2 notes | see the numbers below |
| C03 | pass | see the numbers below |
| C04 | pass | 0 mismatches; no criterion added; no prophet answer changes a law |
| C05 | **fail** | B01. Confession, Feud, Ringleader and Prophet: 100 % |
| C06 | pass | 1.09 million villager-days. New partners stay listed as friends for up to a day; harmless |
| C07 | pass | 148 cases. The game has no save menu, so this is the serializer |
| V01 | pass | seen on seeds 1005 and 1011: torches, anger, "It began with Dirk Wicker and friends." |
| V02 | pass, B02 | the puff exists and is small; its place is often wrong |
| V03 | pass | below |
| V04 | pass | 19 of 19 card/option pairs |
| V05 | pass, B03, B04 | never more than 20 balloons or 5 alerts |
| V06 | pass | 8 sizes; at most 0.12 % near-black pixels, which are outlines in the art |
| V07 | pass | complete at 10.2 s; left click completes it at 0.3, 2.5 and 4.5 s; right click and wheel do not skip |
| V08 | pass | v0.3.0 · 0aa9691, halo-and-bolt icon, clean log, closes normally |
| V09 | partly run | the repo's own smoke test passes; I did not measure the clock or walking speed myself |
| V10 | pass | 421 people: panels, cards and board readable; the plaza is the known v0.4 crowd |
| H01–H10 | pass, B05 | below |
| R01 | pass, 2 old notes | below |

## Numbers against docs/progress.md (seeds 1000–1019)

| Target | Claimed | Measured |
|---|---|---|
| Spiral 12–19 min, no laws / all laws | 14.8–15.1 / 16.3–16.9 | 14.8 / 16.2, all 20 seeds in range |
| Collapse | 3.6 min | 3.6 min |
| Fact-checker / always-harsh | on target | 100 % / 20 % (limit 30 %) |
| Ripple ≥ 3× | pass | lowest 4.8× |
| Social: friends, loners, hubs (all laws) | on target | median 2, 12 %, 24 % |
| Charity prevents ≤ 20 % of thefts | pass | 4.5 % with laws, 1.0 % without |
| v0.3 systems ≤ 3 ms per game day | 1.66 / 1.15 | 1.71 / 1.15 |
| p99 at 720p ≤ 7 ms, no laws / all laws | 5.48 / 5.34 | 5.35 / 5.63 |
| p99 at 1080p ≤ 10 ms, no laws / all laws | 5.69 / 5.33 | 5.51 / 5.60 |
| Social cards 30–50 %, each kind in ≥ 15 of 20 seeds | on target | 40 %, 16–19 seeds |
| Prophets' claims 40–60 % true | varies by set | **30 % of 33: off target** |

- **Claims:** four more sets (1020–1099) gave 59, 41, 46 and 38 %; all 100 seeds together are about 43 % of 194. That fits the small-sample note in progress.md.
- **Pressure** is off target, as documented since D87. An unanswered card is open 75 % of the time at Normal.

## Rendered play

Seeds 1000, 1006 and 1013 at Normal (years 34–54) and Fast (years 24–62), every card answered by mouse; five more towns watched at 1×.
Shown on the map, of all that happened in the six played runs: gossip 23 of 24, mourning 107 of 107, witnesses 545 of 546, prophets 26 of 27,
fights 27 of 29, quarrels 78 of 86, defiance 306 of 350, charity 1143 of 1333. Chatter gives way first, as designed.

## Careless player

400 clicks on the rail, ten clicks on one option, clicks while paused, answer and pause in one frame, powers on the just-smitten, an inspected
villager dying, Bless one and Inspire one on a child, mourner, ringleader and prophet, Shift with Esc and with a new selection, a decree changed under
a prophet's card (the fact and the judgment both stay put), smiting the prophet and the ringleader with the card open, a reset during a feud and at three
Verdict stages, six resets in a row, 900 random keys. No crash, softlock, double answer or wrong charge.

## v0.2.1 list

B01, B03, B05, B06, B08, B11 and N03 rechecked and still fixed. B04: an answer followed by a pause in the same frame is kept. B07 was seen only in passing.
Not rechecked: B02, B09 and B10, which concern the release package.
N01 and N02 are still open in the text: `README.md` and `tools/release/README.txt` put REC in the "top bar", and the release README says the log is written only at the Verdict.

**Known v0.4 items:** none is bad enough to hold the release. The crowded plaza is the worst: with 421 people a "+233" badge covers most of the town.

## Not run

- Real alt-tab with Shift held. I minimised the window with a synthetic Shift, which cannot show whether Windows' missing key-up leaves the labels stuck.
- Closing the window by mouse while a card is open. Quitting with a card open and closing the exported game were each clean, separately.
- Linux build; any window on a second monitor; human playtest.

## Next

1. Fix B01: show the trial's own recorded facts. Add a test that breaks another law while the card is open, and let the fact-checker report answer after a delay.
2. B02, B03 and B04 are small and visible in v0.3's new features; worth doing with B01.
3. B05, B06, N01 and N02 are wording.
