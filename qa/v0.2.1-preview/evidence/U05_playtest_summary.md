# Playtest – 2026-12-13 04:33:28 · seed 42

| Date | Seed | Build | Real minutes | Years | End | Verdict |
|---|---|---|---|---|---|---|
| 2026-12-13T04:33:28 | 42 | 0.2.1+bd4090e | 0.1 | 17.1 | reset | Lose – “The Impatient Destroyer” |

Window 1280×720, started at Normal. Config: balance.json `9cc3278f72f9`, demands.json `bd0c20f01924`, names.json `bd691984081b`, verdict.json `1064139ad3bd`.
Cards shown: 3 (3 prayer).

## 1. Seconds per card (shown → answered)

| Cards | Answered | Wall median | p25 | p75 | p90 | Unpaused median | p25 | p75 | p90 |
|---|---|---|---|---|---|---|---|---|---|
| all | 1 | 0.9 | 0.9 | 0.9 | 0.9 | 0.9 | 0.9 | 0.9 | 0.9 |
| prayer | 1 | 0.9 | 0.9 | 0.9 | 0.9 | 0.9 | 0.9 | 0.9 | 0.9 |
| at Normal | 1 | 0.9 | 0.9 | 0.9 | 0.9 | 0.9 | 0.9 | 0.9 | 0.9 |

**Your median is 0.9 s per card** (unpaused – the clock the pressure model uses).

The pressure model's prediction for 0.9 s per card on this seed (read the Normal row):

    dotnet run --project tools/Spg.SimRunner -- --report pressure --seed 42 --seeds 1 --latency 0.9

You: **33 %–33 % missed**. 33 % timed out with no hover and no check (surely missed); 33 % timed out in all. The truth is in between: a card can run out while you check it (the model counts that as missed) or be left to run out on purpose (it does not).

## 2. Check loop (Find, inspect the subject, hover their house – before answering)

| Kind | Answered | With a check | Check → answer (median s) | Right with a check | Right without | Right · neutral · wrong (with / without) |
|---|---|---|---|---|---|---|
| prayer | 1 | 0/1 (0 %) | – | – | 1/1 (100 %) | 0 · 0 · 0 / 1 · 0 · 0 |

"Right" / "wrong" are the hidden tags: the Conscience ruling, or for prayers a granted need / a granted whim. A trial left to a calm town, or strangers left to the town, are neutral.
1/1 (100 %) of the answers came within 2 s of the card appearing (no check possible).

## 3. Timeouts

| Kind | Shown | Timed out | Never hovered | Hovered, not checked | Checked, not answered |
|---|---|---|---|---|---|
| prayer | 3 | 1/3 (33 %) | 1 | 0 | 0 |

- 0:03 prayer #2: never hovered; 2 card(s) open; Fastest

## 4. Load (real time from minute 3)

The run was shorter than 3 minutes.
Busiest minute: 1 – 3 raised, 1 answered, 1 timed out.

## 5. Pause

1 pause(s), 0 s in all, median 0.0 s; 0 % began with a card open.
Nothing was refused while paused.

## 6. Speed

Paused 0 s · Normal 4 s · Fastest 0 s

## 7. Markers

- 0:01 **good tension** – no cards open, chaos 0, population 2; next 20 s: 1 answered, 1 timed out
- 0:01 **too much** – no cards open, chaos 0, population 2; next 20 s: 1 answered, 1 timed out
- 0:01 **bored** – no cards open, chaos 0, population 2; next 20 s: 1 answered, 1 timed out
- 0:01 **good tension** – no cards open, chaos 0, population 2; next 20 s: 1 answered, 1 timed out

## 8. Echoes seen

None.

## 9. Minute by minute

| Minute | Raised | Answered | Timed out | Markers | Speed | Chaos |
|---|---|---|---|---|---|---|
| 1 | 3 | 1 | 1 | 4 | Normal | 1 |

## 10. End-of-run answers

- Three cards at once felt (1 just stressful … 5 stressful in a good way): 4
- Checking facts in the inspector felt (1 busywork … 5 investigating): 3
- When a card timed out I knew why (1 never … 5 always): 2
- Note: qa note

