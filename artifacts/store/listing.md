# Play Store submission (BHABI-15)

## Main listing
**App name:** Bhabhi Taash: Thulla Cards. Title, descriptions and keywords: [docs/play-store-listing.md](../../docs/play-store-listing.md).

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
- [x] Android Build Support installed; `Bhabhi Taash > Build Android App Bundle` succeeds
- [ ] Signed with the owner's upload key kept outside git (tested with a throwaway key only)
- [x] Privacy policy at a public web address
- [ ] Public privacy page updated to the new name and package (`bhabhi-privacy` repository)
- [ ] Home screenshots (`store-phone-1-home.png`, `store-tablet-1-home.png`) retaken; they still show the old title
- [x] App name: the owner chose **Bhabhi Taash** (25 December 2026; see `artifacts/research/app-name-research.md`)
- [x] Target API 36, ARM64, native libraries aligned for 16 KB pages
- [x] Merged manifest has VIBRATE and not INTERNET
- [x] Smoke test on a phone: play, vibration, back button, pause and resume, recent-apps view hidden in family mode
