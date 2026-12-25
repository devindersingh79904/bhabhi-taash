# Bhabhi (Thulla / Getaway) — Research & UX Baseline (`BHABI-2`)

> Sources: Pagat.com (*Getaway*), Thulaa (Keeda Studios), Bhabhi.org, Google Play apps (Unreal Games, Oengines, Sirra, Pyliq, Keeda, YDH), open-source engines (`rushbyte00/get-away-bhabhi`, `syedhadi209/Thulla-Cards-Game`, `himmatMahal/bhabhi`), Hoober (2013/2017) & Ingram (2016) thumb-zone studies, Android Accessibility/Edge-to-Edge/Haptics docs, Unity UI/SafeArea/Text docs.

---

## 1. Canonical Bhabhi Rules (Recommended Standard)

### 1.1 Deck, Rank & Clockwise Deal (4 / 5 / 6 Players)
- **Deck**: Standard 52-card pack, no Jokers, no trump suit.
- **Rank (High → Low)**: `A > K > Q > J > 10 > 9 > 8 > 7 > 6 > 5 > 4 > 3 > 2`.
- **Distribution**: Dealt clockwise **1 card at a time starting from dealer's left**; dealer rotates clockwise each round:
  - **4 players**: `13, 13, 13, 13`
  - **5 players**: `11, 11, 10, 10, 10` (seats `+1`, `+2` from dealer receive 11)
  - **6 players**: `9, 9, 9, 9, 8, 8` (seats `+1`..`+4` from dealer receive 9)
- **Opening Lead**: Holder of the **Ace of Spades (`A♠`)** must lead **`A♠`** to start Trick 1.

### 1.2 Trick 1 (`A♠`) — Protected (`Thulla Maaf`)
- Every active player plays 1 card (Spades if held; any card if void in Spades).
- **No Thulla pickup on Trick 1** (prevents deal-RNG turn-1 pile dumps).
- All Trick 1 cards move face-down to the **waste pile**; the `A♠` holder leads Trick 2.

### 1.3 Trick 2+ — Follow Suit & Thulla
- **Lead**: Trick leader plays any card; its suit is the **led suit**.
- **Follow Suit**: Active players clockwise must play a led-suit card if held.
- **Clean Trick**: All active players follow suit → trick moves face-down to **waste pile**; **highest led-suit card** holds power and leads next.
- **Thulla (Immediate Stop)**: First void player playing an off-suit card **stops the trick immediately** (subsequent seats do not play). The player with the **highest led-suit card played so far** picks up **all** cards in the current trick and leads next.

