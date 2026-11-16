# Mid-game design – decisions, not watching (Phase A)

Design only. Nothing here is built yet; `docs/plan.md` stays the source of truth for architecture.

## 1. Problem

Playtest: between minutes 3 and 9 (years ≈ 17–52; a year is ≈ 10 s at Normal, ≈ 5 s at Fast) the player has
nothing to decide. The winning pattern is passive: the `steward` scripted player (D67) sets Worship + No Stealing
at the start, blesses once every ten years, resets at chaos ≥ 88 and wins 20/20 seeds with a score of 0.57.

Two facts shape every option below:

- **Divine Power is not scarce.** It regenerates 0.8 an hour plus faith – a Bless (15) is back in a few seconds.
  A choice cannot be made meaningful by its power cost; the cost has to be in the world or in the Verdict.
- **Restraint and Fairness are scaled for a busy god** (worst at 6 acts a year and 1.5 law changes a year). One
  extra act every 4 years (0.25 a year) barely moves either. A mechanic at the wanted cadence needs its own
  hidden measure, or those scales must change. This doc chooses the first; rescaling is out of scope.

Goal: one meaningful choice roughly every 30–60 real seconds, where the right answer depends on what is on
screen, and where both "always yes" and "always no" are worse than paying attention.

## 2. Candidates

### A. Prayers (petitions)

A villager prays for something. The prayer stays open for a while; the player grants it or lets it lapse.
Some prayers are **needs** (the household really is starving) and some are **whims** (a greedy, well-fed
villager wants a feast). The game never labels which – the petitioner's own bars on the card do.

| Kind | Asked by | Grant does (Core) | Need / whim tell | In v1 |
| --- | --- | --- | --- | --- |
| Food | a hungry household, or a greedy fed villager | the Bless effect centred on their home, at Bless cost | petitioner's hunger bar, town food per head | yes |
| Repeal a law | someone unhappy under an active law, or someone who broke it lately | the same as a Decree turning it off (free) | law-break mark on the petitioner, happiness bar | yes |
| House | a household above capacity | a house on the nearest free plot (new power effect) | people in the house vs capacity | later |
| Mercy | kin of a recent law-breaker | pardon: clears the break mark (new effect) | how often they broke it | later |
| Enact a law | a faithful villager when a law is off | the same as a Decree turning it on | chaos level, faith | later |

- **Tension.** Listening (new, hidden) vs Wellbeing: an ignored need costs the household happiness and faith; a
  granted whim costs nothing visible but is judged. Wellbeing vs the spiral: granted food feeds growth, so kindness
  brings the end sooner (pillar 1). Fairness vs Wellbeing: a repeal is a law change, and re-enacting it within
  half a year is a flip-flop; refusing keeps your word and leaves that household resentful. It attacks the passive
  pattern directly – the two laws set at minute 0 are exactly what people will ask to be rid of.
- **Hidden Verdict.** New criterion *Listening*: needs answered minus needs ignored, minus a penalty for whims
  granted. Deaf and indulgent gods both score −1; a discerning god +1. Reasons after the run: "You answered 5 of
  6 prayers of real need.", "You granted 4 wishes of the already full.", "9 prayers went unanswered." The
  granted effect is still logged as a Bless / Decree (tagged `asked`), so Restraint and Fairness see it as before.
- **Readable.** At most two prayer cards in a fixed HUD column: name, one line of speech, the one relevant bar of
  the petitioner (hunger, or happiness plus a law-break mark), a countdown bar, a Grant button showing the cost.
  Clicking the card moves the camera to the petitioner, who carries a small marker on the map. Letting the bar
  run out is the refusal – no second button. The event feed answers in the town's voice ("Mara's family went
  hungry. They pray less."), never with a score or the word need/whim.
- **Config.** `balance.json` → `petitions` (section 4); `verdict.json` → `listening` + three titles.
- **Core.** `PetitionSystem`, `GrantPetitionCommand`, events `PetitionRaised` / `PetitionGranted` /
  `PetitionLapsed`, `Petition` in `TownState`, generic `RequestsCriterion` in `Spg.Core.Judgment`.
