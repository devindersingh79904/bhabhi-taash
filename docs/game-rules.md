# Bhabhi Taash Game Rules Spec (BHABI-4)

> Source of truth for rules: `docs/research.md` §1–§2 (+ Hinglish copy in `artifacts/design/current/ref-rules.png`). Research stays canonical; sync it first, then this doc. The headless engine must implement **exactly** what is written below — nothing else.

## 1. Constants & Dealing
- Deck: standard **52 cards**, no jokers, **no trump**. Rank high→low: `A K Q J 10 9 8 7 6 5 4 3 2`.
- Players `N ∈ {4,5,6}` (settings-driven). Seats are offsets from the current dealer (`+k` = k-th seat clockwise from dealer). Dealer rotates clockwise after each completed round, except Restart, which keeps the dealer.
- Dealt clockwise **1 card at a time starting from dealer's left**:

| N | Hand sizes (clockwise from dealer) | Who gets extra cards | Σ |
|:-|:---|:---|--|
| 4 | `13 13 13 13` | none (uniform) | 52 ✓ |
| 5 | `11 11 10 10 10` | seats `+1`,`+2` get 11 | 52 ✓ |
| 6 | `9 9 9 9 8 8` | seats `+1`..`+4` get 9; remaining two get 8 | 52 ✓ |

- Opening lead: holder of `A♠` must lead Trick 1 (strict mode on by default per variant table §6; when off, `A♠` holder may open with any card).

## 2. State Machine
`MatchEngine` is synchronous: each command (`Play`, `TakeFromLeft`, `Concede`) resolves completely, checks I1, then delivers its events in order.
Core therefore has two states: awaiting input (`CurrentSeat`, with `AwaitingLead` before the first card of a trick) and over (`IsOver`).

The UI adds presentation states while it replays events, with input locked. `Dealing` is a short animation; the other states are `AnimatingCard`, `ResolvingTrick`, `PrivacyShield` and `GameOver`.

| UI transition | Trigger |
|:--|:--|
| Dealing → AwaitingInput | deal animation done; the A♠ holder is on turn |
| AwaitingInput → AnimatingCard | a command returned `MoveError.None` |
| AnimatingCard → ResolvingTrick | `TrickClean` or `Thulla` is next in the queue |
| AnimatingCard, ResolvingTrick → AwaitingInput | the event queue is empty and no shield is needed |
| any → PrivacyShield | the turn moves to a different human; after the last human has taken the phone it is shown again only if the app was left |
| PrivacyShield → AwaitingInput | the named player confirms |
| any → GameOver | `MatchEnded` |
| GameOver → Dealing | restart: new engine, new correlation id, animations cancelled |

A rejected command returns a `MoveError` and changes nothing. A command sent from inside an event listener returns `Busy`.
Take-from-left is not a state; it is a command allowed only while `AwaitingLead`.

## 3. Valid Moves & Trick Resolution
- **Lead phase**: leader plays any card; its suit becomes the **led suit**.
- **Follow suit**: every subsequent active seat clockwise must follow the led suit if held; off-suit while holding led suit = illegal (rejected, never queued).
- **Clean trick** (all act, all follow): cards go face-down to waste; holder of the **highest led-suit card played** takes power and leads next.
- **Thulla (immediate stop)**: first void player playing off-suit stops the trick instantly; later seats never play that trick. The player with the **highest led-suit card among cards actually played so far in the trick** picks up **all** current-trick cards and leads next. Consecutive thullas across tricks simply re-evaluate void tracking per pickup.
- **Trick 1 protected (`Thulla Maaf`, default ON)**: no Thulla pickup can occur on Trick 1 regardless of voids; all Trick-1 cards move face-down to waste; `A♠` holder leads Trick 2.

## 4. Special Mechanics
### 4.1 Last-card escape modes ("Cannot Escape with Power")
Setting `LastCardMode ∈ {WasteDraw, NeighborDraw, FreeEscape}` (research §2 row "Last Card Power Win"; MVP default `WasteDraw`). A player may not escape by winning a clean trick with their final card; instead, **before the completed trick joins the waste**:
1. Draw 1 random card from the shuffled prior waste pile — **excluding the just-completed trick's cards**; then lead the drawn card (FreeEscape mode: skip the draw and escape while at least two opponents still hold cards; with one opponent left, draw as in WasteDraw).
2. **Empty-waste fallback** (prior waste empty after exclusion): `NeighborDraw`/default → draw 1 random card from immediate left active neighbor; if none available → player escapes and lead passes clockwise.

3. The drawn card must be led, so take-from-left is not available on that lead. If it wins a clean trick again, repeat the draw; if it is beaten, the player is safe; on a thulla they pick up as usual (two players left: they lose, §5).
4. If every other player emptied on the same trick, the power holder is the Bhabhi, in every mode and at any player count.

