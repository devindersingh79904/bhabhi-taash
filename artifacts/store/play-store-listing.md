# Early listing notes - BHABI-15 (Bhabhi Taash)

> Replaced by [docs/play-store-listing.md](../../docs/play-store-listing.md). Kept for history; do not paste this text into Play Console.

Sources checked today:
- docs/research.md sec 3: edge-to-edge required on Android 15 API 35.
- docs/game-rules.md sec 5-6: exact rule terms used below.
- artifacts/design/new/home.png read live this session; visually
  confirms deep green felt background + gold pill CTA family.
Verify current minimum targetSdk at official sources before release:
- support.google.com/googleplay/android-developer (Play Policy Center).
- developer.android.com target-API-level requirements page.

## 1. Title / app name (max 30 chars)
- Final: Bhabhi Taash: Thulla Cards (26 chars).
- Optional hi-IN Devanagari title only if marketing approves.

## 2. Short description (limit 80 chars per locale field)
- Hinglish primary: Offline bhabhi card game for family & friends.
  No internet needed. (67 chars; verify count at entry.)
- Alt flavor for A/B later: Ghar baithe khelo Bhabhi-Thulla,
  bilkul offline aur free!
## 3. Full description (limit 4000 chars PER locale field)

### 3a. Hinglish variant (en-IN / hi-IN field)
Classic Bhabhi / Thulla card game - ab poora OFFLINE.
Bina internet, bina login, bina ads pressure.
Ek phone pe family/friends ke saath pass-and-play khelo,
ya smart bots ke against solo practice karo. Kaise khele:
- 4-6 players: you plus Easy/Medium/Hard AI fillers.
- Follow-suit rules like ghar mein khelein; void aane par
  turant THULLA - highest led-suit card ne pile uthaata hai.
- Trick 1 protected by default (Thulla Maaf ON setting).
- Last-card modes settings-driven: waste-draw default means
  winning with power can still draw you back in (optional
  neighbor-draw / free-escape toggles per research.md sec 2).
- Long-press left seat = Take from Left modal before any lead;
  guarded when exactly two active players remain.
- Jiska haath khaali ho gaya woh SAFE #N; jo reh gaya wahi
  Bhabhi label (ya configurable Pabho/Donkey title toggle).

Privacy-first by design: sab kuch offline. No accounts today.
Scores sirf device-local storage mein rehte hain aur uninstall
se clear ho jaate hain. Family Mode privacy shield turn beech
doosre ka hand turant mask karta hai; leak kabhi nahi hota.

Settings toggle inventory:
- player count, Thulla Maaf protection, strict As lead option,
- last-card mode choice (waste/neighbor/free),
- take-from-left on/off guard behavior,
- handedness ergonomics mirror center/right/left,
- loser label swap (Bhabhi/Pabho/Donkey) and sound/vibration.
Builtin Rules tab for first-timers - rules yahan hi likhe hain.
Free download this release; no hidden purchases shipped yet.
(Future IAP placeholder noted only in internal prep docs.)

### 3b. English variant (en-US field)
The classic Indian trick-taking card game Bhabhi / Thulla
(Getaway) - fully offline, no accounts, no ad interruptions.
Pass-and-play on one device for up to six humans, or solo vs AI:
- Up to 4-6 players total with bot fillers at Easy/Medium/Hard tiers.
- Authentic follow-suit enforcement with instant THULLA stop when a
  void player dumps off-suit mid-trick (immediate lock-in rule).
- Trick-1 protection "Thulla Maaf" ON by default per our variants table.
- "Cannot escape with power": last-card modes waste-draw (default),
  neighbor-draw or free-escape selectable in Settings.
- Long-press left seat triggers Take-from-Left before any lead,
  guarded when exactly two active players remain to avoid self-loss.
- Monotonic SAFE #N ranks; sole remaining holder gets the configurable
  loser title (Bhabhi/Pabho/Donkey toggle in settings).
- Privacy Shield masks hands between human turns automatically and skips
  for escaped seats and near end-of-match states per FSM contract.

Fully OFFLINE architecture declared both store questionnaires below:
zero data collection this release, zero tracking SDKs embedded,
vibration & SFX user-controllable independently via independent toggles.
See built-in Rules tab before first match if unfamiliar with thulla mechanics;
full rulebook plus all variant explanations live inside app screens already
mapped from artifacts/design/new under same design system tokens family.
Free casual play only today; real-money gambling absent entirely from scope.
If paid mode ever contemplated product must re-rate listings + privacy docs first

## 4. Keywords strategy (ASO)
Play has no public keyword field; ranking uses title text,
short/full description snippets + install conversions.
- Lead key phrases into first sentences above already done.
- Avoid hidden repeat stuffing inside markup or invisible chars;
risk manual action flag per policy center guidance noted earlier.
- Seed term families from competitor listings cited in research:
bhabhi card game variants spelling family words thula/toddu/getaway,
plus "offline multiplayer" phrasing used regionally successfully.
Run Custom Store Listing experiment post-launch once traffic allows
instead renaming live metadata mid-flight unnecessarily reindex lag risk.
Cross-reference App Store comma-separated keywords field below same theme set.
Trademark caution per ticket AC only original felt/gold art system used here;
- Seed terms from research sources:
bhabhi card game variants spellings thula/toddu/getaway.
+ "offline multiplayer" phrasing used regionally.
No hidden repeat stuffing inside markup or invisible chars;
risk manual action flag per policy center guidance noted earlier.

## 5. Content rating questionnaire answers
- Ads: NO present this release.
- Seed terms from competitor research sources include bhabhi card game variant spellings (thula/toddu/getaway family) plus "offline multiplayer" phrasing used regionally successfully per docs/research.md citation list maintained externally.
- No hidden repeat stuffing inside markup; avoid manual action flag risk per policy center guidance noted earlier.