### 1.4 Special Mechanics: Last Card Waste Draw & Take from Left
- **Last Card Waste Draw ("Cannot Escape with Power")**:
  - A player cannot escape by winning a clean trick with their final card.
  - Before the completed trick is added to waste, that player draws **1 random card from the shuffled prior waste pile** (excluding the just-completed trick) and **leads the drawn card**.
  - **Empty-Waste Fallback**: If prior waste is empty, draw **1 random card from the immediate left active neighbor** (if unavailable, player escapes and lead passes clockwise). Pagat does not cover an empty waste; this fallback is our decision.
  - **Free Escape variant**: only with more than two players. With one opponent left, the player must draw from waste and lead ([Pagat](https://www.pagat.com/inflation/getaway.html), Variants; rechecked 2026-12-24).
- **Take from Left (Before Trick Lead)**:
  - Before any trick's lead card is played, an active player may **long-press their immediate left active neighbor's seat** (+ confirmation modal) to take **ALL** cards from that neighbor.
  - The left neighbor drops to `0` cards and **escapes immediately**; check immediately whether `activePlayers.Count == 1`. (Disabled or warned at 2 active players, as taking opponent's cards causes instant loss.)

### 1.5 Escaping & Bhabhi Loss Condition
- **Escape Timing**: Evaluated only at trick resolution or Take-from-Left, never mid-trick. Reaching `0` cards without holding next lead on a clean trick marks the player `SAFE #N`.
- **2-Player Endgame Fast-Loss (Pagat)**:
  - Player A leads final card, B follows with lower same-suit card:
    - If B now also has `0` cards (simultaneous empty) → **A loses (Bhabhi)** immediately (A held power).
    - If B still has cards → A draws 1 from prior waste and leads: if B plays higher same suit → **A escapes, B is Bhabhi**; if B plays **Thulla** (void) → **A loses immediately (Bhabhi)** (prevents infinite loops).
- The sole remaining player holding cards is **Bhabhi**.

---

## 2. Regional Variants & Rule Conflicts (Defaults vs. Settings Toggles)

| Dimension | Variants Observed | Canonical Default | Settings Toggle |
| :--- | :--- | :--- | :--- |
| **Trick 1 Thulla** | Protected (`Thulla Maaf`) vs. Live pickup on Trick 1 | **`Thulla Maaf` ON** | `Trick 1 Protected: On / Off` |
| **Opening Card** | Must play `A♠` vs. `A♠` holder leads any card | **Must play `A♠`** | `Strict A♠ Lead` (optional) |
| **Last Card Power Win** | Waste draw vs. Left-neighbor draw vs. Free escape (3+P) | **Waste Draw** (neighbor fallback) | `Waste Draw / Neighbor Draw / Free Escape` |
| **Take from Left** | Allowed at trick start (all cards) vs. Disabled vs. Coin-offer | **On (Trick Start)** | `Take from Left: On / Off` |
| **Direction & Deal** | Clockwise 1-by-1 vs. Anticlockwise (`Take from Right`) / Handicap | **Clockwise 1-by-1** (rotating dealer) | `Direction` (optional) |
| **Match Format** | Single round vs. Multi-round Letters (`B-H-A-B-H-I`) | **Single Round** (letters match not in version 1) | None |
| **Loser Title** | `Bhabhi` vs. `Pabho` / `Donkey` (cultural sensitivity) | **`Bhabhi` (configurable)** | `Loser Label` toggle |
| **3P / >6P / Trump** | 3P (`18,17,17`); 7–10P (2 decks); Kerala *Donkey* (trump) | **4–6P, 1 deck, No-Trump** | 3P optional; 2-deck/Donkey post-MVP |

---

## 3. Mobile Card Game UX & Unity Android Guidelines

- **Orientation & Edge-to-Edge Safe Area**:
  - **Portrait-first** (~90% mobile hold) with adaptive **Landscape** layout for tablets/foldables.
  - Extend table felt edge-to-edge; constrain all seats, HUD, and hand inside `Screen.safeArea` (required on Android 15+ API 35). Keep scrollable racks `≥16–24dp` clear of left/right/bottom `systemGestures` insets.
- **Seat Ring & Card Origin**:
  - Clockwise ring for 4/5/6 seats; cards **always animate from the throwing player's seat** (`220–280ms`) into the center fan, with card-count badge, active-turn ring, and `SAFE #N` badge.
- **Hand Layout (`13` to `35+` Cards) & Touch Targets**:
  - Suit-grouped (`♠ ♥ ♦ ♣`, `A → 2`), **dual top-corner indices** (visible for both left- and right-handed fans), and `≥48dp × 48dp` touch targets.
  - **1–13 cards**: Single gently curved row. **14–24 cards**: Auto-switch to **2 staggered rows** (`~45%` vertical offset). **25–35+ cards**: **2 staggered rows with scroll or sticky suit-jump tabs** (`♠5 ♥8 ♦6 ♣9`).
- **Card Interaction & Gesture Disambiguation**:
  - **Tap-to-Select** (`+20–24dp` vertical pop) + **Tap-Confirm / Thumb Play CTA / Drag-to-Center** (prevents accidental single-tap throws). Offset dragged/inspected cards `+32–48dp` above the finger centroid to avoid thumb occlusion.
  - Dim illegal cards (`alpha ~0.45`) with shake + `"Must follow <suit>"` feedback; illuminate all + `"VOID — Play any card for THULLA!"` when void.
  - **Long-press separation**: Long-pressing **left active neighbor's seat** triggers *Take from Left* modal; long-pressing **own card** opens a read-only zoom loupe.
- **Left-Handed vs. Right-Handed Single-Thumb Ergonomics**:
  - Anchor hand rack, `"Play"` CTA, and suit-jump chips in the **combined lower-center thumb zone** (Hoober 2013/2017; Ingram 2016) so left- and right-thumbed players have equal zero-shift reachability.
  - Provide a **Handedness Setting (`Center / Right / Left`)** to mirror asymmetrical secondary controls (`Sort`, `Emote`, `Play CTA`) and place destructive/rare actions (`Settings`, `Rules`, `Concede`) in top corners.
- **Family Pass & Play**:
  - Full-screen **Privacy Interstitial** between human turns, auto-skip for escaped humans and when `≤1` active human remains.
  - Mask hands immediately on both `OnApplicationPause(true)` and `OnApplicationFocus(false)`, plus `FLAG_SECURE` / `Activity.setRecentsScreenshotEnabled(false)` (API 33+) so hands never leak in Android Recents.
- **Bot AI, Accessibility & Unity Performance**:
  - Easy, Medium and Hard behaviour is specified in game-rules.md §8.
  - `450–900ms` bot delay (`1x / 2x` speed), `1000–1400ms` trick/Thulla pause, preset **reaction-only emotes**.
  - Optional **4-color deck** (`♠ Black ♥ Red ♦ Blue ♣ Green`), `≥4.5:1` contrast, independent **SFX / Voice / Haptics** (`VibrationEffect` crisp clicks), Unity 6 **Advanced Text Generator** (or TMP SDF fallback + 35% string headroom) for Indic/RTL, split UGUI Canvases, disabled non-interactive `Raycast Target`s, pooled 52 cards, and zero `LayoutGroup` on animated hands.

---

## 4. Critical Edge Cases for Core Engine & QA

1. **Trick 1 `A♠` + Void in Spades (`Thulla Maaf`)**: Trick continues through all seats; cards discard to waste; `A♠` holder leads Trick 2.
2. **Thulla Mid-Trick (e.g., Seat 2 of 6)**: Immediately lock input/timers, resolve `[0..k]`, award pile to highest led-suit card in `[0..k]`, skip Seats 3–6.
3. **Consecutive Thullas**: Clear `voidSuits` flags for every suit picked up in the trick.
4. **Mid-Trick Escape Blocked**: Leader plays final card (`A♥`), later seat plays Thulla → leader picks up pile and does **not** escape.
5. **Last-Card Clean Trick Win + Empty Waste**: Exclude just-played trick from waste pool; if empty, draw 1 from left active neighbor (or clean escape if none).
6. **Take-from-Left Edge Cases**: Skip already-escaped left seats clockwise; immediately mark neighbor escaped and check `activePlayers.Count == 1`; guard 2-player instant-loss state.
7. **2-Player Simultaneous Empty & Loop Prevention**: Both empty on clean trick → leader loses (Bhabhi); Thulla on waste-drawn lead → leader loses immediately; enforce `>500`-trick cycle cap in Monte Carlo QA sims.
8. **Input/Animation & Lifecycle Races**: Strict FSM (`AwaitingInput → AnimatingCard → ResolvingTrick → PrivacyShield → GameOver`), cancel coroutines/tweens on Concede/Restart, mask on `OnApplicationPause`/`Focus`.

## Later research
- Smooth play, missing features and the production release (BHABI-26 to 30): [smooth-play-research.md](../artifacts/research/smooth-play-research.md)
