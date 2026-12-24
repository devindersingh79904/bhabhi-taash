# Save and resume a match (2026-12-24)

Question: how should an unfinished match survive closing the app, and what should Play do afterwards?

| Finding | Source | Decision |
|---|---|---|
| Android can end a stopped app without running more code, so progress must already be in storage | [NVIDIA lifecycle notes](https://docs.nvidia.com/gameworks/content/technologies/mobile/lifecycle_addl_concept_realities.htm) | Save after every move |
| Unity does not detect quitting once an Android app is paused | [Unity `Application.quitting`](https://docs.unity3d.com/kr/6000.0/ScriptReference/Application-quitting.html) | Never rely on the quit event; also save on pause |
| Saves made only on pause sometimes do not finish | [Unity forum](https://discussions.unity.com/t/solved-onapplicationpause-with-a-save-function-does-not-work/770444) | Pause only updates the played time |
| Do not drop the player straight back into play | [NVIDIA lifecycle notes](https://docs.nvidia.com/gameworks/content/technologies/mobile/lifecycle_addl_concept_realities.htm) | Ask "Resume your game?" on Play |
| Players lose games to a mistaken New Game tap | [GNOME FreeCell report](https://bugzilla.gnome.org/show_bug.cgi?id=592236) | Give up the saved match only when a new one starts, and say so first |
| Wrong losses after closing the app annoy players | [FreeCell report](https://h30434.www3.hp.com/t5/Gaming-Desktops/My-Free-Cell-always-shows-a-loss-after-I-exit-the-game/m-p/6422219) | Closing or going Home is not a loss |
| Reloading should not change a random draw | [Klei forum](https://forums.kleientertainment.com/forums/topic/110383-savescumming-should-not-change-card-draw-attack-sequence-draft-etc/) | Save the numbers used by each draw |

Limits: the evidence on player expectations is forum and support reports, read as search summaries; no formal guideline was found.

Rejected: a snapshot of the table (would also need all bot memory, and an illegal state could be loaded).
