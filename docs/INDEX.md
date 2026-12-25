# Bhabhi Taash Docs Index (BHABI)

One purpose per file; read in the given order before touching code or docs. Keep this index <60 lines and update it whenever a doc lands or moves.

## Read Order For Agents
1. `research.md` — why these rules exist + variant landscape (sources cited)
2. `game-rules.md` — normative rule spec (FSM, moves, take-from-left, points, toggles, invariants I1–I10)
3. `architecture.md` — Unity clean architecture: asmdefs, data flow & corr-id propagation, seat geometry contracts, persistence/haptics platform notes
4. `logging.md` — exact log line grammar, levels, rollover policy on restart/concede
5. `../DESIGN.md`, `ui-spec.md` — before any UI work

## Files
| File | Status | Purpose (one line) |
|:--|:--|:--|
| [research.md](research.md) | exists | Canonical Bhabhi/Thulla rules research, regional variants, UX baseline sources (§§1–4). Source of truth for rules content. |
| [game-rules.md](game-rules.md) | exists ✅ current | Deterministic rule spec extracted from research.md §1–§2: state machine, valid moves/tricks, special mechanics, scoring (+N down to +1 for the loser), settings matrix, headless invariants; open item Q4 flagged. |
| [architecture.md](architecture.md) | exists ✅ current | Layered asmdef design (Core pure-C#, UI MonoBehaviours), FSM wiring ownership, correlation-id frontend→backend chain, safe-area/seat-ring/long-press contracts, FileSaveStore fallback, Android haptics. |
| [logging.md](logging.md) | exists ✅ current | Log line format `[date] [time IST ms] [LEVEL] [corr-id] [user-id] [File.cs:line] msg`, level meanings, rollover triggers, Hinglish examples, grep hooks. Matches global project logging standard. |
| [DESIGN.md](../DESIGN.md) | exists | Design tokens, themes, components and accessibility rules. |
| [ui-spec.md](ui-spec.md) | exists | Per-screen layout, states and copy, with Stitch screen IDs and known design faults. |
| [privacy-policy.md](privacy-policy.md) | exists | Public privacy policy for the Play listing. The app shows a short version (`v1`-`v4` in `Strings.cs`); change both together. |
| [release.md](release.md) | exists | Making a signed release with GitHub Actions: steps, version numbers, secrets, failures. |
| [play-store-listing.md](play-store-listing.md) | exists | Final Play Store title, descriptions and keywords. |

## Rule-of-thumb updates
- Code changes touching rules ⇒ same ticket edits `game-rules.md` first if semantics changed there deliberately (research stays canonical). Doc must stay synced with code in the same PR/ticket. Every agent approves its touched docs before merge.