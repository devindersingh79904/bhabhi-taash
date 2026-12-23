# Docs Index (BHABI)

One purpose per file; read in the given order before touching code or docs. Keep this index <60 lines and update it whenever a doc lands or moves.

## Read Order For Agents
1. `research.md` — why these rules exist + variant landscape (sources cited)
2. `game-rules.md` — normative rule spec (FSM, moves, take-from-left, points, toggles, invariants I1–I10)
3. `architecture.md` — Unity clean architecture: asmdefs, data flow & corr-id propagation, seat geometry contracts, persistence/haptics platform notes
4. `logging.md` — exact log line grammar, levels, rollover policy on restart/concede
5. When they land: `DESIGN.md`, `ui-spec.md` below

## Files
| File | Status | Purpose (one line) |
|:--|:--|:--|
| [research.md](research.md) | exists | Canonical Bhabhi/Thulla rules research, regional variants, UX baseline sources (§§1–4). Source of truth for rules content. |
| [game-rules.md](game-rules.md) | exists ✅ current | Deterministic rule spec extracted from research.md §1–§2: state machine, valid moves/tricks, special mechanics, scoring (+3/+2/+1, −3), settings matrix, headless invariants; open items Q2–Q4 flagged. |
| [architecture.md](architecture.md) | exists ✅ current | Layered asmdef design (Core pure-C#, UI MonoBehaviours), FSM wiring ownership, correlation-id frontend→backend chain, safe-area/seat-ring/long-press contracts, JsonLocalSave fallback, Android+iOS haptic bridges. |
| [logging.md](logging.md) | exists ✅ current | Log line format `[date] [time IST ms] [LEVEL] [corr-id] [user-id] [File.cs:line] msg`, level meanings, rollover triggers, Hinglish examples, grep hooks. Matches global project logging standard. |
| DESIGN.md | **pending** | Owned by ui-stitch-design stage when run; visual identity + screens not yet specced as a doc. Reference images currently live at artifacts/design/current/*.png only. |
| docs/ui-spec.md | **pending** | Will carry layout/thumbnail specs once UI design stage produces them; until then rely on game-rules/architecture UI constraint mentions cross-referenced to research §3. |

## Rule-of-thumb updates
- Code changes touching rules ⇒ same ticket edits `game-rules.md` first if semantics changed there deliberately (research stays canonical). Doc must stay synced with code in the same PR/ticket. Every agent approves its touched docs before merge.