# STOP PLAYING GOD! — Proof of Concept Plan

> This file is the single source of truth for the AI agent working on this repo.
> Read it fully before writing any code. Follow the milestones in order.

---

## 0. How you (the agent) should work

- You are working **autonomously in a cloud session**. Nobody will answer questions mid-run.
  When something is unclear, make the most reasonable decision, write it down in
  `docs/decisions.md` (date, decision, reason, alternatives), and keep going.
- Work milestone by milestone (section 7). After each milestone:
  1. `dotnet build` and `dotnet test` must pass with **zero warnings treated as acceptable only if documented**.
  2. The headless Godot checks in section 6 must pass.
  3. Update `README.md` and `docs/progress.md` (what was done, what is next, known issues).
  4. Make **one commit per milestone** with a clear message (e.g. `M2: core simulation - villagers, needs, aging`).
- Prefer small, readable classes over clever code. This is a **base to build on for years**, not a game jam.
- Never add paid or non-CC0 assets, or external services. CC0 art only, under `godot/assets`, each pack with its licence file and listed in `docs/credits.md` (< 5 MB total) – changed from "placeholder visuals only" by D89/D90 (v0.3). Until G1 lands, the game itself still draws with Godot shapes and the default font.
- No network calls at runtime. No telemetry.
- If a milestone is too big to finish, finish a smaller vertical slice of it cleanly rather than leaving half-broken code.
- Create `AGENTS.md` and `CLAUDE.md` at the repo root (identical content): a short summary of the rules in sections 0, 3 and 6 so future agents pick them up automatically.

---

## 1. The game in one paragraph

You play a god-like entity overseeing a town that starts with **just two people**.
Like a classic Sim management game, you shape the town with divine powers and **laws**.
But people break the rules, they multiply fast, and the town **always** spirals out of control.
Eventually you must **start over by wiping out everyone at once** (the *Reset*).
Here is the twist: **you never know during play whether you are winning or losing.**
Only after a run ends does the game deliver its **Verdict**, judging the run by everything you did.
The title is the hint: the more you "play god", the harsher the judgment may be.

### Design pillars
1. **Inevitable chaos** – growth is exponential, order is linear. The player is always slightly losing control.
2. **Hidden judgment** – the outcome is decided *after* the run from the player's actions (the core mechanic of this prototype).
3. **Runs, not saves** – each town is a run; future versions add meta-progression between runs (skill trees, unlocks).

---

## 2. Tech stack (fixed — do not change)

| Item | Choice |
| --- | --- |
| Engine | Godot **4.7.2 stable, .NET build** (`godot` on PATH, run with `--headless` in the cloud) |
| Language | C# (.NET 8, `LangVersion` latest, `Nullable` enabled) |
| Tests | xUnit + FluentAssertions (or plain xUnit asserts if NuGet is unavailable) |
| Rendering | 2D, top-down, placeholder shapes |
| Data | JSON config files for all balance numbers |

---

## 3. Architecture rules (most important section)

### 3.1 Repository layout
```
/StopPlayingGod.sln
/src/Spg.Core/                 # pure C# simulation – NO Godot references, ever
/src/Spg.Core/Data/            # default JSON balance config (copied to output)
/tests/Spg.Core.Tests/         # xUnit tests for Core
/tools/Spg.SimRunner/          # console app: runs the sim headless, prints stats (balancing tool)
/godot/                        # Godot project (project.godot, scenes, C# presentation scripts)
/godot/Scripts/                # thin adapters: read Core state, draw it, send player commands
/docs/plan.md                  # this file
/docs/decisions.md             # architecture/design decisions log
/docs/progress.md              # milestone status
/.gitignore                    # .godot/, bin/, obj/, *.user, export builds
```
- `godot/*.csproj` references `src/Spg.Core/Spg.Core.csproj` via `ProjectReference`.
- `Spg.Core` targets `net8.0`. The Godot project uses `Godot.NET.Sdk/4.7.2`.

### 3.2 Simulation rules
- **Core owns all game state and rules.** Godot only renders and forwards input.
- **Deterministic:** all randomness goes through one injectable `IRandom` seeded per run.
  Same seed + same commands = identical result. Write a test that proves this.
- **Fixed tick:** `Simulation.Tick()` advances one in-game hour (configurable). Godot calls it on a timer; speed controls (pause, 1x, 2x, 4x) change how often.
- **Commands in, events out:**
  - Player actions are `ICommand` objects (`SetLawCommand`, `SmiteCommand`, `BlessCommand`, `ResetCommand`, …) queued into the simulation and applied at the start of the next tick.
  - The simulation publishes domain events (`VillagerBorn`, `VillagerDied`, `LawBroken`, `HouseBuilt`, `ChaosThresholdCrossed`, `RunEnded`, …) through a simple `IEventBus`. Godot subscribes to them for visuals/sounds; Core systems can subscribe too.
