# Bhabhi Game Rules Spec (BHABI-4)

> Source of truth for rules: `docs/research.md` §1–§2 (+ Hinglish copy in `artifacts/design/current/ref-rules.png`). Research stays canonical; sync it first, then this doc. The headless engine must implement **exactly** what is written below — nothing else.

## 1. Constants & Dealing
- Deck: standard **52 cards**, no jokers, **no trump**. Rank high→low: `A K Q J 10 9 8 7 6 5 4 3 2`.
- Players `N ∈ {4,5,6}` (settings-driven). Seats are offsets from the current dealer (`+k` = k-th seat clockwise from dealer). Dealer rotates clockwise after each completed round.
- Dealt clockwise **1 card at a time starting from dealer's left**:

| N | Hand sizes (clockwise from dealer) | Who gets extra cards | Σ |
|:-|:---|:---|--|
| 4 | `13 13 13 13` | none (uniform) | 52 ✓ |
| 5 | `11 11 10 10 10` | seats `+1`,`+2` get 11 | 52 ✓ |
| 6 | `9 9 9 9 8 8` | seats `+1`..`+4` get 9; remaining two get 8 | 52 ✓ |

- Opening lead: holder of `A♠` must lead Trick 1 (strict mode on by default per variant table §6; when off, `A♠` holder may open with any card).

## 2. State Machine (FSM contract — mirrored in Bhabhi.Core & architecture.md)
States: `Dealing → AwaitingInput → AnimatingCard → ResolvingTrick → PrivacyShield → GameOver`.

| Transition | Guard / trigger |
|:--|:--|
| Dealing → AwaitingInput | deal complete; trick-1 opener determined (`A♠` rule if strict) |
| AwaitingInput → AnimatingCard | legal move committed by human/bot/take-from-left; input rejected otherwise (I4) |
| AnimatingCard → ResolvingTrick | animation done **or** first void/off-suit play lands (Thulla immediate stop) |
| ResolvingTrick → AwaitingInput | next active seat clockwise (skip escaped); trick cleared to waste + power-leader set |
| ResolvingTrick → PrivacyShield | family pass-and-play between humans; auto-skips for escaped players and when ≤1 active human remains |
| PrivacyShield → AwaitingInput | human acknowledge / auto-skip condition met |
| ResolvingTrick \| * → GameOver | termination satisfied (§5) |
| GameOver → Dealing | UI-only restart; cancels tweens/coroutines, new correlation id (logging.md) |

Rules: no game-state mutation outside `AwaitingInput`; timers/input locked during `AnimatingCard`/`ResolvingTrick`; concede/restart/pause must cancel pending animations before reset. Take-from-Left is **not a state** — it is a guarded action evaluated while `state == AwaitingInput && awaiting lead`.

## 3. Valid Moves & Trick Resolution
- **Lead phase**: leader plays any card; its suit becomes the **led suit**.
- **Follow suit**: every subsequent active seat clockwise must follow the led suit if held; off-suit while holding led suit = illegal (rejected, never queued).
- **Clean trick** (all act, all follow): cards go face-down to waste; holder of the **highest led-suit card played** takes power and leads next.
- **Thulla (immediate stop)**: first void player playing off-suit stops the trick instantly; later seats never play that trick. The player with the **highest led-suit card among cards actually played so far in the trick** picks up **all** current-trick cards and leads next. Consecutive thullas across tricks simply re-evaluate void tracking per pickup.
- **Trick 1 protected (`Thulla Maaf`, default ON)**: no Thulla pickup can occur on Trick 1 regardless of voids; all Trick-1 cards move face-down to waste; `A♠` holder leads Trick 2.

## 4. Special Mechanics
### 4.1 Last-card escape modes ("Cannot Escape with Power")
Setting `LastCardMode ∈ {WasteDraw, NeighborDraw, FreeEscape}` (research §2 row "Last Card Power Win"; MVP default `WasteDraw`). A player may not escape by winning a clean trick with their final card; instead, **before the completed trick joins the waste**:
1. Draw 1 random card from the shuffled prior waste pile — **excluding the just-completed trick's cards**; then lead the drawn card (FreeEscape mode: skip draw, escape normally).
2. **Empty-waste fallback** (prior waste empty after exclusion): `NeighborDraw`/default → draw 1 random card from immediate left active neighbor; if none available → player escapes and lead passes clockwise.

