# Review and test record: BHABI-3 to BHABI-15

Date: 2026-12-23. Build: Unity 6000.7.1f1.

## Strict review
| Round | Scope | Verdict |
|:--|:--|:--|
| 1 | Engine, bots | FAIL: 6 major, 5 minor, all fixed |
| 2 | Profile, persistence, docs | FAIL: 4 major, 6 minor, all fixed |
| 3 | Session, UI, tests | FAIL: 4 major, 9 minor, all fixed |
| 4 | Fixes and new code | **PASS**: 3 minor, fixed afterwards and covered by the test run below |

## Tests
| Suite | Result |
|:--|:--|
| Core unit tests | 146 / 146 |
| Simulations (12,000 bot matches, 4 to 6 players) | 4 / 4 |
| Unity edit mode | 14 / 14 |
| Unity play mode (full matches at 360x640 and 390x844, 3 languages) | 23 / 23, plus 2 on-demand store screenshot runs |

Run core tests: `dotnet test Bhabhi.DotNet.sln`. Run Unity tests: Window > General > Test Runner, with no other editor open on the project.

## Not verified
Nothing has been built for or run on Android: Android Build Support was not installed. This covers IL2CPP, vibration, FLAG_SECURE, the back button, real safe areas, performance, the merged manifest and 16 KB alignment.

## Deliberate differences from ticket text
`docs/game-rules.md` (from BHABI-2) wins over later tickets:
- BHABI-6: six players get 9-9-9-9-8-8, not 8-8-8-8-10-10.
- BHABI-8: take-from-left transfers all cards, not one random card.
