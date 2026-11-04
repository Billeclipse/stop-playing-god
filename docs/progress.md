# Progress

| Milestone | Status |
| --- | --- |
| M1 – Scaffold | ✅ done |
| M2 – Core simulation | ⏳ next |
| M3 – Laws, chaos & divine powers | – |
| M4 – Judgment | – |
| M5 – Godot presentation | – |
| M6 – Balance & polish | – |

## M1 – Scaffold
- Solution + projects: `Spg.Core` (net8.0), `Spg.Core.Tests` (xUnit), `Spg.SimRunner` (console), Godot project
  (`Godot.NET.Sdk/4.7.2`) referencing Core via `ProjectReference`.
- `.gitignore`, `Directory.Build.props` (warnings as errors), `AGENTS.md` / `CLAUDE.md`, `tools/verify.sh`.
- Godot: `Scenes/Main.tscn` placeholder and `Tests/SmokeTest.tscn` (loads main scene, prints `SMOKE TEST PASSED`).
- Verified headless: build, test (1 test), Godot import, Godot csproj build, smoke test – all green, 0 warnings.

## Known issues
- none
