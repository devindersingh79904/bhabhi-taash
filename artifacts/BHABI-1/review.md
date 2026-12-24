# Review and test record: BHABI-3 to BHABI-15

Date: 2026-12-23. Build: Unity 6000.7.1f1.

## Strict review
| Round | Scope | Verdict |
|:--|:--|:--|
| 1 | Engine, bots | FAIL: 6 major, 5 minor, all fixed |
| 2 | Profile, persistence, docs | FAIL: 4 major, 6 minor, all fixed |
| 3 | Session, UI, tests | FAIL: 4 major, 9 minor, all fixed |
| 4 | Fixes and new code | **PASS**: 3 minor, fixed afterwards and covered by the test run below |
| 5 | Independent audit of 97 ticket criteria | 26 partial or missing; those not needing Android or a store account were then fixed |
| 6 | Audit fixes | FAIL: 2 major, 7 minor, all fixed |
| 7 | Fixes from round 6 | FAIL: 1 major, 1 minor, both fixed |
| 8 | Fixes from round 7 | **PASS**: no open findings |

## Tests
| Suite | Result |
|:--|:--|
| Core unit tests | 149 / 149 |
| Simulations (12,000 bot matches, 4 to 6 players, and bot strength comparisons) | 5 / 5 |
| Unity edit mode | 14 / 14 |
| Unity play mode (full matches at 360x640 and 390x844, 3 languages) | 32 / 32, plus 2 on-demand store screenshot runs |

Run core tests: `dotnet test Bhabhi.DotNet.sln`. Run Unity tests: Window > General > Test Runner, with no other editor open on the project.

## Android test, 2026-12-24
Release-type APK (IL2CPP, ARM64, debug-signed) on an emulator with Android 17, 1280x2856. Suites on the same code: core 160 / 160, edit mode 14 / 14, play mode 43 / 43, plus the 2 store screenshot runs.

| Check | Result |
|:--|:--|
| Fresh install, intro, every page, Back from every page and from home | Pass |
| Full solo matches; 6 players; illegal card refused; points 4-3-2-1 | Pass |
| Language and theme change during a match; settings and name kept after an update | Pass |
| Name typed in Settings is the solo seat name; opponents get new random names | Pass |
| Keyboard never covers a name box; Back closes it first | Pass |
| Leave and return in the middle of a move | Pass |
| Family match: screenshots and the recent-apps picture are black | Pass |
| 20 fast give-ups in a row | Pass: exactly 20 counted |
| Memory and frame time during a match | 460 to 468 MB, about 60 frames per second |
| Permissions, target API 36, 16 KB alignment | Pass: vibration only, no internet |

Found and fixed: menus and pop-ups stayed green in the Classic and Midnight themes; "1 cards" beside a seat.

## Real phone test, 2026-12-24
Samsung Galaxy S24 Ultra, Android 17, 1080x2340. Suites on the same code: core 187 / 187 (with the simulations), edit mode 15 / 15, play mode 53 / 53, plus the 2 store screenshot runs.

| Check | Result |
|:--|:--|
| Update over an older version | Pass: name, score and the unfinished match kept |
| App closed in the middle of a match, then Play | Pass: Resume brings back the same cards, trick and turn |
| Finishing a resumed match; New game instead of Resume | Pass: each counted exactly once |
| Home keeps the match; Family match resumes behind the privacy shield | Pass; the match is black in screenshots |
| Winning %, current streak, longest winning and losing streak | Pass: 1 win in 6 games shows 16.7%, streaks 1 / 1 / 2, kept after closing |
| Vibration | Pass: every request finished; off stops it, on gives a sample at once; your turn is 40 ms, a card 15 ms, a thulla 60 ms. The strength is a matter of taste for the owner |
| Sound output | Pass: recorded sounds, 48 kHz, no interruption during a match. How it sounds is for the owner to judge |
| Frame time and memory during a match | 16.6 ms typical, 17.0 ms worst, 372 MB |
| Privacy policy page, themes, languages, keyboard, Back | Pass |

## Small offline phone and store bundle, 2026-12-24
Emulator, Android 17, 720x1600 (360 dp wide), 4 GB, no network at all.

| Check | Result |
|:--|:--|
| No network: start, save, resume and give up matches (not played to the end here) | Pass; the app has no internet permission |
| Android backup, full uninstall, reinstall | Pass: score, streaks and unfinished match identical |
| Memory pressure while in the background | Pass: match still there, 439 MB |
| App bundle (AAB) signed with a throwaway key: validated, installed, played | Pass: target API 36, ARM64, 16 KB alignment, vibration permission only |

## Not verified
- A real low-end phone. The emulator had a small screen, but not a slow processor.
- The final signed bundle: it needs the owner's upload key. The privacy policy still needs a public web address.

## Deliberate differences from ticket text
`docs/game-rules.md` (from BHABI-2) wins over later tickets:
- BHABI-6: six players get 9-9-9-9-8-8, not 8-8-8-8-10-10.
- BHABI-8: take-from-left transfers all cards, not one random card.