- **Tests.** Section 4.
- **Size.** Core ≈ 450 lines in ≈ 10 new files, tests ≈ 350 lines, SimRunner ≈ 60, Godot ≈ 250 (one panel, one
  marker). Two commits.

### B. Trials (the town brings a law-breaker before its god)

Every few years one recent law break becomes a *case*: the culprit is marked, a card says "Tom stole from the
stockpile – the second time. The town waits." The player rules **Punish** (the existing Smite), **Pardon** (new)
or stays silent and the town deals with it.

- **Tension.** Mercy vs Fairness vs Chaos: punishing is harm (Mercy), pardoning the same crime you punished last
  time is inconsistent (Fairness as plan 4.5 words it: "enforced consistently"), silence lets break pressure grow.
- **Hidden Verdict.** New *Consistency* criterion: per law, the share of rulings that match your usual ruling for
  it. Harshness stays with Mercy as today.
- **Readable.** Marker on the culprit, one card with three buttons and a countdown.
- **Config.** `trials`: interval, open time, pardon happiness gain, pardon obedience loss nearby, lapse
  law-break pressure; `verdict.json` → `consistency`.
- **Core.** `TrialSystem`, `RuleCaseCommand(caseId, ruling)`, events `CaseOpened` / `CaseRuled` / `CaseLapsed`,
  `ConsistencyCriterion`. Needs two new rules to matter at all: a Pardon effect and deterrence.
- **Tests.** Case opens only from a real recent break; each ruling's effect; lapse; determinism; round-trip;
  criterion scores consistent > inconsistent.
- **Size.** Core ≈ 400 lines, tests ≈ 300, Godot ≈ 200.
- **Weaknesses.** A god with no laws gets no decisions. One villager's fate is invisible in a town of 100. The
  only active button that changes the world is Smite, which the Verdict punishes – players learn "always pardon",
  which is one passive pattern replaced by another.

### C. Crossroads (the town faces a fork and asks which way)

A town-level dilemma with two stated options: a lean harvest (ration equally / feed the workers first),
strangers at the gate (welcome / turn away), a crowded quarter (split families / stay together). If the player
stays silent the town decides by its own temperament (average traits) and the feed says what it chose.

- **Tension.** Restraint vs Wellbeing in its purest form: silence is restraint, but the town may choose badly.
  Fairness: ruling differently on the same question twice.
- **Hidden Verdict.** Rulings join `restraint.interventionKinds` with a weight; consistency per dilemma.
- **Readable.** One banner, two buttons with plain consequences, a countdown. Very clear.
- **Config.** `crossroads`: a list of dilemmas (trigger metric + threshold, two options, each a list of effects
  from a fixed vocabulary: food, happiness, population, unrest), interval, open time.
- **Core.** `CrossroadsSystem`, `ChooseCommand`, an effect interpreter, events `DilemmaRaised` / `DilemmaDecided`.
- **Tests.** Each trigger, each effect, the town's own choice is deterministic, round-trip.
- **Size.** Largest: Core ≈ 700 lines plus at least four written dilemmas; every new dilemma is new content.
- **Weaknesses.** Needs Restraint rescaled to bite (see section 1). Drifts towards a card game laid over the
  simulation – choices come from a deck, not from villagers the player can see.

## 3. Recommendation: A, prayers

- It is the only candidate where the answer is found **by looking at the town** (whose bar is low, who broke
  what), which is what the mid-game lacks.
- Both grants reuse effects that exist (Bless, Decree). No new power rules in v1.
- It is a superset: a Trial is a Mercy prayer, a Crossroads option is a prayer with two askers. If v1 plays well
  the other kinds arrive through the same system, command, events and criterion.
- `RequestsCriterion` is generic (requests granted / ignored, deserved / undeserved) – it fits the plan's second
  game, where NPCs ask things of the player.

