# Bhabhi Taash

An offline card game for Android, made with Unity 6. Rules: [docs/game-rules.md](docs/game-rules.md). Screens: [docs/ui-spec.md](docs/ui-spec.md).

## Releasing
Everything is described in [docs/release.md](docs/release.md). In short:

| What you do | What happens |
|:--|:--|
| Push or merge to `master` a change in `Assets`, `Packages`, `ProjectSettings` or `release-notes` | GitHub builds the signed bundle and puts it on the Google Play **internal test** track |
| Push a tag such as `v1.2.0` | The same, with that version name |
| Actions > **Android release** > Run workflow | The same by hand; untick Upload to only build |
| Actions > **Play release** > Run workflow | Moves a tested version to closed testing, open testing or production. Production waits for approval |

- **Version code:** chosen automatically, one more than the highest code Google Play has. Never edit it by hand. The run's summary page shows the highest code found, the new code, the version name and the track.
- **Version name:** `bundleVersion` in `ProjectSettings/ProjectSettings.asset`, or the tag.
- **Where to check:** Play Console > Bhabhi Taash > Test and release > Testing > Internal testing shows the new release with its version code.
- **When it fails:** the run is red and the failed step shows Google's or Unity's own message. Nothing is uploaded by a failed run.
