# ALVEOLI ABYSS: build record

**Status:** second pass (longer mission), 29 December 2026. Not accepted yet; see "Still open".

**Design:** `Alveoli_Abyss_Level_Design.md` and the five pictures in `Evidence/alveoli-abyss/`.

## What is built

| Part | Where |
| --- | --- |
| Pit with rim, ledge, floor and shaft; ramps, steps, six stores, rail tunnel, huts, crane, fence, forest | `Assets/Editor/AlveoliReconstructionWorld.cs` |
| Twenty-three guards in two shifts, objectives, seven cutscenes, seals, evidence cards | `Assets/Editor/AlveoliReconstructionMission.cs` |
| The longer mission: positions, props and settings of every added task | `Assets/Editor/AlveoliReconstructionWork.cs` |
| Ground art: gravel, moss, puddles, path, road, tyre marks, boot prints, light pools | `Assets/Editor/AlveoliReconstructionDecals.cs` |
| Storm: dark light, sky, colour grade, wet ground, rain and splash pictures | `Assets/Editor/AlveoliReconstructionStorm.cs` |
| Play tests; the timed walkthrough | `Assets/Editor/AlveoliReconstructionTests.cs`, `AlveoliReconstructionLength.cs` |
| Seals, door 4, tunnel switch, shift change, ways out | `Assets/Scripts/Missions/AlveoliPit.cs` |
| Long tasks, foreman, water, steel bar, alarms, gates | `Assets/Scripts/Missions/PitWork.cs` |
| Splashes where drops land, rings on puddles, far lightning and thunder, nearest lamp | `Assets/Scripts/Missions/PitStorm.cs` |

Build command: write `build` into `Library/AlveoliReconstruction.request` while the editor is open. Every build restarts from the scene as it was (`Library/AlveoliRecovery/user-base.unity`) and stops if someone else changed it.

The old town stays in the scene, switched off, under "Legacy Alveoli Abyss objects / preserved". The scene keeps its GUID.

## Length

The first version took its player about 5 minutes. The request was at least 18 minutes, with more guards allowed. This overrides the limit of 17 guards in the design.

A test player walks the whole mission at 5.2, does every task, waits for guards and hides after a noise. It knows the way and never hesitates.

| | First version | Now |
| --- | --- | --- |
| One clean pass, without cutscenes | 2:11 | 13:51 |
| Walking | 95 s | 363 s |
| Waiting for guards | 9 s | 63 s |
| Hiding after a noise | not measured | 138 s |
| Tasks | 25 s | 263 s |
| Cutscenes, extra | 72 s | 72 s |

| Order | Task | Test player |
| --- | --- | --- |
| 1 | Enter; delivery book; three pieces of the torn slip | 1:51 |
| 2 | Follow the foreman within hearing | 2:42 |
| 3 | Two valves, then the pump (loud) | 2:28 |
| 4 | Fuse from the truck, crane key, crane (loud) | 2:11 |
| 5 | Read the seals, open door 4, box, recording | 0:44 |
| 6 | Shift change, four alarms, main gate, way out | 3:55 |

**Estimate for a first play: about 19 to 21 minutes with cutscenes.** The person needed about 1.7 to 1.9 times the test player's walking and waiting in the first version. The same factor is used here; tasks and hiding are counted as measured. Someone who takes the risk of not hiding, or who already knows the level, can finish below 18 minutes. The estimate has not been confirmed by a person.

## Decisions

- The player starts at (46.4, -7), at the gap in the fence, not at (-30, 12). Cutscene 3 ends there, so the picture runs on into play without a jump.
- Slip and delivery book can be found in either order. The slip stays on screen, and the seal on the nearest door is shown beside it.
- A wrong seal snaps loudly. Only the nearest guard comes to look, and the player can try again.
- The game saves three times: after the crane, after the recording (before the horn), and after the shift change.
- At the horn twelve guards go home by the main gate and eleven others come in. Once the gates are opened, five of the first shift come back. Each leaves only when out of the player's sight.
- The way out follows the player to the nearer exit: the main gate, or the rail tunnel once the red switch is used.
- If the player is Switch, the recording has sound only: nobody meets their own picture.
- **Storm.** The level is darker than the design pictures, as asked for on 28 December. Lamps and lit doors carry the picture. The fog colour is still `#4B4E55`; only its distance changed.
- Rain stops inside the store. Splashes are placed on the real ground, and never inside the huts.
- The lightning is far away and soft. It swells and fades once, 17 to 34 seconds apart, and does not flicker.
- Horn, rain, thunder, snapping seal and iron sounds are made by code. No recordings were needed.
- The missing components named in the brief: no missing scripts were found. What is lost are 108 mesh references on colliders and three container meshes, all in the old town that is now switched off. They were left alone (`Evidence/alveoli-abyss/missing-components.txt`).

## Checked

29 December 2026, Unity editor, automated play tests.

| Test | Build | Result |
| --- | --- | --- |
| Story: every task, wrong seal and second try, three saves, retry, shift change, gates, main gate, ending without a takedown | final | 79 checks pass |
| Cutscenes as Ahmed, Kairo and Switch, with pictures | final | 16 checks pass for each |
| Objects that open for the camera leave a base | final | 5 checks pass |
| Alert bar over a guard | final | pass |
| Timed walkthrough | one before final | pass, 13:51 |
| Ground: no way into the shaft or over an edge, every place reached | one before final | 54 checks pass |
| Tunnel: shut until the red switch is used, extra file, ending and mastery | one before final | 12 checks pass |
| Seals: nearest guard only, every wrong door stays shut | one before final | 18 checks pass |
| Shift change: all twelve leave, all eleven reach their posts | one before final | 7 checks pass |
| Patrols: first shift 4, second shift 5; every crossing is free for at least 8 seconds | one before final | all pass |

Between the last two builds only the time target of the bonus changed, from 14:00 to 18:00.

Faults found by the tests and removed: one guard stood under the old town and was switched off, so 22 of 23 were in the level (the build now stops if that happens); the progress panel covered the player; only one guard could go home at the horn; guard A5 stood inside the shut tunnel; guards A4 and B7 cut through a pallet and a crate; Ahmed's boots sank 13 cm in the opening.

The last fault was in shared code (`MissionCinematicCharacter.cs`), so Ahmed was measured in all twelve openings. Nine pass. LARYNX LABYRINTH and SILENT WHIRLWIND are reported as failures only because the player starts on a boat deck and in a truck. In PAPER TRAIL PROTOCOL 1, which has a hand-made height curve and was not changed, the boots dip up to 17 cm for a few frames near 8 seconds.

## Still open

- Not played by hand from start to finish. Length and difficulty for a person are estimates.
- No phone was used. In the editor a frame takes about 19 ms on mains power. The storm adds up to 1,100 rain streaks, 780 splashes and rings, and one extra light; `PitStorm` has settings to lower the amount of splashes.
- Radio and dialogue are subtitles only; no voice lines are recorded.
- Not tested: chase and escape in the pit, carrying a body to every hiding place by hand, closing and reopening the app during the mission.
- ALVEOLI ABYSS is switched off in the Unity build list, so it is not part of a device build yet.
