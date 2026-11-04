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

## 2026-11-04 – M2 core simulation

### D7. Short years: 12 days per year, 1 tick = 1 hour
- **Reason:** plan wants 2 → 200 people in 30–40 in-game years *and* a 15–25 minute session. 40 years × 12 days ×
  24 h = 11,520 ticks ≈ 24 min at 8 ticks/s. Real-length years would need 350k ticks.
- **Alternatives:** 365-day years with very fast ticks (huge tick counts, nothing visible happens per tick).

### D8. System order: Needs → Aging → Decision → Activity → FoodSpoilage → Housing → Reproduction → Death → Stats
- The plan's order (Needs → Aging → Work → Reproduction → LawCompliance → Chaos → Death) is kept in spirit, but
  "Work" is split into **Decision** (utility AI picks an intention) and **Activity** (carries it out). In M3
  **LawCompliance runs between Decision and Activity**, because a law can only be obeyed or broken *before* the act
  happens (e.g. Rest Day turns intended work into rest). Chaos and Divine Power run after Reproduction, Death last.
- Defined once in `SystemPipeline`.

### D9. Hunger direction
- `Hunger` 0 = full, 100 = starving (matches the word); `Energy`/`Happiness` 100 = best. Documented on `Needs`.

### D10. Reproduction model
- Eligible couples choose the `Reproduce` activity once a day (at `decision.reproduceHour`); `ReproductionSystem`
  rolls `chancePerAttempt × fertility factor`. No pregnancy phase; a per-mother cooldown instead.
- Couples hold off while the stockpile is below `minFoodPerCapita × population` – this stops early famines that
  killed the First Two in some seeds.
- A hard `populationCap` (600) protects frame rate; normal play should never reach it.
- **Why an activity and not a hidden daily roll:** the *Limit of Children* law (M3) needs an intention to forbid.

### D11. Wanderers (immigration)
- The First Two's children are all siblings and siblings may not pair (cousins may). Without outsiders the town
  dies with the second generation. Wanderers arrive (daily chance) **only** while a single adult has no possible
  partner and population < `immigration.maxPopulation`.
- **Alternatives:** allow sibling pairs (no), spawn more founders (breaks "starts with just two people").

### D12. Child labour and food spoilage
- Children from `work.childWorkAgeYears` (8) gather at half efficiency – otherwise every large family starved.
- 2 % of the stockpile rots daily, so a good economy doesn't make food (and Bless) meaningless forever.

### D13. Stable builder roles
- Whether a worker builds or gathers is a hash of their id (`work.builderShare`), not a per-tick roll, so villagers
  don't teleport between field and building site every hour. Building happens only when people/house exceeds
  `work.buildWhenPeoplePerHouseAbove` and food per capita is fine. One construction site at a time.

### D14. Houses never move people out when a single couple lives there
- Empty houses take the youngest couple (+ their children) from the most crowded house, or a single adult.

### D15. RNG state is not part of `TownState` yet
- `SeededRandom.State` is public so save/load (out of scope) can persist it next to `TownState`.

## 2026-11-04 – M3 laws, chaos & divine powers

### D16. Laws judge *intentions*
- Each law is an `ILawRule` (`Laws/`): `IsRelevant` (does the villager's intended activity matter to this law?),
  `Obey` (rewrite to the lawful activity), optional `OnBroken` / `ApplyStandingDecision`.
  - *Limit of Children*: a couple at `childLimit` intending `Reproduce` → obey = socialise.
  - *No Stealing*: greedy villagers sometimes intend `StealFood` (2.5 meals). Without the law that is legal
    hoarding (no event); with it, obey = a normal meal.
  - *Rest Day*: intended work on the rest day → obey = socialise (+happiness). Decided **once per villager per
    rest day** (hourly rolls made one villager break the law ten times a day).
  - *Worship*: at the worship hour every awake, non-eating villager → obey = worship (faith +).
- Break chance (`BreakChanceModel`) = base + weights × (1−obedience, 1−faith, greed, unhappiness, crowding) +
  `extraChancePerActiveLaw` × (active laws − 1), ×2 during mass defiance, inspiration adds obedience, clamped.
  **More laws = more opportunities and a higher chance per opportunity.**

### D17. Chaos is a smoothed target
- target = crowding above comfort × w + hunger above comfort × w + `LawBreakPressure` × w + unhappiness × w.
  `LawBreakPressure` is +1 per break with exponential decay (half-life ≈ 3 days). Chaos drifts toward the target
  at `driftPerHour`, so it reads as a tide.
- Law pressure is an *absolute* count, so the same per-person lawlessness causes more chaos in a bigger town –
  growth itself is the enemy.
- Thresholds 25/50/75/100 publish `ChaosThresholdCrossed` (rising and falling). At 100 → `TownLost` (once,
  sticky `TownLostAtTick`); the run does **not** end.
- Daily chaos events: riot (≥50: happiness crash, few deaths, food loss), fire (≥65: a house burns, residents
  homeless, some die), mass defiance (≥80: break chances ×2 for 4 days).

### D18. Housing throughput is capped (`work.maxBuilders`)
- At most 2 villagers build at once and a house costs 120 work-hours, so houses grow roughly linearly while people
  grow exponentially → crowding is the inevitable long-term chaos driver even with no laws (pillar 1).

### D19. Divine Power & commands
- Power regenerates from total faith plus a trickle, capped at 100. Bless 15, Smite 10, Inspire 20, Decree and
  Reset free. Insufficient power → `CommandRejected` event, command returns false.
- Smite makes witnesses more obedient (fear) and everyone slightly unhappier; `VillagerSmitten` records whether
  the victim broke a law in the last 3 days (for the Mercy criterion).
- Decrees: law changes in the same tick count as one decree; each decree costs everyone
  `faithLossPerRecentChange × recent-change pressure` faith (first change in a while is free).
- Reset publishes `ResetInvoked` (population, chaos, happiness at that moment), kills everyone with cause `Reset`
  and ends the run; `RunEnded` fires exactly once (`SimContext.EndRun` is idempotent).
- Area powers (Bless/Inspire) take a centre tile; Godot uses the selected villager's tile or the plaza.