- **Systems pattern (ECS-lite):** state is plain data (`Villager`, `House`, `TownState`); logic lives in small systems implementing `ISimulationSystem { void Update(SimContext ctx); }` run in a defined order (Needs → Aging → Work → Reproduction → LawCompliance → Chaos → Death). Adding a feature = adding a system, not editing a god class.
- **Data-driven balance:** every tunable number (growth rates, need decay, law break chances, chaos weights, verdict weights) lives in JSON loaded into strongly typed `*Config` records. No magic numbers in systems.
- **Serializable state:** `TownState` must round-trip through `System.Text.Json` (save/load comes later; prove it works with a test now).
- **Reusable judgment module:** the action log + verdict code lives in its own namespace (`Spg.Core.Judgment`) with no dependency on town-specific types except through interfaces. It will be reused in a second game where NPCs judge the player's actions.

### 3.3 Code style
- One public type per file, file-scoped namespaces, `sealed` by default, records for immutable data.
- XML doc comment on every public type explaining *why* it exists.
- No static mutable state. No singletons in Core.

---

## 4. Prototype scope (what to build)

### 4.1 Villagers
- Start of every run: **2 adults** ("the First Two"), 1 house, a small food stockpile.
- Each villager has: id, name (generated from a list), age, sex, `Needs` (hunger, energy, happiness: 0–100), `Traits` (obedience, faith, fertility, greed: 0–1, randomly rolled, partly inherited from parents), current activity, home id.
- Life cycle: child → adult → elder → death (old age, starvation, smiting). Ages advance with ticks; children grow up faster than the calendar and come of age at 18, never younger (D133).
- Simple utility AI picks an activity each tick: eat, sleep, work (gather food / build house), socialise, reproduce. No pathfinding needed in Core – positions are abstract tiles; Godot animates movement between them.
- **Reproduction** makes the population curve explode: adult couples with a home and food have a chance each day to have a child. Tune it so an untouched town goes from 2 to ~200+ people in roughly 30–40 in-game years (verify with SimRunner).

### 4.2 Laws (the "rules" people break)
The player can enable/disable laws at any time. Start with these four:
| Law | Effect when obeyed | Breaking it |
| --- | --- | --- |
| *Limit of Children* (max N per couple) | Slows growth | Couples with low obedience have more anyway |
| *No Stealing* | Food shared fairly | Greedy villagers take from the stockpile → hunger elsewhere |
| *Rest Day* | Happiness up, work down | Greedy/low-faith villagers work anyway |
| *Worship* | Faith up over time | Low-faith villagers skip it |
- Each tick, `LawComplianceSystem` rolls per villager per active law: break chance = f(traits, happiness, crowding, number of active laws). **More laws = more chances to break them.**
- Every broken law emits `LawBroken` and raises **Chaos**.

### 4.3 Chaos
- A town-level value 0–100 computed from: crowding (people per house), hunger, laws broken recently, unhappiness.
- Thresholds trigger escalating events: riots (happiness crash), house fires, people leaving rules en masse. At 100 the town is "lost" but the run does **not** end automatically – the player must choose to Reset (or keep suffering; the Verdict will notice).

### 4.4 Divine powers (player commands)
Each costs **Divine Power**, which regenerates from villagers' faith.
- **Bless** – adds food / raises happiness in an area.
- **Smite** – kills one villager (or a small area later).
- **Inspire** – temporarily raises obedience.
- **Decree** – toggle laws (free, but changing laws often lowers faith).
- **THE RESET** – wipes out everyone at once. Always available. Ends the run → Verdict.

### 4.5 The Verdict (core mechanic of this prototype)
- `ActionLog` records every player command and key world events with a tick timestamp.
- When the run ends (Reset, or population reaches 0), `VerdictEvaluator` scores the run with **hidden** criteria and returns a `Verdict`: `Outcome` (Win / Lose / Ambiguous), a title (e.g. *"The Benevolent Absent God"*, *"The Tyrant of the Valley"*, *"You Played God"*), and 3–5 human-readable reasons derived from the log (e.g. "You smote 14 people who only broke the Rest Day law").
- Criteria are a list of `IVerdictCriterion` implementations, each producing a weighted score + reason. Weights in JSON. Starter criteria:
  1. **Restraint** – fewer interventions per in-game year scores higher.
  2. **Mercy** – smiting rule-breakers vs. letting them be.
  3. **Fairness** – laws that were enforced consistently vs. changed constantly.
  4. **Wellbeing** – average happiness over the run.
  5. **Timing of the Reset** – resetting at peak chaos vs. while the town was still happy.
