# Bhabhi Unity Architecture (BHABI-4)

> Companions: `docs/game-rules.md` (rule semantics = source of truth), `docs/logging.md`. Targets: **Android AND iOS** (Unity 6 LTS), portrait-first with adaptive landscape fallback per research §3. Dependency rule: arrows point inward only (UI/Persistence → Core); Core references nothing outward.

## 1. Assemblies / asmdefs

| Assembly | UnityEngine refs | Role & test strategy |
|:--|:--|:--|
| `Bhabhi.Core` (.asmdef, no engine types) | none — pure C# | FSM states, valid-move checks, trick resolution, take-from-left guards, deck/seat model, settings matrix validation (game-rules.md). Runs under plain `dotnet test` NUnit EditMode and headless sims ≥10k matches in CI; every invariant I1–I10 asserted at each match boundary; cycle-cap abort (>500 tricks) counts as failure. RNG behind interface for seedable sim runs. |
| `Bhabhi.UI` | yes — MonoBehaviours only at edges | Input controllers map gestures→Core commands; never mutates game state directly except via public command API; renders from emitted events. Zero `LayoutGroup` components on animated hand containers: fixed RectTransform layout + pooled card canvases split UGUI canvases (full perf list stays in research §3 to avoid dual sources). |
| `Bhabhi.Persistence` | optional adapter layer | Implements `ISaveStore` (defined in Core): JsonLocalSave impl, schema-versioned files, corrupt-save fallback (§4 below). No Unity dependency required so save logic is unit-testable headlessly. |
| `Bhabhi.Audio`, `Bhabhi.Haptics` stubs | no-op stubs behind interfaces | `IAudioPlayer`/`IHapticDriver` defined in Core; platform adapters selected by runtime branch (notes §6). MVP ships silent stubs so tests/sims need no device plugins. |

## 2. Data Flow & Correlation-ID Propagation (frontend → backend)
```
UI MatchSetupController ──mint corr-id once──▶ ILogSink instance bound to match lifetime
        │                                            │ same id stamped on every line for this match
        ▼                                            ▼
   Core FSM events ─────────────▶ Persistence writes / future network boundary forwards verbatim
```
- Corr-id generated **by the UI layer at match setup**, not by Core or backend; propagated unmodified across every log line of that match (grammar fixed in logging.md). Missing values emit literal `[-]`. On restart/concede a fresh id rolls over (logging.md policy). If a real backend appears later, it receives and echoes the same header/body field unchanged — "same ID through backend" per global project rules.

## 3. FSM Contract (mirrors game-rules.md §2 exactly)
States: `Dealing → AwaitingInput → AnimatingCard → ResolvingTrick → PrivacyShield → GameOver`; transition table lives in game-rules.md only (single source). Unity-side ownership notes:
- `Bhabhi.Core` owns state + transitions; emits ordered events (`StateChanged`, `MoveRejected`, `TrickResolved`, `EscapeAssigned`, `MatchEnded`) consumed by Bhabhi.UI presentation adapters.
- Input gate: all gesture handlers early-out unless event stream says `AwaitingInput && myTurn`. Timers/tweens cancelled centrally on Concede/Restart/OnApplicationPause(true)/OnApplicationFocus(false) with hands masked immediately (research §4 case 8 lifecycle races).
- Take-from-left is an action window inside AwaitingInput awaiting-lead phase — no extra state added here either.

## 4. Persistence & Settings
- `ISaveStore`: load/save profile+settings synchronously-local; implementation `JsonLocalSave` stores schema version + content hash. Corrupt/unreadable save ⇒ restore **default profile** and log WARN once (logging.md level meanings); boot path never crashes on bad JSON.
- Settings validated against the variants matrix before applying: unknown enum values fall back to defaults with WARN; combinations that would break invariants rejected at validation time, not mid-match.

## 5. Seat Geometry & Interaction Contracts
- **Portrait-first safe area**: table felt extends edge-to-edge as background; ALL interactive widgets constrained inside `Screen.safeArea` (hard requirement Android API 35+/edge-to-edge enforcement; iOS equivalent via SafeAreaInsets bridged to same contract). Scrollable hand rack keeps ≥16–24dp clearance from system gesture insets (values from research §3 unchanged).
- **Seat ring**: seats anchor on the oval felt rim, clockwise; seat i position = `C + (rx·sinθᵢ, −ry·cosθᵢ)` around screen center C with θᵢ stepped evenly per N∈{4,5,6}, dealer-left seat first in deal order. Card animations always originate at the acting player's seat anchor (duration range cited from research §3); card-count badge, active-turn ring, SAFE #N badges render above rims.
- **Long-press target**: ONLY the left active neighbor's seat hit area is long-press actionable, and only while legal (`AwaitingInput && awaiting lead && TakeFromLeft ON && guard passes`): triggers confirmation modal → Core applies §4.2 atomically. Long-press on own card opens read-only loupe instead — gesture spaces disjoint by construction, never overlapping two targets simultaneously.

## 6. Audio/Haptics Platform Notes (both platforms required)
| Platform | Haptic mapping for "crisp click" semantics | Bridge plan |
|:--|:--|:--|
| Android | `VibrationEffect` / tick constant (EFFECT_HAPTIC_TICK class feedback), user-controlled via OS haptic intensity | Unity Input vibration plugin or small AndroidMessage adapter behind `IHapticDriver` stub |
| iOS | Impact Feedback Generator (`.light`/`.medium`) wrapped through native obj-c bridge behind same interface | identical stub API ⇒ zero test changes when adapters land |

Independent SFX/Voice/Haptics user settings; emotes preset reaction-only (research §3). No haptics side effects during headless sims (stubs no-op in CI).

## 7. Testability Hooks
- `Bhabhi.Core` compiled as netstandard/net library target → runs under desktop dotnet CLI without Unity Editor for fast rules tests + Monte-Carlo invariant sweeps across variants matrix × N∈{4,5,6}; ≥10k match smoke per build.
- Deterministic seeded RNG injection makes any failing sim reproducible from a single seed value logged alongside corr-id context.