# Playtest 1a – how to play it and what to send back

Phase 1a (D87) is built. Before choosing between Phase 1b (the roguelike loop) and retuning the pressure, play
**three runs** with the local playtest log on: start the game with **`--playtest-log`** (from the editor: Project
Settings → Editor → Run → Main Run Args). Since v0.2.1 the log is off unless you pass it (D102). The log turns each run into numbers – seconds per card, whether you
checked the facts, why cards timed out, how you used the pause – plus your own markers and three short answers.

Nothing leaves your machine: the log is two files per run in a local folder, written only when the Verdict appears (or
when you quit). During a run it shows nothing but a small **● REC** at the top of the side panel. See D88 for why this is not telemetry.

## The three runs

| Run | Speed | How to play |
| --- | --- | --- |
| 1 | **Normal** (key 2) | Play naturally. Answer, check, pause, ignore – whatever you would do anyway. |
| 2 | **Fast** (key 3) | The same, at Fast. Countdowns last half as many real seconds. |
| 3 | **Normal** (key 2) | **Check every card before answering**: Find the subject (or hover their house), read the inspector, then decide. For strangers, read the top bar (plots left, food a head). |

End each run with THE RESET when you have had enough (or let a lost town die out). Changing speed or pausing during a
run is fine – the log records it.

## Markers – press them in the moment

| Key | Means | Press it when… |
| --- | --- | --- |
| **G** | good tension | juggling the cards feels like the game you want – busy, but in your hands |
| **T** | too much / unfair | it is more than you can handle, or a card ran out and that felt unfair |
| **N** | bored / nothing to do | you are waiting for something to happen |

The feed says "Marked: …" so you know it worked. Markers work while paused. They are not F6/F7/F8, because the Godot
editor uses those to run, pause and stop the game.

## After each run

Beside the Verdict a small panel asks three things (1–5, each can be skipped – press a selected number again to
clear it) and a one-line note:

- Three cards at once felt: 1 = just stressful … 5 = stressful in a good way
- Checking facts in the inspector felt: 1 = busywork … 5 = investigating
- When a card timed out I knew why: 1 = never … 5 = always

**Save answers** writes them into the run's log and rewrites its summary. The panel shows the folder; **Open folder**
opens it.

## Where the files are

On Windows:

```
%APPDATA%\Godot\app_userdata\STOP PLAYING GOD!\playtests\
```

that is `C:\Users\<you>\AppData\Roaming\Godot\app_userdata\STOP PLAYING GOD!\playtests\`. Each run gives
`run-YYYYMMDD-HHMMSS-seed<seed>.json` (the raw log) and the matching `.md` (its summary). The path is also printed to
the console when a log is written.

## What to send back

Either the three `.md` files, or one summary of all runs side by side (this also adds the pressure model's prediction
for your own speed, which the game cannot compute):

```bash
dotnet run --project tools/Spg.SimRunner -- --report playtest --dir "$APPDATA/Godot/app_userdata/STOP PLAYING GOD!/playtests"
```

(PowerShell: `--dir "$env:APPDATA\Godot\app_userdata\STOP PLAYING GOD!\playtests"`.) One run only:
`--report playtest --file <run-….json>`. Move older test runs out of the folder first, so only the three playtest runs
are in it.

## What the summary measures

1. **Seconds per card** – from the card appearing to your click, in wall seconds (pause included) and unpaused
   seconds; median, p25, p75, p90, overall, per kind and per speed. "Your median is X s per card" is the unpaused
   median, and the pressure model (`--report pressure` with that latency, your seed and main speed) is printed next to
   your real miss rate. D87 left open whether a card takes ~5 s (the model) or ~12 s (what the design's targets assume).
2. **Check loop** – a *check* of a card is pressing its **Find**, inspecting its subject (map click, board row or
   Find), or hovering the subject's house, between the card appearing and its answer or timeout. A subject already in
   the inspector when the card appears counts as checked. Then: the share of answers that had a check, seconds from
   the first check to the answer, and right / neutral / wrong with and without a check. Strangers have no subject and
   their facts are always on the top bar, so their checks are **not measurable** – the summary says so instead of
   guessing.
3. **Timeouts** – per kind, each classified as never hovered / hovered but not checked / checked but not answered,
   with the cards open and the speed at that moment. Your real miss rate lies between "no hover and no check" and "all
   timeouts": a card can run out while you check it, or be left to run out on purpose.
4. **Load** – share of real time with 0 / 1 / 2 / 3 cards open from minute 3, and the busiest real minute.
5. **Pause** – how often, how long, whether a card was open, and which commands bounced off "look, not answer".
6. **Speed** – real seconds at each speed. 7. **Markers** – each with what was open, chaos, population and what
   happened in the next 20 s. 8. **Echoes** seen. 9. **Minute by minute** table. 10. **Your answers**.

Not measurable from the log: reading a card without moving the mouse over it, glancing at the top bar, and *why* you
paused – the markers and your answers carry that.

## Manual checks D87 left open (please confirm while playing)

- [ ] A real mouse click on a card's option buttons answers it, and **Find** selects the subject (headless tests press
      them through code only).
- [ ] The map at 980×536 above the rail is comfortable to play on at 1280×720 and full screen.
- [ ] While paused, the option and power buttons are greyed and their tooltip says why; THE RESET still works.
- [ ] Echoes show in the feed ("…, whom you pardoned, stole again." / raiders).

## Switching the log off

The log is **off by default** (D102): it records only in a launch started with `--playtest-log`. `--no-playtest-log`
still turns it off, even next to `--playtest-log`. The `[playtest] log` key that v0.2-preview wrote into `ui.cfg` is
no longer read, so it can't turn the log on.
