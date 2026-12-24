# Play Store submission (BHABI-15)

## Main listing
**App name** (max 30): Bhabhi: Thulla Card Game

**Short description** (max 80): Offline Bhabhi / Thulla. Play smart bots or pass one phone around the family.

**Full description** (max 4000):

Bhabhi (also called Thulla or Getaway) is the card game every family argues about. Empty your hand before everyone else. The last player holding cards is the Bhabhi!

PLAY YOUR WAY
• Solo against 3 to 5 bots: Easy, Medium or Hard
• Family and friends: 4 to 6 seats on one phone, any mix of people and bots
• A privacy screen hides every hand while you pass the phone

THE RULES YOU KNOW
• The Ace of Spades opens the first trick
• Follow suit if you can. If you can't, give a thulla!
• Take all the cards from the player on your left before you lead
• You can't escape by winning with your last card
• House rules in Settings: first-trick thulla, strict Ace lead, last-card rule, take from left

KEEP YOUR GAME AND YOUR RECORD
• Close the app at any time and resume the same match later
• Winning percentage, current streak, and longest winning and losing streaks

EASY TO USE
• Hinglish, English and हिन्दी
• Playable cards are highlighted, with a hint on every turn
• Four-colour deck and reduced motion options
• Three table themes, 1x and 2x speed

NO CATCH
• Fully offline, with no account
• No ads and no purchases
• No betting, coins or real money
• Your scores are saved on your phone and never sent to us

**Category:** Card. **Tags:** Card, Offline, Casual.

## Graphics
| Item | File |
|:--|:--|
| Icon 512x512 | `Assets/Bhabhi/Icons/Icon.png` |
| Feature graphic 1024x500 | `feature-graphic.png` |
| Phone screenshots 1080x1920 | `screenshots/store-phone-*.png` |
| Tablet screenshots 1600x2560 | `screenshots/store-tablet-*.png` |

Regenerate screenshots with the play-mode test `StoreScreenshots`.

## Content rating answers
Category: Game. Violence, fear, sexual content, language, drugs: No. Gambling, simulated gambling or real-money play: **No** (no stakes, chips or coins). User interaction, location sharing, digital purchases: No.

## Data safety answers
Collects or shares user data: **No**. Name, scores and settings are stored only on the device. There is no network code, analytics or ad SDK. Before submitting, confirm in the release manifest that the INTERNET permission is absent.

## Privacy policy
Address for Play Console: https://devindersingh79904.github.io/bhabhi-privacy/ (public repository `bhabhi-privacy`, only this page). Source text: `docs/privacy-policy.md`; page: `artifacts/store/privacy-policy.html`. After a change, update both and the public copy. The app also shows a short version (Settings > Privacy policy).

## Release checks
- [x] Android Build Support installed; `Bhabhi > Build Android App Bundle` succeeds
- [ ] Signed with the owner's upload key kept outside git (tested with a throwaway key only)
- [x] Privacy policy at a public web address
- [x] App name: the owner chose to keep "Bhabhi" for now (24 December 2026; see `artifacts/research/app-name-research.md`)
- [x] Target API 36, ARM64, native libraries aligned for 16 KB pages
- [x] Merged manifest has VIBRATE and not INTERNET
- [x] Smoke test on a phone: play, vibration, back button, pause and resume, recent-apps view hidden in family mode
