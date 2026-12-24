# Score statistics, privacy page and offline data (2026-12-24)

Question: does the Score page keep winning and losing streaks and a winning percentage at least as well as the reference app, with and without internet?

| Reference shows | Bhabhi before | Now |
|:--|:--|:--|
| Wins 0 / 0 (0.0%) | Two tiles, whole percent | `Wins / games` and `Winning %` with one decimal |
| Most consecutive wins | Yes | `Longest winning streak` |
| Most consecutive losses | **Missing** | `Longest losing streak` |
| Current streak | Wins only | Winning or losing, and the label says which |
| Reset | Yes, asks first | Same |
| Solo / Online tabs | Solo only | Solo only; there is no online mode |
| Not shown | Points, times Bhabhi, conceded | Kept |

## Decisions
- **A win is a safe finish.** Only one player loses in Bhabhi. First place still matters because it earns the most points. World of Card Games makes the same split between "absolute" and "relative" results [1].
- **Giving up is a loss** and continues a losing streak, as in [1]. Closing the app is not giving up: the match is offered again.
- **Longest winning and longest losing streaks** are both standard in established card software [2].
- **Family matches are not counted.** Several people share the phone, so they would distort one person's percentage. The page says so.
- An older save without losing streaks starts them at 0 and keeps everything else.

## With and without internet
- The game has no internet permission, so every feature and statistic works offline and never waits for a connection.
- When the phone is online, Android's own Auto Backup can copy the save to the player's Google account and restore it on reinstall or on a new phone. It is on by default and covers the folder the save is in; the app needs no internet permission [3]. It runs about once a day when the phone is idle and on Wi-Fi, so the very last games may be missing after a restore.

## Privacy policy inside the app
Google asks for a privacy policy on the store page **and** in the app, even when no data is collected [4]. Settings now has a Privacy policy page, as text because the game is offline.

## Sources
1. https://worldofcardgames.com/blog/p/your-statistics
2. https://www.solsuite.com/features/statistics.htm
3. https://developer.android.com/identity/data/autobackup
4. https://support.google.com/googleplay/android-developer/answer/9859455?hl=en
