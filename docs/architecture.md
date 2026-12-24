# Bhabhi Taash Unity Architecture (BHABI-4)

> Companions: `docs/game-rules.md` (rule semantics = source of truth), `docs/logging.md`. Target: Android, Unity 6000.7, portrait. Dependency rule: arrows point inward only (UI/Persistence → Core); Core references nothing outward.

## 1. Assemblies / asmdefs

| Assembly | UnityEngine refs | Role & test strategy |
|:--|:--|:--|
| `Bhabhi.Core` (.asmdef, no engine types) | none — pure C# | FSM states, valid-move checks, trick resolution, take-from-left guards, deck/seat model, settings matrix validation (game-rules.md). Runs under plain `dotnet test` NUnit EditMode and headless sims ≥10k matches in CI; every invariant I1–I10 asserted at each match boundary; cycle-cap abort (>500 tricks) counts as failure. RNG behind interface for seedable sim runs. |
| `Bhabhi.UI` | yes | UI Toolkit, built in C# with `App.uss`. `App` is the composition root and swaps `AppScreen`s. `GameScreen` replays `GameSession` events and sends commands; it holds no rules. Moving cards use `style.translate` with `UsageHints.DynamicTransform`. |
| `Bhabhi.Persistence` | none | Implements `ISaveStore` (defined in Core): `FileSaveStore` and `SaveCodec` (§4). |
| `Bhabhi.Audio`, `Bhabhi.Haptics` | yes | `SoundPlayer` plays recorded card sounds (CC0, `Audio/CREDITS.txt`), varying them so no two in a row match, and synthesised chimes. The project asks for 48 kHz with a 512-sample buffer; the Unity default on Android was 24 kHz, which sounded dull and late. `HapticPlayer` calls Android `VibrationEffect` and does nothing elsewhere. |
| `Bhabhi.Editor` | editor only | `ProjectSetup` creates generated assets, sets player settings and builds. |
| `Bhabhi.Tests`, `Bhabhi.PlayTests` | tests | Edit-mode checks and play-mode tests that drive real screens and save pictures to `Builds/screens`. Rules are tested in `tests/Bhabhi.Core.Tests`. |

`Core/Config/AppConfig` reads optional developer settings from `.env` (see `.env.example`); installed apps use the defaults.

## 2. Correlation ID
`App.StartRound` creates an 8-character id for each match and gives it to the `UnityLogger` that the engine and session log through. Play Again and Restart create a new one. Missing values are logged as `[-]`.

## 3. FSM Contract (mirrors game-rules.md §2 exactly)
Core is synchronous; the animation states belong to the UI. The transition table lives in game-rules.md §2 only.
- `MatchEngine` emits `GameEvent`s after each command settles: `CardPlayed, TrickClean, Thulla, TookFromLeft, DrewFromWaste, DrewFromNeighbor, Escaped, TurnChanged, MatchEnded`. Rejections are returned as `MoveError`, not raised.
- The UI queues events and replays them as animations. It never sends a command from inside a listener.
- Input gate: gesture handlers do nothing until the event queue has been replayed and it is the local player's turn. Losing focus hides shared-phone hands at once; the animation coroutine stops when the screen is disposed (leave, restart, result) (research §4 case 8 lifecycle races).
- Take-from-left is an action window inside AwaitingInput awaiting-lead phase — no extra state added here either.

## 4. Persistence & Settings
- `FileSaveStore` writes one versioned `key=value` file with a checksum, replaced atomically, keeping the previous good save as `.bak`. Damaged save ⇒ backup, then defaults, with one WARN. Plain text rather than JSON so IL2CPP stripping cannot break it.
- Scores: `PlayerProfile` holds one `ScoreCard` per `ScoreMode` (Offline, Online). Solo matches record to Offline; Family matches are not recorded; nothing records to Online yet. Offline keys have no prefix, so older saves load unchanged; other modes use `<mode>.` (`online.points`). A new mode needs only a new `ScoreMode` value. `ScoreScreen` shows the mode it is given.
- When online play is added, the server must own its score and any coins. The `online.*` values are then only a copy for display: anyone can edit a file on their phone.
- Unfinished match (`SavedMatch`, `match.*` keys): the dealt hands, the moves in order and the numbers used by last-chance draws. `GameSession.TryResume` replays them through `MatchEngine`, which rebuilds bot memory too and refuses anything illegal. A recorded draw cannot be re-rolled by closing the app.
- Saved after every move, not only on pause: Android can end the app without a callback (artifacts/research/save-resume-research.md). Match and score share one file, so finishing a match clears it and counts it in the same write.
- Settings validated against the variants matrix before applying: unknown enum values fall back to defaults with WARN; combinations that would break invariants rejected at validation time, not mid-match.

## 5. Layout and input
- **Scale:** `App.ScaleFor` uses real dp, guarantees at least 360x640dp, and enlarges on tablets. Portrait only. All content stays inside `Screen.safeArea`.
- **Seats:** `SeatLayout` places seats clockwise on the oval with the viewer at the bottom, and trick cards at fixed spots that clear every seat. On short tables the viewer's own seat is hidden.
- **Hand:** `HandLayout` gives every card a strip at least 48dp wide, in one row or two scrolling rows.
- **Take from left:** long-press on the left active neighbour, or the visible button. Both open a confirmation.
- **Shared phone:** hands are hidden as soon as the app loses focus, and `FLAG_SECURE` keeps them out of screenshots and recent apps.

## 6. Platforms
Android is the release target. The code has no Android-only dependencies outside `HapticPlayer` and `App.SetSecure`; iOS has not been built or tested.

## 7. Testability Hooks
- `Bhabhi.Core` compiled as netstandard/net library target → runs under desktop dotnet CLI without Unity Editor for fast rules tests + Monte-Carlo invariant sweeps across variants matrix × N∈{4,5,6}; ≥10k match smoke per build.
- Deterministic seeded RNG injection makes any failing sim reproducible from a single seed value logged alongside corr-id context.