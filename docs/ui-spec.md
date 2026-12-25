# UI Spec

Tokens: [DESIGN.md](../DESIGN.md). Rules: [game-rules.md](game-rules.md). Reference size 390x884dp portrait; must also work at 360x640dp, in landscape from 720x344dp, and on tablets. Smaller screens are scaled down to fit.
Images are in `artifacts/design/new/`. IDs are screens in Stitch project `1059993572687175109`.

| Screen | Image | Stitch ID |
|:--|:--|:--|
| Home | `home.png` | `25d2be14c65d47f6a188fd832d28f2c5` |
| Solo setup | `setup.png` | `78fb61a3715843549835f9bdf10860f9` |
| Family setup | `family-setup.png` | `5e484f3a65214254992068357acc6d94` |
| Game table | `game.png` | `1f4018ccb0b04315afb956934d562e3b` |
| Game table with faces, bubble and Hint | `table-faces.png` | `236fdee7dc384c2182feb256dad096b7` |
| Game table, landscape | `game-landscape.png` | `d95cbda783b54823953483017740898b` |
| Game table, 21 cards | `game-table-24.png` | `14c47d178179462598cc99f397441de8` |
| Update available | `update-dialog.png` | `4c577c6ce3064700873151ed694e2976` |
| Pause menu | `pause-menu.png` | `9907854df72b471eb3bbdf5e9e30e5af` |
| Exit question | `exit-confirm.png` | `e1ab8f9942e54c7c9d624d34ebbaf552` |
| Take from left | `game-take-from-left-modal.png` | `9df372ca3309483eadbd497a33f07812` |
| Game table, five players | `game-5-players.png` | `96b9d7d7961f4e2a94e94665dbf0e4bb` |
| Game table, six players | `game-6-players.png` | `d70fc8fbc5e94e7ab72e82afecd7a840` |
| Privacy shield | `privacy-shield.png` | `ec721a79fddc4bb0b6af2b3d57a46372` |
| Result | `result.png` | `00334e9707d94fba94fa6764771ebdad` |
| Score / profile | `score.png` | `c021b186a5894640acf795f12c190ec5` |
| Settings | `settings.png` | `b8238459aa7b4ea1b390e0d561af5e83` |
| Resume game | `resume.png` | `93b7593c9de3490f9a0c0cea63df0f30` |
| Privacy policy | `privacy-policy.png` | `a377cffea757451cad0dae1707146ba2` |
| Rules | `rules.png` | `a6df7220b930400e80847af4bca5c078` |

## Home
Title, profile card (name, winning percentage, points), Play Solo, Family / Friends, then Rules, Score, Settings.

## Setup
- Solo: 4/5/6 players, Easy/Medium/Hard, Start. It never asks for names; each new match picks random opponent names (`PlayerNames.PickRandom`).
- Family: 4/5/6 seats. **Each seat has a name field and a Human / Easy / Medium / Hard choice**. At least 2 humans. Blank and duplicate names are resolved by `PlayerNames.Resolve`. "Random names" fills every seat.
- While the on-screen keyboard is open, the page ends above it and the field being typed in scrolls into view. Back closes the keyboard first, then the page.

## Game table
- Seats sit on the oval, clockwise, local player at the bottom. The left neighbour is the next active seat clockwise.
- The trick fans out around the centre and must not cover a seat or name. The waste pile sits in the top-right corner of the table area, outside the oval.
- Hand sorted ♠ ♥ ♦ ♣, high to low. `HandLayout` uses as few overlapping rows as keep a 48dp strip for every card, and as many rows as the page has room for. Only a hand too big even for that scrolls sideways, with suit-jump chips above it.
- Four ways to play a card, all leading to the same move: tap then tap again, tap then Play, drag the card up or onto the table, or, in portrait, slide along the hand (each card under the finger rises) and pull up. Pulling 60dp is enough; the card gets a gold edge when letting go will play it. A card let go too early goes back. A card that is not allowed goes back and the hint line says why. Input is locked while events animate.
- "Play with one tap" (off by default) plays on the first tap. "Auto-play the only card" (off by default) plays for the player after 0.7 s when there is exactly one move; never when taking from the left is possible.
- Hint, beside Play, selects the card the hard bot would play from this hand. It never plays it.
- Once every human is safe the game asks once "You're safe! See the result now?": See result / Keep watching. While watching, End game replaces Hint and Play. Ending lets the bots finish at once by the normal rules; it counts as a safe finish, never as conceded.
- End game also shows, beside Play, when the last human faces one bot, holds a single card that cannot win the trick (a two before the bot leads, or a card that loses to the one on the table) and so is sure to get out. The bot says "I can't win!". Leaving through the menu then costs nothing either. The same button shows when the player can no longer win: one bot is left whose single card gets it out against every card the player may lead. The hint line says so, and ending counts as a normal loss, not as conceded.
- When the table is too short for a full oval, the local player's own seat is hidden to keep the trick clear of the seats, and the top bar shows their name and card count instead.
- Hint line above the hand: "Follow ♠", or "Void: any card is a thulla".
- Before leading, the left neighbour carries a small gold take icon (28dp circle, 48dp target). Tapping it, or holding that seat, opens the take-from-left dialog. Releasing early or dragging off cancels. An ineligible press shows the reason.
- Play is grey with an outline until a card is selected, then gold.
- A safe player's avatar and name fade; the gold "SAFE #N" label stays readable.
- While no card is on the table, its centre shows the last trick, small and dimmed. Tapping it, or the waste count at any time, opens "Last trick": each card with its player and what happened to the cards. A resumed match has none until its next trick ends.
- Banners: Thulla, SAFE #N. Bots react with their face and a short bubble ("Ha ha!", "Oh no!", "So many!", "I'm out!"), chosen from public events only.