## 4. Smallest version worth playtesting (v1)

**Scope:** Food and Repeal prayers only. Grant or let lapse. One new hidden criterion.

**Rules (all in Core)**
- From `firstAfterYears`, while the town is not lost and has at least `minPopulation` people, a prayer is due every
  `meanIntervalYears` ± jitter, independent of population (order stays linear – pillar 1). Never more than
  `maxOpen` open; a due prayer waits.
- Kind and petitioner are picked with `IRandom` from eligible villagers. Food / need: a household member's hunger
  ≥ `needMinHunger`. Food / whim: greed ≥ `whimMinGreed` and hunger below the need level. Repeal / whim: the
  petitioner broke that active law within the recent-break window. Repeal / need: did not break it and
  happiness < `needMaxHappiness`. `whimChance` picks between need and whim when both have candidates. If nobody
  is eligible, no prayer this time (retry after `retryDays`).
- `GrantPetitionCommand(id)`: applies the Bless effect at the petitioner's home (spends `blessCost`; rejected with
  `CommandRejected` when power is short) or turns the law off; household gains `grantedHappiness` and
  `grantedFaith`. Logged as the usual Bless / Decree with tag `asked`, plus one `Petition` record.
- Lapse after `openYears`: household loses happiness and faith (need more than whim). Logged as a World
  `Petition` record. If the petitioner dies or the town is lost, the prayer is dropped unjudged.
- A lost town does not pray (D68).

**Config – `balance.json`**
```jsonc
"petitions": {
  "firstAfterYears": 12, "meanIntervalYears": 4, "intervalJitter": 0.3, "retryDays": 1,
  "minPopulation": 8, "maxOpen": 2, "openYears": 2.5, "whimChance": 0.4,
  "food":   { "weight": 1, "needMinHunger": 60, "whimMinGreed": 0.6 },
  "repeal": { "weight": 1, "needMaxHappiness": 40 },
  "grantedHappiness": 10, "grantedFaith": 0.04,
  "lapsedNeedHappinessLoss": 15, "lapsedNeedFaithLoss": 0.06,
  "lapsedWhimHappinessLoss": 6,  "lapsedWhimFaithLoss": 0.02,
  "texts": { "foodNeed": ["My children have not eaten."], "foodWhim": ["A feast would please us."],
             "repealNeed": ["The {law} law is breaking us."], "repealWhim": ["Why keep the {law} law at all?"] }
}
```
4 years ≈ 41 s at Normal, 21 s at Fast; open for 2.5 years ≈ 26 s / 13 s. About 9 prayers fall in minutes 3–9.

**Config – `verdict.json`**
```jsonc
"listening": {
  "weight": 2.0, "requestKind": "Petition", "grantedTag": "granted", "deservedTag": "need", "undeservedTag": "whim",
  "undeservedPenalty": 2.0, "minRequests": 3, "tooFewScore": 0,
  "answeredText": "You answered {count} of {total} prayers of real need.",
  "indulgedText": "You granted {count} {count|wish|wishes} of the already full.",
  "deafText": "{count} {count|prayer|prayers} went unanswered."
}
// titles: Win "The God Who Listened", Lose "The Deaf God", Ambiguous "The Distracted Ear"
```
Score = (needs granted − needs ignored) / needs − `undeservedPenalty` × whims granted / whims, clamped to [−1, 1].

**New Core types:** `Model/Petition`, `Model/PetitionKind`, `Config/PetitionsConfig`, `Systems/PetitionSystem`
(after LawCompliance, before Chaos), `Commands/GrantPetitionCommand`, `Events/PetitionRaised|Granted|Lapsed`,
`Judgment/Criteria/RequestsCriterion`, `Judgment/RequestsConfig`, `TownActionKinds.Petition` + tags,
`ConfigValidator` rules. `TownState` gains `Petitions`, `NextPetitionTick`, `NextPetitionId`.

