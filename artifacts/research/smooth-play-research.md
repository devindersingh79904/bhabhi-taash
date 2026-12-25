# Smooth play and missing features (BHABI-26 to BHABI-30)

Date: 2026-12-25. Question: what makes other Bhabhi apps feel smoother and easier than ours, and what do we lack?

## Reference videos (Zymbiotic Technologies "Bhabhi", iOS)
Used as a reference only; nothing is copied. Frames: about 60 a second.

| Seen in the videos | Ours before | Decision |
|:--|:--|:--|
| Sliding a finger along the hand lifts each card; pulling up carries it to the table | Tap to select, tap again or Play | Built: slide, drag, plus the old taps. BHABI-26 |
| The card glides about 0.5 s and shrinks to its table size | Jumped to table size, 0.24 s | Built: 0.3 s with a size change (NN/g: 200-500 ms). BHABI-26 |
| Dialogs and pages fade | Appeared at once | Built: 150 ms fade, off with Reduce motion. BHABI-26 |
| "You're out! End the game?" Yes / No, then an End Game button | Had to watch the bots, or use Menu > Home | Built. BHABI-27 |
| Speech bubbles ("I'm out!", "Muahaha!") and photo avatars | A small emoji and a letter | Built: drawn faces whose mouth changes, and bubbles. BHABI-28 |
| "Game Over ... Play again?" | Result page with Play Again, Restart, Home | Kept ours: it shows more and is one tap |
| Red felt, photo cards | Flat green oval | Built: wooden rim, lit felt, card back with a border. BHABI-28 |

## Other apps and what players ask for
- Rival Bhabhi apps list: offline play, bot levels, card and table themes, animation speed, sound and vibration switches, resume. We have all of these. They also list coins, daily rewards, ads and online chat, which we leave out on purpose (offline, no data, no ads).
- Board Game Arena players ask for auto-play of the only playable card, as an option, and for an early finish once the result is certain. Built as an opt-in switch (BHABI-29) and as "End game" (BHABI-27).
- Hearts apps offer single-tap play as an option because some players find two taps slow and others play the wrong card with one. Built as an opt-in switch (BHABI-26).
- A hint button is common in Hearts and Spades apps. Built: it uses the hard bot, which sees only the player's own hand and public cards (BHABI-29).

## Motion rules used
- 200-300 ms for most moves, up to 500 ms for a long path; ease out on arrival.
- Nothing may move with Reduce motion on.
- Frame rate: an even share of the display's rate (60 on 60 and 120 Hz, 90 on 90 Hz, 72 on 144 Hz). Unity's phone default is 30.

## Production release
Fastlane `supply` can promote a track, but its documentation does not say how the rollout percentage and the release status combine, or whether notes and update priority carry over. The workflow therefore calls the Google Play Developer API itself (edits > tracks), which is documented, and is tested against a fake server. Personal Play accounts created after 13 November 2023 need a closed test with 12 testers for 14 days before production.

## Not done, and why
- Online play, chat, coins, ads: outside this game's promise of offline play without data collection.
- Photo avatars: would need image files and permissions; drawn faces keep the app tiny.

## Sources
- https://apps.apple.com/ca/app/bhabhi/id350224198
- https://play.google.com/store/apps/details?id=com.kaal.bhabhi
- https://play.google.com/store/apps/details?id=com.eastudios.bhabhi&hl=en
- https://apps.apple.com/bh/app/bhabhi-offline/id1587650937
- https://thulaa.com/
- https://en.boardgamearena.com/bug?id=132141
- https://en.boardgamearena.com/bug?id=41674
- https://apps.apple.com/us/app/-/id1287005374
- https://nngroup.com/articles/animation-duration
- https://web.dev/articles/choosing-the-right-easing
- https://docs.unity3d.com/ScriptReference/Application-targetFrameRate.html
- https://docs.fastlane.tools/actions/supply/
- https://developers.google.com/android-publisher/tracks
- https://support.google.com/googleplay/android-developer/answer/14151465
- https://docs.github.com/en/actions/how-tos/deploy/configure-and-manage-deployments/manage-environments
