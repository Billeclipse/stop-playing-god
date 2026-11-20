using System.Globalization;
using System.Text;
using Spg.Playtest.Analysis;
using Spg.Playtest.Records;

namespace Spg.Playtest;

/// <summary>
/// Renders a <see cref="PlaytestSummary"/> as Markdown – the file the player reads after a run and pastes back into
/// the planning chat. Culture-invariant (a Greek or German Windows writes the same file), plain tables only.
/// </summary>
public static class PlaytestMarkdown
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    /// <summary>Every run in turn, then (with more than one run, or when asked) the runs side by side.</summary>
    public static string Render(PlaytestSummary summary, bool acrossRuns = false)
    {
        ArgumentNullException.ThrowIfNull(summary);
        return Invariant(sb =>
        {
            if (acrossRuns || summary.Runs.Count > 1)
            {
                Across(sb, summary.Runs);
            }

            foreach (var run in summary.Runs)
            {
                Run(sb, run);
            }
        });
    }

    /// <summary>One run's summary.</summary>
    public static string Render(PlaytestRunSummary run) => Invariant(sb => Run(sb, run));

    /// <summary>
    /// Builds the text with the invariant culture current, so every interpolated number is written the same way on any
    /// machine (a Greek Windows would otherwise write "5,0"); the caller's culture is restored afterwards.
    /// </summary>
    private static string Invariant(Action<StringBuilder> build)
    {
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = Inv;
        try
        {
            var sb = new StringBuilder();
            build(sb);
            return sb.ToString();
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    private static void Run(StringBuilder sb, PlaytestRunSummary run)
    {
        var h = run.Header;
        var end = run.End;
        Line(sb, $"# Playtest – {h.StartedLocal.Replace('T', ' ')} · seed {h.Seed}");
        Line(sb);
        Line(sb, "| Date | Seed | Build | Real minutes | Years | End | Verdict |");
        Line(sb, "|---|---|---|---|---|---|---|");
        var verdict = end?.Outcome is { } o ? $"{o} – “{end.Title}”" : "–";
        var reason = end is null ? "log stops (no end)" : end.Reason + (end.TownLost ? " (town lost)" : string.Empty);
        Line(sb, $"| {h.StartedLocal} | {h.Seed} | {h.Build} | {run.RealMinutes:0.0} | {end?.Years ?? 0:0.0} | {reason} | {verdict} |");
        Line(sb);
        Line(sb, $"Window {h.WindowWidth}×{h.WindowHeight}, started at {h.SpeedName(h.StartSpeed)}. Config: " +
                 string.Join(", ", h.ConfigHashes.OrderBy(kv => kv.Key, StringComparer.Ordinal).Select(kv => $"{kv.Key} `{kv.Value}`")) + ".");
        Line(sb, $"Cards shown: {CardsShown(run)}.");
        Line(sb);

        Timing(sb, run);
        Checks(sb, run);
        Timeouts(sb, run);
        Load(sb, run.Load);
        Pause(sb, run.Pause);
        Speeds(sb, run.SpeedTimes);
        Markers(sb, run.Markers);
        Echoes(sb, run.Echoes);
        Minutes(sb, run.Minutes);
        Answers(sb, run.Answers);
    }

    private static void Timing(StringBuilder sb, PlaytestRunSummary run)
    {
        Line(sb, "## 1. Seconds per card (shown → answered)");
        Line(sb);
        Line(sb, "| Cards | Answered | Wall median | p25 | p75 | p90 | Unpaused median | p25 | p75 | p90 |");
        Line(sb, "|---|---|---|---|---|---|---|---|---|---|");
        foreach (var t in new[] { run.Timing }.Concat(run.TimingByKind).Concat(run.TimingBySpeed.Select(s => s with { Label = "at " + s.Label })))
        {
            Line(sb, $"| {t.Label} | {t.Count} | {P(t.Wall, p => p.Median)} | {P(t.Wall, p => p.P25)} | {P(t.Wall, p => p.P75)} | {P(t.Wall, p => p.P90)} | " +
                     $"{P(t.Unpaused, p => p.Median)} | {P(t.Unpaused, p => p.P25)} | {P(t.Unpaused, p => p.P75)} | {P(t.Unpaused, p => p.P90)} |");
        }

        Line(sb);
        if (run.Prediction is not { } pr)
        {
            Line(sb, "No card was answered, so there is no seconds-per-card figure.");
            Line(sb);
            return;
        }

        Line(sb, $"**Your median is {pr.LatencySeconds:0.0} s per card** (unpaused – the clock the pressure model uses).");
        Line(sb);
        var model = pr.PredictedMissShare is { } predicted
            ? $"The pressure model with {pr.LatencySeconds:0.0} s per card at {pr.SpeedName} on this seed predicts **{Pct(predicted)} missed**."
            : $"The pressure model's prediction for {pr.LatencySeconds:0.0} s per card on this seed (read the {pr.SpeedName} row):";
        Line(sb, model);
        Line(sb);
        Line(sb, $"    {pr.Command}");
        Line(sb);
        Line(sb, $"You: **{Pct(pr.RealMissShare)}–{Pct(pr.RealTimeoutShare)} missed**. {Pct(pr.RealMissShare)} timed out with no hover and no " +
                 $"check (surely missed); {Pct(pr.RealTimeoutShare)} timed out in all. The truth is in between: a card can run out while you " +
                 "check it (the model counts that as missed) or be left to run out on purpose (it does not).");
        Line(sb);
    }

    private static void Checks(StringBuilder sb, PlaytestRunSummary run)
    {
        Line(sb, "## 2. Check loop (Find, inspect the subject, hover their house – before answering)");
        Line(sb);
        Line(sb, "| Kind | Answered | With a check | Check → answer (median s) | Right with a check | Right without | Right · neutral · wrong (with / without) |");
        Line(sb, "|---|---|---|---|---|---|---|");
        foreach (var c in run.Checks)
        {
            var without = c.Answered - c.WithCheck;
            var split = $"{c.RightWithCheck} · {c.WithCheck - c.RightWithCheck - c.WrongWithCheck} · {c.WrongWithCheck} / " +
                        $"{c.RightWithoutCheck} · {without - c.RightWithoutCheck - c.WrongWithoutCheck} · {c.WrongWithoutCheck}";
            if (!c.Measurable)
            {
                var right = c.RightWithCheck + c.RightWithoutCheck;
                var wrong = c.WrongWithCheck + c.WrongWithoutCheck;
                Line(sb, $"| {c.Kind} | {c.Answered} | not measurable (facts on the top bar) | – | – | {Frac(right, c.Answered)} (all) | " +
                         $"{right} · {c.Answered - right - wrong} · {wrong} (all) |");
                continue;
            }

            Line(sb, $"| {c.Kind} | {c.Answered} | {Frac(c.WithCheck, c.Answered)} | {P(c.CheckToAnswer, p => p.Median)} | " +
                     $"{Frac(c.RightWithCheck, c.WithCheck)} | {Frac(c.RightWithoutCheck, without)} | {split} |");
        }

        Line(sb);
        Line(sb, "\"Right\" / \"wrong\" are the hidden tags: the Conscience ruling, or for prayers a granted need / a granted whim. " +
                 "A trial left to a calm town, or strangers left to the town, are neutral.");
        Line(sb, $"{Frac(run.QuickAnswers, run.Answered)} of the answers came within {PlaytestAnalyzer.QuickSeconds:0} s of the card appearing (no check possible).");
        Line(sb);
    }

    private static void Timeouts(StringBuilder sb, PlaytestRunSummary run)
    {
        Line(sb, "## 3. Timeouts");
        Line(sb);
        Line(sb, "| Kind | Shown | Timed out | Never hovered | Hovered, not checked | Checked, not answered |");
        Line(sb, "|---|---|---|---|---|---|");
        foreach (var t in run.Timeouts)
        {
            Line(sb, $"| {t.Kind} | {t.Shown} | {Frac(t.TimedOut, t.Shown)} | {t.NeverHovered} | {t.HoveredNotChecked}{(t.Measurable ? string.Empty : " (hovered; check not measurable)")} | " +
                     $"{(t.Measurable ? t.CheckedNotAnswered.ToString(Inv) : "–")} |");
        }

        Line(sb);
        foreach (var d in run.TimeoutDetails)
        {
            Line(sb, $"- {Clock(d.Wall)} {d.Kind} #{d.DemandId}: {d.Class}; {d.CardsOpen} card(s) open; {d.Speed}");
        }

        if (run.TimeoutDetails.Count > 0)
        {
            Line(sb);
        }
    }

    private static void Load(StringBuilder sb, LoadSummary load)
    {
        Line(sb, $"## 4. Load (real time from minute {load.FromMinute:0})");
        Line(sb);
        if (load.CountedSeconds <= 0)
        {
            Line(sb, $"The run was shorter than {load.FromMinute:0} minutes.");
        }
        else
        {
            Line(sb, $"Cards open 0 / 1 / 2 / 3: {string.Join(" / ", load.Shares.Select(Pct))} of {load.CountedSeconds / 60:0.0} minutes.");
        }

        Line(sb, load.BusiestMinute is { } m
            ? $"Busiest minute: {m + 1} – {load.BusiestRaised} raised, {load.BusiestAnswered} answered, {load.BusiestTimedOut} timed out."
            : "No cards were shown.");
        Line(sb);
    }

    private static void Pause(StringBuilder sb, PauseSummary pause)
    {
        Line(sb, "## 5. Pause");
        Line(sb);
        Line(sb, $"{pause.Count} pause(s), {pause.TotalSeconds:0} s in all, median {(pause.MedianSeconds is { } m ? $"{m:0.0} s" : "–")}; " +
                 $"{(pause.ShareWithCard is { } s ? Pct(s) : "–")} began with a card open.");
        Line(sb, pause.RejectedWhilePaused.Count == 0
            ? "Nothing was refused while paused."
            : "Refused while paused: " + string.Join(", ", pause.RejectedWhilePaused.Select(kv => $"{kv.Key} {kv.Value}")) + ".");
        Line(sb);
    }

    private static void Speeds(StringBuilder sb, IReadOnlyList<SpeedTime> speeds)
    {
        Line(sb, "## 6. Speed");
        Line(sb);
        Line(sb, string.Join(" · ", speeds.Select(s => $"{s.Speed} {s.Seconds:0} s")));
        Line(sb);
    }

    private static void Markers(StringBuilder sb, IReadOnlyList<MarkerMoment> markers)
    {
        Line(sb, "## 7. Markers");
        Line(sb);
        if (markers.Count == 0)
        {
            Line(sb, "None pressed.");
        }

        foreach (var m in markers)
        {
            var open = m.OpenKinds.Count == 0 ? "no cards open" : $"{m.OpenKinds.Count} open ({string.Join(", ", m.OpenKinds)})";
            Line(sb, $"- {Clock(m.Wall)} **{PlaytestNames.MarkerText(m.Marker)}** – {open}, chaos {m.Chaos:0}, population {m.Population}; " +
                     $"next {PlaytestAnalyzer.MarkerWindowSeconds:0} s: {m.AnsweredNext20} answered, {m.TimedOutNext20} timed out");
        }

        Line(sb);
    }

    private static void Echoes(StringBuilder sb, IReadOnlyList<EchoMoment> echoes)
    {
        Line(sb, "## 8. Echoes seen");
        Line(sb);
        if (echoes.Count == 0)
        {
            Line(sb, "None.");
        }

        foreach (var e in echoes)
        {
            Line(sb, $"- {Clock(e.Wall)} {e.Kind}: {e.Text}");
        }

        Line(sb);
    }

    private static void Minutes(StringBuilder sb, IReadOnlyList<MinuteRow> minutes)
    {
        Line(sb, "## 9. Minute by minute");
        Line(sb);
        Line(sb, "| Minute | Raised | Answered | Timed out | Markers | Speed | Chaos |");
        Line(sb, "|---|---|---|---|---|---|---|");
        foreach (var m in minutes)
        {
            Line(sb, $"| {m.Minute + 1} | {m.Raised} | {m.Answered} | {m.TimedOut} | {m.Markers} | {m.Speed} | {(m.Chaos is { } c ? c.ToString("0", Inv) : "–")} |");
        }

        Line(sb);
    }

    private static void Answers(StringBuilder sb, EndAnswersRecord? a)
    {
        Line(sb, "## 10. End-of-run answers");
        Line(sb);
        if (a is null)
        {
            Line(sb, "Not given.");
            Line(sb);
            return;
        }

        Line(sb, $"- Three cards at once felt (1 just stressful … 5 stressful in a good way): {Answer(a.ThreeCards)}");
        Line(sb, $"- Checking facts in the inspector felt (1 busywork … 5 investigating): {Answer(a.Checking)}");
        Line(sb, $"- When a card timed out I knew why (1 never … 5 always): {Answer(a.Timeouts)}");
        Line(sb, $"- Note: {(a.Note.Length == 0 ? "–" : a.Note)}");
        Line(sb);
    }

    private static void Across(StringBuilder sb, IReadOnlyList<PlaytestRunSummary> runs)
    {
        Line(sb, $"# Across {runs.Count} run(s)");
        Line(sb);
        Line(sb, "| Run | Seed | Speed | Minutes | Cards | Median s/card | Missed (no look) | Timed out | Model missed | Checked | Right with / without check | Pauses | Markers good / too much / bored | Answers |");
        Line(sb, "|---|---|---|---|---|---|---|---|---|---|---|---|---|---|");
        foreach (var r in runs)
        {
            var p = r.Prediction;
            var measurable = r.Checks.Where(c => c.Measurable).ToList();
            var answered = measurable.Sum(c => c.Answered);
            var withCheck = measurable.Sum(c => c.WithCheck);
            var marks = $"{Count(r, PlaytestNames.MarkGood)} / {Count(r, PlaytestNames.MarkTooMuch)} / {Count(r, PlaytestNames.MarkBored)}";
            var answers = r.Answers is { } a ? $"{Answer(a.ThreeCards)} / {Answer(a.Checking)} / {Answer(a.Timeouts)}" : "–";
            Line(sb, $"| {r.Source} | {r.Header.Seed} | {p?.SpeedName ?? "–"} | {r.RealMinutes:0.0} | {r.Shown.Sum(kv => kv.Value)} | " +
                     $"{(p is null ? "–" : p.LatencySeconds.ToString("0.0", Inv))} | {(p is null ? "–" : Pct(p.RealMissShare))} | {(p is null ? "–" : Pct(p.RealTimeoutShare))} | " +
                     $"{(p?.PredictedMissShare is { } m ? Pct(m) : "–")} | {Frac(withCheck, answered)} | " +
                     $"{Frac(measurable.Sum(c => c.RightWithCheck), withCheck)} / {Frac(measurable.Sum(c => c.RightWithoutCheck), answered - withCheck)} | " +
                     $"{r.Pause.Count} ({r.Pause.TotalSeconds:0} s) | {marks} | {answers} |");
        }

        Line(sb);
        foreach (var r in runs.Where(r => r.Answers is { Note.Length: > 0 }))
        {
            Line(sb, $"- {r.Source}: “{r.Answers!.Note}”");
        }

        Line(sb);
    }

    private static int Count(PlaytestRunSummary run, string marker) => run.Markers.Count(m => m.Marker == marker);

    private static string CardsShown(PlaytestRunSummary run) =>
        run.Shown.Count == 0 ? "none" : $"{run.Shown.Sum(kv => kv.Value)} ({string.Join(", ", run.Shown.Select(kv => $"{kv.Value} {kv.Key}"))})";

    private static string Answer(int? value) => value?.ToString(Inv) ?? "skipped";

    private static string P(Percentiles? p, Func<Percentiles, double> pick) => p is null ? "–" : pick(p).ToString("0.0", Inv);

    private static string Pct(double share) => (share * 100).ToString("0", Inv) + " %";

    private static string Frac(int n, int of) => of == 0 ? "–" : $"{n}/{of} ({Pct(n / (double)of)})";

    private static string Clock(double wall) => $"{(int)(wall / 60)}:{(int)(wall % 60):00}";

    private static void Line(StringBuilder sb, FormattableString text) => sb.Append(text.ToString(Inv)).Append('\n');

    private static void Line(StringBuilder sb, string text) => sb.Append(text).Append('\n');

    private static void Line(StringBuilder sb) => sb.Append('\n');
}
