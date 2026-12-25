# Release

GitHub Actions builds a signed app bundle (`.aab`) and can send it to the Google Play internal test track.
Workflow: `.github/workflows/android-release.yml`. Rule tests also run on every push to `master` and every pull request (`tests.yml`).

## Make a release
1. Rewrite `news1`-`news4` in `Strings.cs` (shown in the game after updating) and `release-notes/whatsnew-en-US` and `whatsnew-hi-IN` (500 characters each at most).
2. Do one of these:
   - **Tag:** push a tag such as `v1.1.0`. It builds version 1.1.0 and uploads it to the internal track.
   - **By hand:** Actions > Android release > Run workflow. Tick "Upload" to send it to the internal track; otherwise it only builds.
3. Download the bundle from the run page (kept for 30 days). Promote it from internal to production in Play Console; the workflow never does that.

## Version numbers
- Version name: from the tag, otherwise `bundleVersion` in `ProjectSettings/ProjectSettings.asset`.
- Version code: `100 + run number x 10 + attempt`. It rises with every run and re-run, so a code is never used twice. Bundles built on a PC must stay at 100 or below (`BHABHI_VERSION_CODE`). Renaming the workflow file restarts the run number: raise the 100 first.

## Secrets
GitHub > Settings > Secrets and variables > Actions. Never put these in the repository, which is public.

| Secret | Value |
|:--|:--|
| `UNITY_LICENSE` | Contents of `C:\ProgramData\Unity\Unity_lic.ulf` |
| `UNITY_EMAIL`, `UNITY_PASSWORD` | The Unity account of that licence. Letters and digits only in the password: other characters have caused activation errors |
| `ANDROID_KEYSTORE_BASE64` | The upload keystore as base64 |
| `ANDROID_KEYSTORE_PASS`, `ANDROID_KEYALIAS_NAME`, `ANDROID_KEYALIAS_PASS` | Its password, key alias and key password |
| `PLAY_SERVICE_ACCOUNT_JSON` | Only for uploads: key file of a Google Cloud service account invited in Play Console with permission to release to test tracks |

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
| Unity activation fails | Licence file expired or from another account: make a new one |
| `Set BHABHI_KEYSTORE ...`, or Gradle `keystore password was incorrect` | A signing secret is missing or wrong |
| `Package not found` in the upload step | No bundle uploaded by hand yet, or the service account was not invited |
| `Version code ... has already been used` | A bundle built by hand used a code above 100 |

A failed run uploads nothing.