- Design intent: the player should be surprised. A "messy" town can be a Win if the god was restrained; a tidy town can be a Lose if it was ruled by smiting. Write tests that prove both surprises are possible.
- The Verdict is shown **only** after the run. During play, never show the score.

### 4.6 Godot presentation (minimal but pleasant)
- Main scene: top-down grid town. Villagers = small coloured circles (colour by age group), houses = squares, stockpile = bar.
- HUD: population, food, Divine Power, Chaos meter, time + speed buttons, laws panel (toggles), power buttons. Click a villager to see name, age, traits, needs.
- Simple juice: villagers tween between tiles, a red flash on `LawBroken`, screen shake on Smite, white fade on Reset.
- Verdict screen: title, outcome, reasons, run stats, "Begin a new world" button (new seed).
- Keep presentation scripts thin: they read `Simulation.State` and subscribe to events. No game rules in Godot scripts.

### 4.7 Explicitly out of scope for now (but leave room for it)
- Skill trees / meta-progression between runs (design hook: `RunSummary` saved at the end of each run, ready to feed a future progression system).
- Castlevania-style exploration or an avatar for the god.
- Save/load UI, audio, real art, localisation, multiplayer.
Mention in `docs/decisions.md` where each would plug in.

---

## 5. Testing requirements
- Every system has unit tests for its rules (happy path + at least one edge case).
- Required tests:
  - Determinism: same seed + same commands → identical `TownState` after 5,000 ticks.
  - Growth: untouched town grows past 100 people within the configured time window.
  - Laws: more active laws → more `LawBroken` events on average (seeded, statistical).
  - Reset: after `ResetCommand`, population is 0, `RunEnded` fired once, verdict produced.
  - Verdict surprises: a high-chaos/low-intervention run can Win; a low-chaos/high-smiting run can Lose.
  - Serialization round-trip of `TownState`.
- `tools/Spg.SimRunner`: `dotnet run --project tools/Spg.SimRunner -- --seed 42 --years 40 --laws all` prints a yearly table (population, food, chaos, laws broken). Use it to tune JSON values and paste a sample output into `docs/progress.md`.

---

## 6. Build & verify commands (must work headless in the cloud)
```bash
dotnet build StopPlayingGod.sln
dotnet test StopPlayingGod.sln
dotnet run --project tools/Spg.SimRunner -- --seed 42 --years 40

# Godot (headless): import assets, build C#, run the smoke test
godot --headless --path godot --import
dotnet build godot/StopPlayingGod.Godot.csproj
godot --headless --path godot --resolution 1280x720 res://Tests/SmokeTest.tscn --quit-after 1200
```
- `--resolution 1280x720` has no effect in `--headless` runs; the SmokeTest sets its window to 1280×720 itself.
- Create `godot/Tests/SmokeTest.tscn` + script: loads the main scene, runs the simulation at max speed for a few in-game years, issues a Bless, a Smite and a Reset, waits for the Verdict screen, prints `SMOKE TEST PASSED` and exits with code 0 (or prints the failure and exits with code 1).
- Treat any `ERROR:` / `SCRIPT ERROR:` line in Godot's headless output as a failure and fix it.
- If `godot` is not available in the environment, still complete everything else, and note it in `docs/progress.md`.

---

## 7. Milestones

**M1 – Scaffold**: solution, projects, references, `.gitignore`, `AGENTS.md`/`CLAUDE.md`, empty Godot project that opens headless, one passing test, README with build steps.

**M2 – Core simulation**: villagers, needs, aging, utility AI, food, houses, reproduction, death, events, deterministic RNG, JSON config, SimRunner. Tests from section 5 that apply.

**M3 – Laws, chaos & divine powers**: the four laws, compliance system, chaos + threshold events, Divine Power economy, all commands incl. Reset.

**M4 – Judgment**: `ActionLog`, `IVerdictCriterion`, the five criteria, `VerdictEvaluator`, `RunSummary`, verdict-surprise tests.

**M5 – Godot presentation**: town view, HUD, laws panel, powers, villager inspector, speed controls, juice, Verdict screen, new-run loop, SmokeTest scene.

**M6 – Balance & polish**: use SimRunner to tune numbers so a typical run spirals out of control in 15–25 real-time minutes at 1x speed; update docs; list the top 5 ideas for the next iteration in `docs/progress.md`.

---

## 8. Definition of done (whole prototype)
- A player can open `godot/` in the Godot 4.7.2 .NET editor on Windows, press Play, watch two people become a crowded, chaotic town, use powers and laws, press Reset, and receive a Verdict that explains itself.
- All tests pass, SmokeTest passes headless, docs are current.