## Pause menu
- Menu stops the match at once: bots, animations and the match clock. Buttons, top to bottom: Continue (gold), Rules, Settings, Restart, Home.
- Continue resumes the exact state, including a card that was selected and an animation that was half done.
- Rules and Settings open as full pages over the menu. Back returns to the menu, still paused.
- Home asks "Exit this game?": **Continue game** (gold) goes straight back to the cards, **Exit** (red) concedes once and goes Home. Back cancels and returns to the menu.
- Restart asks "Restart the game?" and counts as conceded. Cancel returns to the menu.
- A question ignores taps for its first 0.3 s, so a double tap cannot answer it unread. Only one question can be open.
- Once the solo player is safe the question says nothing is lost, and the win counts.
- Closing the app is not leaving: the match stays saved (see Resume).

## Sound
Shuffle once, then a slide per dealing round. A played card slides and then lands. Cards being swept or picked up are gathered. Chimes mark your turn, a thulla, a safe finish and a loss. All follow the sound switch.

Vibration: a short tick for a card, a stronger one for your turn, a thud for a thulla, taking from the left and the end of a match. Switching sound or vibration on gives a sample at once. Both switches are in Settings and in the in-game menu.

## Back button and gesture
Back closes only the top layer, and works the same for the button and the gesture:
question or full page -> pause menu -> match. In a match, Back opens the pause menu. Every menu page goes Home, except the privacy policy, which goes to Settings. On Home it asks "Exit Bhabhi Taash?": Stay (gold) or Exit (red). Back never answers a question with yes.

## System bars
The status bar and navigation bar stay visible and transparent; the page background runs behind them. Every control and card stays inside `Screen.safeArea`, which counts visible bars only: this is why the game is not full screen. Pop-ups dim the whole screen, bars included. `App.FitScreen` recalculates when the safe area changes, for example when the navigation mode is switched. `ManifestChanges` stops Android from closing the app on that switch.

## Rotation
Every screen works in portrait and landscape and follows the phone's rotation lock. Android turns the screen (`RotatingActivity`), because Unity's own auto-rotation ignores the sensor in 6000.7. Rotating only changes styles (`wide` on the root element), never the screen object, so cards, turn, score, clock, selected card, pause and any open page or question stay as they were. Android takes the focus away while it turns the screen: the app must keep drawing without focus (`runInBackground`), or both wait for each other and the app freezes. Without focus the match stands still.
- Game table: table on the left half at full height; menu, turn, hint, buttons and hand on the right half.
- Home, first-launch pages and Result: picture or outcome on the left, buttons or places on the right.
- Setup: options scroll on the left, Start stays on the right. While typing, only the options show above the keyboard.
- Questions put their two buttons side by side; the pause menu has Continue on its own row and the other four in pairs.

## Updates
Google Play is asked at launch and each time the app comes back. Questions appear on Home only, never during a match. The release's in-app update priority decides:
- **0-1:** nothing.
- **2-3, offer:** Update now / Later. Update now downloads in the background, then Home asks once per launch to restart. Later (or Back) is respected for 7 days, or until a newer version comes out.
- **4-5, required:** Update now only. Back leaves the app.
- **Offline, or any Play error:** nothing is shown; the next launch tries again.
- **What's new:** Google Play does not tell the app the notes of a newer version, and the game has no internet access to fetch them. The notes are therefore shown once after updating (`news1`-`news4` in `Strings.cs`; rewrite them for each release). Google Play shows its own notes in the store.

## Resume
- The match is saved after the deal and after every move, so closing the app in any way loses nothing.
- Play Solo or Family with an unfinished match opens "Resume your game?" with the trick number: Resume continues at once without dealing again; New game opens the setup page. Back closes the question.
- The saved match is given up only when a new one actually starts. In solo that counts as conceded, and the question says so.
- There is one saved match. A family match resumes behind the privacy shield.

## Privacy shield
Shown between two different human players, including the last handover; once the last human has the phone it is not shown again. Leaving the app hides a visible hand at once; the shield then shows before the next human can see cards. It shows the next player's name, the current trick and the waste count, and never a hand.

## Result
Outcome banner, everyone in finish order with points (never 0 or less, game-rules.md §5), the Bhabhi row in red, trick count, duration. Play Again (next dealer), Restart (same dealer), Home.

## Score / profile
Name, avatar, then tiles in this order: winning % (one decimal when needed), wins / games, points, current streak (the label says winning or losing), longest winning streak, longest losing streak, times Bhabhi, conceded. A note says that a safe finish is a win and only solo games count. Reset with confirmation. The page shows the offline score; an Online tab comes with online play, not before.

## Settings
Name and avatar colour at the top (same as on Score; the name is your seat in solo). Language (Hinglish, English, हिन्दी), table theme, sound, vibration, show legal cards, trick 1 protected, strict A♠ lead, take from left, loser label (Bhabhi, Pabho, Donkey), four-colour deck, last-card rule (Waste draw / Neighbour draw / Free escape: three choices, not the toggle in the image), handedness (Play button side), reduce motion, speed 1x/2x, play with one tap, auto-play the only card. Changes apply at once and are saved. Rule changes apply from the next match. The last button opens the privacy policy (not in the in-game menu).

## Privacy policy
Four text panels. Same content as `docs/privacy-policy.md`; change both together.

## Known faults in the images (do not copy)
- `table-faces.png`: tilted table cards, light bulb icon instead of the word Hint, brown page background.
- `game.png`: hand unsorted, trick covers a seat, hint hidden behind a card.
