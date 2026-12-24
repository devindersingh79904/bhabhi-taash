# Bhabhi Taash Logging Standard (BHABI-4)

Single source of truth for every line emitted by any layer (UI/Core/Persistence/Audio/Haptics/sims). Format is fixed verbatim:

```
[yyyy-MM-dd] [HH:mm:ss.SSS IST] [LEVEL] [correlation-id] [user-id] [File.cs:line] message
```

## Field Spec
| Field | Rule |
|:--|:--|
| date/time | Millisecond precision, zero-padded; timezone explicitly **IST (+05:30)** regardless of device tz — never trust device zone labels in messages. |
| LEVEL | One of `DEBUG INFO WARN ERROR FATAL` (§Levels below), uppercase literal token. |
| correlation-id | 8-char lowercase hex GUID fragment, generated once per match lifecycle at match setup by the UI layer (`App.StartRound`); identical id stamped on **every** log line for that match across all layers incl. future backend boundary (propagation chain documented in architecture.md §2). Missing value = literal `[-]`. |
| user-id | Always `[-]`: the app has no accounts and, by privacy policy, creates no install identifier. |
| file:line | Caller site `[File.cs:line]`; Unity Console lacks native file/line ⇒ use the shared Log facade wrapper capturing caller info; hand-written constant only if tooling fails. |
| missing values | Emit literal `[-]`; bracket pairs are NEVER omitted or left blank. Single-line messages ≤240 chars; stack traces appended under an ERROR/FATAL header line. |

## Levels
| Level | Meaning | Examples in game flow |
|:--|:--|:--|
| DEBUG | Engine-trace noise, dev builds only (per-card deltas) | suit-group recompute after pickup |
| INFO | Normal lifecycle & results: deal complete, trick resolved, thulla stop, escape assigned, save persisted, concede received | SAFE order lines, match end scorecard |
| WARN | Degraded-but-recovered paths: illegal input rejected with toast feedback ("Must follow spades"), corrupt-save fallback restore, take-from-left 2-player guard warning, settings validation downgrades | never implies data loss to user |
| ERROR | Operation failed mid-flow but process alive: animation cancelled unexpectedly, persistence write failure retry path taken | pair with correlation-id always |
| FATAL | Invariant breach / abort boundary written before exit: I1 conservation violated, sim cycle-cap >500 trips | triggers crash-dump capture hook later |

## Rollover Policy (restart/concede/etc.)
- A fresh correlation id is minted at **every new match setup**; the old id dies when its match ends via `GameOver`, Concede, Restart-to-menu or Return-to-Lobby. Ids are never reused; ids never span two matches.
- Within one process run lines append monotonically by timestamp; no rotation mid-match — rollover happens strictly at those four boundaries above. Lines go to the device log only; the app stores none.

## Example Lines
```
[2026-12-23] [19:04:11.207 IST] [INFO] [a1b2c3d4] [-] [Dealer.cs:127] deal done P=6 counts=[9 9 9 9 8 8] total=52 A-spades-leader=A(S)@seat+2
[2026-12-23] [19:05:02.901 IST] [WARN] [-] [-] [FileSaveStore.cs:32] save damaged or missing, restored from backup
```

## QA Grep Hook
`^\[\d{4}-\d{2}-\d{2}\] \[\d{2}:\d{2}:\d{2}\.\d{3} IST\] \[(DEBUG|INFO|WARN|ERROR|FATAL)\] \[([0-9a-f]{8}|-)\] \[-\] \[[^\]:]+:\d+\] .+`