### 4.2 Take-from-Left
- Timing: **only while awaiting the lead** of any trick (never mid-trick), gated by setting (§6) + confirmation modal in UI.
- Effect (atomic): taker receives **ALL** cards of the targeted left seat; that neighbor drops to 0 and is marked `SAFE #N` immediately at this instant.
- Targeting: nearest still-active seat on taker's immediate left (skip already-escaped seats, per research §4 case 6); unavailable if none.
- **2-player guard**: disabled or warned when exactly 2 active players remain (transferring the opponent's full hand = instant self-loss), then termination check runs immediately (`activePlayers.Count == 1`).

## 5. Escape Order, Points & Termination
- Escape timing: evaluated **only** at trick resolution or take-from-left — never mid-trick. Reaching 0 cards without holding next lead ⇒ `SAFE #N`, N = finish order, assigned once and monotonically increasing (I8).
- Points (ref-rules.png copy, ranks-based): **1st +3, 2nd +2, 3rd +1; loser −3**. Scoring beyond rank 3 is unspecified in source → see Open items Q2. Loser label default `Bhabhi`; **configurable** (`Pabho`/`Donkey`) per research §2 "Loser Title" toggle. Conceded games count as lost (copy line: Restart / beech me menu: Game lost (conceded) count hoga).
- 2-player endgame fast-loss (Pagat, research §1.5): A leads final card, B follows lower same-suit with 0 left simultaneously → A loses immediately; if B still has cards after waste-drawn lead: B higher ⇒ A escapes/B is Bhabhi; B void (thulla) on that lead ⇒ A loses immediately (loop prevention).
- **Termination**: match ends when exactly one player still holds cards → that player is the loser/Bhabhi label. Headless sims additionally abort any match exceeding a cycle cap (>500 tricks) as a rule-regression failure (never valid under these rules).

## 6. Settings-Driven Variants & Decisions Per Toggle

| Toggle | Default | ON behavior | OFF / alt behavior | Source note |
|:--|:--|:--|:--|:--|
| Trick 1 Protected (Thulla Maaf) | **ON** | no pickup on trick 1 | live thulla pickup allowed | research §2 row 1 |
| Strict `A♠` Lead | optional (canonical: must play `A♠`) | opener must play `A♠` itself | `A♠` holder may lead any card | research §2 row 2 |
| Last-card mode | WasteDraw (neighbor fallback) | per §4.1 modes Waste/Neighbor/Free | n/a (3-value enum) | research §2 row 3 |
| Take from Left | **ON** at trick start, all cards transfer | long-press left seat → modal → §4.2 | disabled; 2P guard warns/instant-loss risk | research §2 row 4 |
| Direction (deal order) | Clockwise 1-by-1, rotating dealer | canonical clockwise | anticlockwise "Take from Right" variant (optional post-MVP) | research §2 row 5 |
| Match format | single round (+ letters `B-H-A-B-H-I` observed) | letters multi-round match mode selector available | single-round only | see Open items Q4 — source cell ambiguous |
| Loser label | `Bhabhi` (configurable) | display string swap only (`Pabho`/`Donkey`) | — | research §2 row 7 |
| Handedness | Center | UI mirror of secondary controls (**no rule effect**; legality identical for L/R users) | Right / Left mirrors asym controls | research §3 ergo notes |

## 7. Invariants for Headless Validation (asserted by Core tests & sims ≥10k matches)
1. **I1 Conservation**: hands + waste = exactly 52 after every state transition (violation = FATAL log, sim fail).
2. **I2 Deal counts** match §1 table per N; total always 52; dealer seat rotates each completed round.
3. **I3 Turn rotation**: strictly clockwise ring; escaped seats skipped permanently.
4. **I4 Follow-suit enforcement**: engine never accepts off-suit while player holds ≥1 led-suit card (strict mode aside from opening lead restriction which is separate).
5. **I5 Thulla stop atomicity**: trick ends at first void play; no further plays recorded that trick; pickup goes solely to highest led-suit played set at stop time.
6. **I6 Take-from-left legality window**: rejected unless awaiting-lead; transfer atomic; left neighbor marked SAFE immediately; guard fires when activePlayers == 2 before applying in strict builds.
7. **I7 Last-card exclusion**: drawn card never taken from just-completed trick's cards; fallback chain honored exactly as §4.1 with logged decision reason.
8. **I8 Escape monotonically increasing ranks**; points assigned once per player per match end.
9. **I9 FSM edge validity**: only listed transitions occur; mutations outside AwaitingInput throw (dev/test builds) or are dropped+WARN (release).
10. **I10 Bounded termination**: sims cap tricks >500 and fail the run; production matches must reach GameOver deterministically under default settings for all N∈{4,5,6}.

## Open Items (flagged contradictions/ambiguities — pending product decisions)
- Q3 Trick-1 × last-card interaction unspecified in research (does a final-card clean win during protected trick 1 trigger draw?). Proposal: treat uniformly via §4.1 after deciding.
- Q2 Rank scoring beyond rank 3 undefined by ref copy. MVP proposal: `+0`.
- Q4 research §2 "Match Format" cell lists two bold defaults ("Single Round + Letters Match") without picking one.