### 4.2 Take-from-Left
- Timing: **only while awaiting the lead** of any trick (never mid-trick), gated by setting (§6) + confirmation modal in UI.
- Effect (atomic): taker receives **ALL** cards of the targeted left seat; that neighbor drops to 0 and is marked `SAFE #N` immediately at this instant.
- Targeting: nearest still-active seat on taker's immediate left (skip already-escaped seats, per research §4 case 6); unavailable if none.
- **2-player guard**: disabled or warned when exactly 2 active players remain (transferring the opponent's full hand = instant self-loss), then termination check runs immediately (`activePlayers.Count == 1`).

## 5. Escape Order, Points & Termination
- Escape timing: evaluated **only** at trick resolution or take-from-left — never mid-trick. Reaching 0 cards without holding next lead ⇒ `SAFE #N`, N = finish order, assigned once and monotonically increasing (I8). Players who empty on the same trick are ranked clockwise from the power holder.
- Points (ref-rules.png copy, ranks-based): **1st safe +N (number of players), each next one less, loser +1**, so nobody ever scores 0 or less (product decision 2026-12-24, replaces +3/+2/+1/−3 in ref-rules.png). On a concede the conceding player is the loser (+1) and unfinished players score +2. Loser label default `Bhabhi`; **configurable** (`Pabho`/`Donkey`) per research §2 "Loser Title" toggle. Conceded games count as lost (copy line: Restart / beech me menu: Game lost (conceded) count hoga).
- 2-player endgame fast-loss (Pagat, research §1.5): A leads final card, B follows lower same-suit with 0 left simultaneously → A loses immediately; if B still has cards after waste-drawn lead: B higher ⇒ A escapes/B is Bhabhi; B void (thulla) on that lead ⇒ A loses immediately (loop prevention). The thulla rule applies to any drawn lead, from waste or neighbour.
- **Termination**: match ends when exactly one player still holds cards → that player is the loser/Bhabhi label. Headless sims additionally abort any match exceeding a cycle cap (>500 tricks) as a rule-regression failure (never valid under these rules).

## 6. Settings-Driven Variants & Decisions Per Toggle

| Toggle | Default | ON behavior | OFF / alt behavior | Source note |
|:--|:--|:--|:--|:--|
| Trick 1 Protected (Thulla Maaf) | **ON** | no pickup on trick 1 | live thulla pickup allowed | research §2 row 1 |
| Strict `A♠` Lead | optional (canonical: must play `A♠`) | opener must play `A♠` itself | `A♠` holder may lead any card | research §2 row 2 |
| Last-card mode | WasteDraw (neighbor fallback) | per §4.1 modes Waste/Neighbor/Free | n/a (3-value enum) | research §2 row 3 |
| Take from Left | **ON** at trick start, all cards transfer | long-press left seat → modal → §4.2 | disabled; 2P guard warns/instant-loss risk | research §2 row 4 |
| Direction (deal order) | Clockwise 1-by-1, rotating dealer | canonical clockwise | anticlockwise "Take from Right" variant (optional post-MVP) | research §2 row 5 |
| Match format | single round | running score across rounds | letters match not in version 1 | Q4, closed |
| Loser label | `Bhabhi` (configurable) | display string swap only (`Pabho`/`Donkey`) | — | research §2 row 7 |
| Handedness | Center | UI mirror of secondary controls (**no rule effect**; legality identical for L/R users) | Right / Left mirrors asym controls | research §3 ergo notes |

## 7. Invariants for Headless Validation (asserted by Core tests & sims ≥10k matches)
1. **I1 Conservation**: hands + waste = exactly 52 after every state transition (violation = FATAL log, sim fail).
2. **I2 Deal counts** match §1 table per N; total always 52; dealer seat rotates each completed round (Restart keeps it).
3. **I3 Turn rotation**: strictly clockwise ring; escaped seats skipped permanently.
4. **I4 Follow-suit enforcement**: engine never accepts off-suit while player holds ≥1 led-suit card (strict mode aside from opening lead restriction which is separate).
5. **I5 Thulla stop atomicity**: trick ends at first void play; no further plays recorded that trick; pickup goes solely to highest led-suit played set at stop time.
6. **I6 Take-from-left legality window**: rejected unless awaiting-lead; transfer atomic; left neighbor marked SAFE immediately; guard fires when activePlayers == 2 before applying in strict builds.
7. **I7 Last-card exclusion**: drawn card never taken from just-completed trick's cards; fallback chain honored exactly as §4.1 with logged decision reason.
8. **I8 Escape monotonically increasing ranks**; points assigned once per player per match end.
9. **I9 Settled state**: listeners only ever see a finished command; commands from inside a listener are rejected as `Busy`; a throwing listener cannot damage the match.
10. **I10 Bounded termination**: sims cap tricks >500 and fail the run; production matches must reach GameOver deterministically under default settings for all N∈{4,5,6}.

## Open Items (flagged contradictions/ambiguities — pending product decisions)
- Q3 closed: every hand has at least 8 cards on trick 1, so a last-card win cannot happen there.
- Q2 closed: every rank scores, see §5.
- Q4 closed: the app plays single rounds and keeps a running score. The letters match (B-H-A-B-H-I) is not part of version 1.

## 8. Bots
Bots see their own hand and public information only (`BotView`, `BotMemory`), and never use take-from-left.
- **Easy**: random legal card; while others can still act, picks two at random and plays the lower.
- **Medium**: leads its lowest card, prefers a low card in a suit where a later player is known to be void and someone else will pick up, avoids suits where it would pick up itself, ducks just under the best card, and sheds its highest card when discarding, last to act, or on protected trick 1.
- **Hard**: counts discards, voids and picked-up cards, and weighs the risk of a pickup against shedding a high card. The estimate sharpens as cards leave play, which decides the endgame; a draw from the waste resets the discards it remembers.
- Delay: 450-900 ms; 250 ms with one legal card (deliberately prompt); 200 ms once all humans are safe; halved at 2x speed.
