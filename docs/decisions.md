# Decisions log

Format: date – decision – reason – alternatives considered.

## 2026-11-04 – M1 scaffold

### D1. Godot project is not part of the root solution
- **Decision:** `StopPlayingGod.sln` contains Core, tests and SimRunner only. `godot/StopPlayingGod.Godot.sln`
  contains the Godot project + Core (this is the solution the Godot editor opens/builds).
- **Reason:** plan section 6 builds the Godot csproj separately; keeping it out of the root solution means
  `dotnet build/test StopPlayingGod.sln` works on machines without the Godot SDK restore and stays fast.
- **Alternatives:** one solution with everything (slower, couples Core CI to Godot.NET.Sdk).

### D2. Plain xUnit asserts instead of FluentAssertions
- **Decision:** tests use `Xunit.Assert`.
- **Reason:** FluentAssertions 8+ is under a commercial licence; the plan forbids paid dependencies and allows
  plain asserts. Avoids a licensing trap for a long-lived codebase.
- **Alternatives:** pin FluentAssertions 7.x (Apache-2.0) – possible later, but a pinned old major is tech debt.

### D3. Warnings are errors everywhere
- **Decision:** `Directory.Build.props` sets `TreatWarningsAsErrors`, `Nullable`, `LangVersion latest` for all projects
  (including the Godot one).
- **Reason:** plan asks for zero (undocumented) warnings; enforcing it in the build is the only reliable way.

### D4. Balance JSON is embedded in Spg.Core.dll and also copied to output
- **Decision:** `src/Spg.Core/Data/*.json` are `EmbeddedResource` (default config) and copied next to the dll
  (so they can be edited/overridden by tools).
- **Reason:** Godot loads Core from its own build folder; embedding removes any dependency on file layout at runtime
  and on Windows/Linux path differences.

### D5. Renderer = GL Compatibility
- **Reason:** works headless in the cloud and on any Windows GPU; the game is 2D placeholder shapes.

### D6. `tools/verify.sh`
- One script runs every check in plan section 6 and fails on Godot `ERROR:` lines. Used after each milestone.
