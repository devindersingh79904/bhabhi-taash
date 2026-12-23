# Bhabhi Logging Standard (BHABI-4)

Single source of truth for every line emitted by any layer (UI/Core/Persistence/Audio/Haptics/sims). Format is fixed verbatim:

```
[yyyy-MM-dd] [HH:mm:ss.SSS IST] [LEVEL] [correlation-id] [user-id] [File.cs:line] message
```

## Field Spec
| Field | Rule |
|:--|:--|
| date/time | Millisecond precision, zero-padded; timezone explicitly **IST (+05:30)** regardless of device tz — never trust device zone labels in messages. |
| LEVEL | One of `DEBUG INFO WARN ERROR FATAL` (§Levels below), uppercase literal token. |
| correlation-id | 8-char lowercase hex GUID fragment, generated once per match lifecycle at match setup by the UI layer (`MatchSetupController`); identical id stamped on **every** log line for that match across all layers incl. future backend boundary (propagation chain documented in architecture.md §2). Missing value = literal `[-]`. |
| user-id | Anonymized install/profile hash; pre-profile/login state emits `[-]`, never empty brackets. No PII beyond this hash anywhere. |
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
- Within one process run lines append monotonically by timestamp; no rotation mid-match — rollover happens strictly at those four boundaries above. Persist last N lines per finished match keyed by retired corr-id for post-mortem review (headless sims log full traces under their seed context).

## Example Lines (Hinglish where useful)
```
[2026-12-23] [19:04:11.207 IST] [INFO]  [a1b2c3d4] [u-7f3e]   [MatchSetup.cs:88] Deal done P=6 counts=[9 9 9 9 8 8] total=52
[2026-12-23] [19:04:12.015 IST] [WARN]  [a1b2c3d4] [u-7f3e]   [MoveValidator.cs:31] Galat card reject hua: spades follow karo zaroori hai
[2026-12-23] [19:04:13.442 IST] [INFO]  [a1b2c3d4] [-]         [ThullaResolver.cs:57] Thulla! Seat2 void off-suit → trick ruk gaya, pickup=A♥ holder Seat0 lead next
[2026-12-23] [19:05:02.901 IST] [WARN]  [f0e9d8c7] [-]         [JsonLocalSave.cs:22] Save corrupt tha -> default profile restore kiya (fallback path OK)
[2026-12-23] [19:06:31.118 IST] [INFO]  [f0e9d8c7] [u-7f3e]   [Scorekeeper.cs:40] SAFE#1=P1(+3) SAFE#2=P2(+2) SAFE#3=B-P3(+1) Bhabhi=-3 label=configurable-check=off
[2026-12-23] [19:07:55.604 IST] [ERROR] [f0e9d8c7] [u-7f3e]    [PersistWriteGate.cs:19] Profile write failed retrying once (disk IO), data intact local cache se
```

## QA Grep Hooks
Line pattern for tooling/tests: `^\[(\d{4}-\d{2}-\d{2})\] \[(\d{2}:\d{2}:\d{2}\.\d{3}) IST\] \[(DEBUG|INFO|WARN|ERROR|FATAL)\] \[([a-f0-9-]{1,8}|\[-)\] …` — missing fields must match `\[\-\]` exactly so validation regexes treat them uniformly.