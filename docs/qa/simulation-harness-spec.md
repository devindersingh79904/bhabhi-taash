# Simulation Harness Spec — BHABI-14 "QA simulations and edge cases"

Headless Monte-Carlo invariant sweep over Bhabhi.Core via plain `dotnet test` (no Unity required; core asmdef is pure C# per architecture.md §7). Complements docs/game-rules.md §7 invariants I1–I10; rule semantics stay canonical there. This doc owns HOW sims run, not the rules themselves.

## 1. Scope matrix
| Config N | Players/match | Min matches | Default settings baseline | Variant sweeps targeted separately |
|:--|:--|:--|:--|:--|
| 4 | 13/13/13/13 | >=10,000 | all defaults (game-rules.md §6) | toggles see regression-checklist.md |
| 5 | seats +1,+2 get 11 | >=10,000 | idem | idem |
| 6 | seats +1..+4 get 9 | >=10,000 | idem | idem |
Minimum total 30k full matches/build ("N>=10,000 across 4P/5P/6P"); raise via env `BHABI_SIM_MATCHES`. Every match = fresh deal -> GameOver under default settings unless a deliberate variant test overrides one toggle. No real-time delays: tight loop, RNG only behind seeded source.

## 2. Success criteria per acceptance criterion
| # | Criterion | Asserted by | Hard pass bar | Invariant(s) |
|:--|:--|:--|:--|:--|
| SC-1 | 0 deadlocks | watchdog: tricks > cycle cap OR zero state-transitions for budget steps => abort as FAIL + FATAL log; never silently retry same seed | abort count == 0 | I3,I9,I10 |
| SC-2 | 0 illegal moves accepted | every engine-accepted move re-validated against follow-suit rule offline; MoveRejected events counted but any ACCEPTED off-suit while holding led suit fails run | accepted-illegal == 0 | I4 |
| SC-3 | Card conservation always exactly 52 | sum(hands + waste + current-trick stack [+ take-from-left in-flight boundary]) checked at EVERY quiescent transition (not just match end); violation writes FATAL per logging.md and fails immediately | breaches == 0 | I1 |
| SC-4 | Termination with EXACTLY ONE Bhabhi | each match reaches GameOver finite tricks; loser set size==1, SAFE ranks unique+monotonic assigned once (I8); points +N down to +1 once/player | non-terminating or multi/no-loser matches == 0 | I8,I10 |
| SC-5 | Cycle cap (>500 tricks) enforced by harness AND engine | research §4 case7 / game-rules §5: sim aborts a match exceeding the cap as rule-regression failure; cap trips must be 0 on defaults for all N — if any trip occurs it is a product bug, not retried away | trips == 0 default matrix | I10 |
| SC-6 | Dealer rotation & deal counts every round | per-match: hands sizes match §1 table per N and dealer seat rotates clockwise after each completed round | mismatches == 0 | I2 |
| SC-7 | FSM edge validity | listener wraps event stream StateChanged/MatchEnded; any transition not in game-rules.md §2 table throws/fails; mutations attempted outside AwaitingInput rejected (dev/test build throws) | invalid edges == 0 | I9 |
| SC-8 | Determinism from seed (section 4) | re-running recorded manifest reproduces identical trace digest + scorecards byte-for-byte | diffs == 0 | - |

## 3. Seeded RNG plan & list
- All randomness enters through `IRandomSource`; sims inject `SeededRandomSource(seed)` only. Never System.Random or SecureRandomSource inside sweeps (platform-dependent => irreproducible). Requirement: source uses pure integer arithmetic so bit-identical across desktop CLR / Mono / Unity IL2CPP — add an assertion test comparing two runtimes' first-10k draws when device runs become available.
- Seed scheme (deterministic, documented so any third party can regenerate): for config N and match index i, seed = BASE_N XOR splitmix-style scramble of i with fixed constant, then logged verbatim into the manifest. BASE constants live as code consts next to the harness (`SimSeedBase.N4/N5/N6`), recorded here on first CI run; do not hand-edit after baseline exists.
- Failure-minimal seeds (first failing per property, max 200 kept) written to artifacts/BHABI-14/sim-failures.jsonl alongside corr-id context; each line carries {runId,n,settingsToggles,seed,tricksUsed,outcomeLogDigest} plus correlation-id per logging.md rollover policy.

## 4. Determinism reproduction procedure from a seed
1. Record every sim run's seed+settings in the manifest jsonl BEFORE asserting (append-first pattern) so crashes still leave evidence.
2. Reproduce one case: `dotnet test --filter FullyQualifiedName~SimulationHarnessTests.ReproduceSingleSeed -e BHABI_SIM_SEED=<s> -e BHABI_SIM_N=<n>`; compare trace digest + final scorecard against manifest entry; mismatch => FAIL determinism.
3. Cross-check RNG grammar test (deck shuffle equality across same/different seeds already covered by LeaderAndDeterminismTests — extend pattern for draw-order stability under IL2CPP when device phase opens).
4. Corr-id minting stays UI-layer only (architecture §2); sims bypass it with literal `[-]` fields where absent, matching logging.md missing-value rule exactly — QA grep hook regex validates all sim log lines too.

## 5. Engine seam binding (bind once core API lands — names below are contract, not guesswork)
Currently OBSERVED in tests/Bhabhi.Core.Tests (written by engine agent, read-only to us): namespaces Bhabhi.Core.{Cards,Decks,Randomness,Dealing,Domain}; CardDeck.CreateStandard52().Shuffled(IRandomSource)->Cards/Count; SeededRandomSource(long seed)/SecureRandomSource()/IRandomSource.NextNonNegativeBelow(int) range [0,max), ArgumentOutOfRangeException on <=0 bound; Dealer().Deal(deck,n[,dealer])->DealOutcome{HandsByAbsolutePlayerIndex[],FirstLeaderAbsolutePlayerIndex,DealerSeatIndex(+counts accessors)}; InvalidPlayerCountException / ArgumentNullException paths; DistributionTable.IsSupportedPlayerCount(n). Task brief mentioned "DealResult" — canonical observed name is DealOutcome; treat as alias, do NOT introduce a second type.
EXPECTED-but-TBD until GameEngine lands (map then here; generic per brief):
| Seam needed | Expected shape | Used for |
|:--|:--|:--|
| GameSettings/toggles record | Trick1Protected bool(default ON), StrictAceLead bool(optional; canonical must-play-A♠), LastCardMode enum {WasteDraw,NeighborDraw,FreeEscape}(default WasteDraw), TakeFromLeftEnabled(bool default ON), LoserLabel string(default Bhabhi), N∈{4,5,6} | SC-matrix sweeps × toggles; invalid enums fallback+WARN (architecture §4) |
| MatchConfig/Builder factory | MatchConfig(N,settings,seed)->engine instance with injectable ILogSink + event sink | harness construction, correlation-id wiring boundary test |
| FSM state enum + transitions | exactly game-rules.md §2 states Dealing→AwaitingInput→AnimatingCard→ResolvingTrick→PrivacyShield→GameOver (+restart rollover to Dealing) | SC-7 edge-validity listener |
| Command API | SubmitPlay(cardId)/TakeFromLeft()/Concede() rejecting illegal calls without mutation outside AwaitingInput (I9); Take-from-left only while awaiting lead (game-rules §4.2/I6) | SC-2 rejection counters; E6 matrix rows |
| Event stream | StateChanged/MoveRejected/TrickResolved/EscapeAssigned/MatchEnded ordered per architecture §3 | all assertions ride events, never peek privates |
| Cycle-cap hook | engine/harness accepts trick cap param default 500 -> abort+fail signal on breach | SC-1/SC-5 wired identically both sides |

## 6. CI invocation & triage
- Unit+sims gate: `dotnet test tests\Bhabhi.Core.Tests -c Release` (sims tagged Category=Sim if the agent tags them; otherwise filter by namespace once final). Budget target: <=10 min for >=30k matches — measure first run, then tighten batch size not match count below floor.
- Any FATAL line emitted during sim = invariant breach => whole run FAILS regardless of other passes (logging.md level semantics; grep pattern in logging.md "QA Grep Hooks").
- Known open rule ambiguities that can flip pass/fail semantics until product decides (track in docs/game-rules.md Open Items): Q3 Trick-1×last-card interaction, Q2 scoring beyond rank 3, Q4 letters-match format. Sims assert CURRENT spec text only; do not encode undocumented behavior here.