**Godot (thin):** `PetitionPanel` with two pooled cards built once (reads `State.Petitions`, subscribes to the
three events, sends `GrantPetitionCommand`), a marker in `VillagersLayer`, three feed lines in `EventFeed`.

**Test plan**
- Core: none before `firstAfterYears` / below `minPopulation` / in a lost town; never more than `maxOpen`; need
  and whim tagged from state as specified; grant applies the effect, spends power, logs Bless + `asked` + Petition;
  grant without power is rejected and the prayer stays open; lapse applies the losses and logs; petitioner's
  death drops the prayer; same seed + same commands = same prayers; `TownState` with open prayers round-trips.
- Judgment: all needs answered and no whim granted = +1; nothing answered = −1; everything granted = −1; fewer
  than `minRequests` = neutral; reasons use the configured texts; no town types referenced.
- Verdict targets (one `--report verdict` run, 20 seeds, no sweep): existing `steward` – ignores every prayer –
  becomes **Ambiguous**; new `listener` (steward + grants needs only) **Win**; new `genie` (steward + grants
  everything) **Ambiguous**; the other five players keep their targets.
- Cadence: SimRunner prints prayers raised per real minute at 1x; target 1–2 a minute from minute 2.
- Godot: SmokeTest checks a card appears for a raised prayer and that pressing Grant removes it; LongRun unchanged.

**Estimate behind the targets** (arithmetic on D67's table, not a run): steward scores 0.57 over weights summing
to 5. Adding Listening at weight 2: deaf (−1) → (2.85 − 2) / 7 ≈ 0.12, Ambiguous; genie (−1) the same;
discerning (+1) → ≈ 0.69, Win; all needs plus half the whims (0) → ≈ 0.41, Win. The happiness lost to lapsed
prayers is not counted here and pushes the deaf steward lower.

## 5. Open questions for the playtest

- Is the need / whim tell too obvious or too subtle? The knob is what the card shows.
- Do two kinds stay interesting for nine prayers, or is House needed sooner?
- At Fastest a prayer is open for ≈ 6 s. If that is unfair, the window needs a real-time floor – a presentation
  setting that Core would have to own.
- Repeals happen once or twice a run; the existing Fairness scale hardly notices them. If refusing a repeal
  never feels costly, Fairness needs an `asked` weight or a count-based term.

## 6. As built (Phase C, D74)

Section 4 was the plan; this is what changed when it met the simulation.

- **House prayers are in v1.** Measured: the town is never short of food and nobody is unhappy before year 50, so
  Food and Repeal prayers are almost always whims. Crowding is the real mid-game hardship (30–60 % of adults live
  above capacity), so House prayers carry the needs. Grant = the next house is finished at once, 30 power, logged
  as `Raise`. Weights: house 1.5, food 0.5, repeal 1.
- **The card shows a fact line**, fixed when the prayer was raised, instead of a live bar.
- **Listening abstains** (weight 0) below 3 prayers, and its weight is 1.75 (2.25 since D77).
- **One card, not two** (D79): `maxOpen` is gone – the timing only ever allowed one open prayer. The card has Find
  and Grant buttons and lets every other click through to the map; the petitioner's light is drawn on screen.
- **A refused whim counts for the god** (D77, credit 0.2), and a real need still open at THE RESET or when the town
  is lost counts as refused; an open whim is forgotten.
- **Smiting the petitioner is a refusal** (D75): the prayer is logged as unanswered, the household takes the lapse
  losses. A petitioner who dies any other way still takes the prayer with them, unjudged.
- **Config** lives in `balance.json` → `petitions` and `verdict.json` → `listening`; texts are per kind and per
  need / whim (`speech`, `detail`, `granted`, `lapsed`).
- **Result (20 seeds):** ignore everything → Ambiguous 19/20; grant everything → Ambiguous 20/20; grant what looks
  like a need → Win 20/20. Spiral medians 9.7–11.0 min.
