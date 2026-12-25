# Release

Two GitHub Actions, both started from the Actions page:
1. **Android release** (`android-release.yml`) builds a signed app bundle (`.aab`) and can send it to the internal test track.
2. **Play release** (`play-release.yml`) moves a tested version to closed testing (alpha), open testing (beta) or production. It never builds again, so players get exactly the tested bundle.

Rule tests also run on every push to `master` and every pull request (`tests.yml`).

## Make a release
1. Rewrite `news1`-`news4` in `Strings.cs` (shown in the game after updating) and `release-notes/whatsnew-en-US` and `whatsnew-hi-IN` (500 characters each at most). For a new version name, change `bundleVersion` in `ProjectSettings/ProjectSettings.asset`.
2. Do one of these. Each builds, signs and uploads to the internal test track without further steps:
   - **Push or merge to `master`.** Only changes in `Assets`, `Packages`, `ProjectSettings` or `release-notes` start a build.
   - **Tag:** push a tag such as `v1.2.0`. The tag is the version name.
   - **By hand:** Actions > Android release > Run workflow. Untick "Upload" to only build.
3. The run's summary page shows the highest version code found on Google Play, the new code, the version name and the track. The bundle can be downloaded there for 30 days.
4. Check it in Play Console > Test and release > Testing > Internal testing.

This workflow never releases to players and never sends anything for review.

## Release to players
1. Test the version from the internal track.
2. Actions > Play release > Run workflow on `master`. Choose `production`, `release` and a percentage, for example 10. The newest internal version is used unless you type a version code.
3. Approve the run (see Production approval).
4. Watch crashes and reviews in Play Console, then run it again with the same version code and a higher percentage, up to 100.

If something is wrong, run it with `halt`: nobody else gets the version. Players who have it keep it until a newer one is released. The first release on a track has no older version to fall back on, so use 100.

Release notes and update priority are taken over from the internal track. Google reviews every production release first, which can take days.

### Production approval
GitHub > Settings > Environments > New environment `google-play-production` > Required reviewers: add yourself. Without this step a production run starts without asking anybody.

### New developer accounts
A personal Play account created after 13 November 2023 can use production only after a closed test with at least 12 testers for 14 days in a row. Release to `alpha` for that, then ask for production access in Play Console.

## Version numbers
- Version name: from the tag or the typed version, otherwise `bundleVersion` in `ProjectSettings/ProjectSettings.asset`.
- Version code: asked from Google Play on every run: one more than the highest code of any bundle it holds, on any track. So it is always new, also after a bundle was uploaded by hand, and no number is edited by hand. Two runs never ask at the same time. If Google Play cannot be asked, the run stops instead of guessing.
- `AndroidBundleVersionCode` in the project settings is not used for releases.

## Secrets
Quickest: run `tools\set-release-secrets.ps1` in your own terminal. It asks for the passwords without showing them, sends them to GitHub and lists what is still missing. The upload key made by `Builds\playstore.ps1` has the alias `upload` and one password for both keystore and key. Or add them by hand:

GitHub > Settings > Secrets and variables > Actions. Never put these in the repository, which is public.

| Secret | Value |
|:--|:--|
| `UNITY_LICENSE` | Contents of `C:\ProgramData\Unity\Unity_lic.ulf` |
| `UNITY_EMAIL`, `UNITY_PASSWORD` | The Unity account of that licence. Letters and digits only in the password: other characters have caused activation errors |
| `ANDROID_KEYSTORE_BASE64` | The upload keystore as base64 |
| `ANDROID_KEYSTORE_PASS`, `ANDROID_KEYALIAS_NAME`, `ANDROID_KEYALIAS_PASS` | Its password, key alias and key password |
| `PLAY_SERVICE_ACCOUNT_JSON` | Only for uploads: key file of a Google Cloud service account invited in Play Console with permission to release to test tracks, and to production for Play release |

Unity prints its command line, including the signing passwords, in the build log. GitHub replaces the value of every secret with `***`, so pass passwords only as secrets, never as workflow inputs or variables.

- **Licence file:** Unity Hub > Preferences > Licenses > Add > Get a free personal license.
- **Keystore as base64**, copied to the clipboard without showing it (PowerShell): `[Convert]::ToBase64String([IO.File]::ReadAllBytes("C:\path\upload.keystore")) | Set-Clipboard`

Google Play accepts API uploads only after the first bundle of the app was uploaded by hand in Play Console.

## Update priority
"In-app update priority" decides what players of an older version see: 0-1 nothing, 2-3 an offer they can postpone, 4-5 a required update. Tags use 2.

## When it fails
GitHub emails whoever started the run. Open the run and read the red step.

| Message | Cause |
|:--|:--|
| `Secret ... is not set` | Add the named secret |
| Unity activation fails | Licence file expired or from another account: make a new one (Hub > Licenses > Add, even if one is listed; sign out and in if the Hub reports a failure) |
| `TimeStamp validation failed` | The build action was moved off its v4 line, which is the only one that accepts a free Personal licence file |
| `Set BHABHI_KEYSTORE ...`, or Gradle `keystore password was incorrect` | A signing secret is missing or wrong |
| `Package not found` in the upload step | No bundle uploaded by hand yet, or the service account was not invited |
| `Google Play refused (403)` | The service account lacks the permission for that track, or the account has no production access yet |
| `Version code ... has already been used` | A bundle was uploaded by hand while the run was building: run it again |

A failed run uploads nothing.
