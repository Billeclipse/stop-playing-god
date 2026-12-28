# Agent guide – STOP PLAYING GOD!

`docs/plan.md` is the single source of truth. Read it before changing anything.
This file summarises its rules (sections 0, 3 and 6). `AGENTS.md` and `CLAUDE.md` must stay identical.

## How to work
- Work milestone by milestone (plan section 7). One commit per milestone.
- Don't stop to ask: decide, log it in `docs/decisions.md` (date, decision, reason, alternatives), continue.
- After each milestone: `dotnet build` + `dotnet test` pass (warnings are errors), headless Godot checks pass,
  `README.md` and `docs/progress.md` updated.
- Small readable classes. If something is too big, ship a smaller clean slice instead of half-broken code.
- No paid or non-CC0 assets. CC0 art only, under `godot/assets`, each pack with its licence file and listed in
  `docs/credits.md` (< 5 MB total). No external services, runtime network calls or telemetry.

## Architecture
- `src/Spg.Core` – pure C# (`net8.0`) simulation. **Never reference Godot.** Owns all state and rules.
- `src/Spg.Playtest` – pure C# local playtest log (recorder, analyzer, Markdown; D88). References neither Godot nor
  Core: hosts pass plain values and the moment in. Only `godot/Scripts/PlaytestTap.cs` feeds it in Godot.
- `godot/` – Godot 4.7.2 .NET project. Scripts are thin adapters: read `Simulation.State`, subscribe to events,
  forward player input as commands. **No game rules in Godot scripts.**
- Deterministic: all randomness through the injected `IRandom` seeded per run.
- `Simulation.Tick()` = one in-game hour. Commands (`ICommand`) are queued and applied at the start of the next tick.
  Systems publish domain events through `IEventBus`.
- ECS-lite: plain data state (`Villager`, `House`, `TownState`), logic in `ISimulationSystem`s run in a fixed order.
  New feature = new system.
- Every tunable number lives in JSON (`src/Spg.Core/Data/*.json`) loaded into typed `*Config` records.
- `TownState` must round-trip through `System.Text.Json`.
- `Spg.Core.Judgment` (action log + verdict) must not depend on town types except through interfaces.
- Style: one public type per file, file-scoped namespaces, `sealed` by default, records for immutable data,
  XML doc comment on every public type explaining *why* it exists. No static mutable state, no singletons in Core.

## Verify (run all of it, or `tools/verify.sh`)
```bash
dotnet build StopPlayingGod.sln
dotnet test StopPlayingGod.sln
dotnet run --project tools/Spg.SimRunner -- --seed 42 --years 40
godot --headless --path godot --import
dotnet build godot/StopPlayingGod.Godot.csproj
godot --headless --path godot --resolution 1280x720 res://Tests/SmokeTest.tscn --quit-after 1200
godot --headless --path godot --resolution 1280x720 --fixed-fps 30 res://Tests/LongRun.tscn
```
`--resolution 1280x720` has no effect in `--headless` runs; the SmokeTest sets its window to 1280×720 itself.
Any `ERROR:` / `SCRIPT ERROR:` / `FATAL` / `leaked` line in Godot output is a failure. The smoke test must print
`SMOKE TEST PASSED`, the long run `LONG RUN PASSED`, both exit 0. Don't allocate Godot objects (StyleBox, Tween,
nodes) per frame in presentation scripts – cache and reuse them.
