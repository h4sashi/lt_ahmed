# ARCANE BREEZE: build record

**Status:** second pass, 28 December 2026. Not accepted yet; see "Still open".

**Design:** `Arcane_Breeze_Level_Design.md` and the four new-look pictures in `Evidence/arcane-breeze/`. The older layout, cutscene and evidence pictures (`Arcane_Breeze_03` to `05`) were not supplied; their content comes from the text.

## What is built

| Part | Where |
| --- | --- |
| Two rises of red earth, channel, bridge, pipe, yard, hideout, working half, village, hills, light | `Assets/Editor/ArcaneReconstructionWorld.cs` |
| Thirteen guards, objectives, seven cutscenes, evidence cards, play tests | `Assets/Editor/ArcaneReconstructionMission.cs` |
| Ground art: soil and grit textures, decals, tyre marks, boot prints | `Assets/Editor/ArcaneReconstructionDecals.cs` |
| Helpers | `Assets/Editor/ArcaneReconstructionKit.cs` |
| The search, orange crosses, wind in the hideout, noise on the pipe | `Assets/Scripts/Missions/ArcaneYard.cs` |

Build command: write `build` into `Library/ArcaneReconstruction.request` while the editor is open. Every build restarts from the scene as it was (`Library/ArcaneRecovery/user-base.unity`) and stops if someone else changed it.

The old islands, hostage and briefing stay in the scene, switched off, under "Legacy Arcane Breeze objects / preserved". The scene keeps its GUID. Thirteen of the twenty guards are used; seven are inactive.

## Decisions

- Containers are the models made for LARYNX, in copies of its colours. The vent cover has the same shape as the one there.
- Nobody looks into a container twice. A guard who is called away continues at the container where he stopped.
- Marked containers and the hideout are dark: guards outside cannot see in. A body in an unmarked container is found when it is searched; a body behind a cross is not.
- Wind, engines, the arriving truck, radio chatter and the hum of the hideout are made by code. No recordings were needed.
- Ground marks follow what happens in the place: boot prints lie on the guards' real routes, tyre marks lead to the vehicles and stores. They use neither blue nor orange, because those colours carry meaning in the level. They are 32 flat meshes (4,128 triangles) without colliders or shadows.
- `NPCcontroller.cs` was changed for all levels: a guard pushed off his stop no longer freezes. Only this level and KEYBOARD KAMIKAZE 1 were retested with it.
- Soldiers in cutscene 6 use the project's own enemy models.
- The photograph is a picture of the project's Taji, taken in this yard during the build. If the player is Taji, a stand-in made from the project's own enemy model is shown.
- In cutscenes guards keep walking their routes, with steps matched to the ground they cover. Guards standing in a scene's way are held out of sight until it ends (`MissionClosingSequence.cs`, `allowPatrols` and `keepClear`; only this level uses them).
- The soldier near the road takes a path clear of the truck.
- "Change loadout" opens the gear screen in the Unity editor as well, also for a level that is not in the build list.
- A guard who notices the player shows a bar over his head that fills in his own reaction time. It replaced the bare seconds in every level (`GuardAlertBar.cs`).
- Everything that opens for the camera leaves a base: the cut-off lower part, a low box, or corner posts under nets (`CampaignSeeThroughBases.cs`).
- Fog colour is `#4B4E55`, as set for all levels, and starts far away. The pale, warm air comes from the sky and the light.

## Checked (28 December 2026, Unity editor, automated play tests)

| Test | Build | Result |
| --- | --- | --- |
| Story: three places in any order, trail, hideout, tag, changed way out, retry with no crosses, load list, pipe, bridge, both paths, ending without a takedown | final | 32 checks pass |
| Bodies: hidden behind a cross, found in an unmarked container | final | 5 checks pass |
| All seven cutscenes as Taji, Kairo and Dial, with pictures | final | 17 checks pass for each |
| All seven cutscenes as Ahmed | one before final | 17 checks pass |
| Search: 109 seconds, nine containers, one cross each, none opened twice, hideout safe | one before final | 7 checks pass |
| Patrols: nobody walks through a fence, every crossing has a gap of 11 seconds or more, seven places for a body can be reached | one before final | 10 checks pass |
| Two minutes unseen in a marked container, discovered in an unmarked one, being seen does not fail the mission | two before final | 8 checks pass |

Third pass, after the cutscene, truck, gear screen, alert bar and camera base changes. All on the final build:

| Test | Result |
| --- | --- |
| Guards move in the opening and truck scenes; the truck's nearest guard is 1.54 units away | 11 checks pass |
| Story from start to finish | 32 checks pass |
| Seven cutscenes as Taji (the other characters were last checked on an earlier build) | 17 checks pass |
| Search 7, hiding 8, bodies 5, patrols 10 | all pass |
| Change loadout opens the gear screen, Back and Deploy work | 7 checks pass |
| Alert bar | 13 checks pass |
| Objects that open for the camera leave a base | 17 checks pass |

The last changes between these builds were to the tray in cutscene 5, the ripples on the ground and the tests themselves.

The tests move the player between places. They do not show how long the mission takes or how hard it feels.

## Still open

- ARCANE BREEZE is switched off in the Unity build list, so it is not part of a device build yet.
- Not played by hand from start to finish; real mission time unknown (design: 17 minutes).
- The search takes 109 seconds. The design says about two minutes.
- Not measured on a phone.
- Cutscenes with the other seven characters are unchecked.
- Not tested: carrying a body into a container by hand, chase and escape, mastery for an unseen run, closing and reopening the app during the mission.
- Radio and dialogue are subtitles only; no voice lines are recorded.
- Pictures 03 to 05 of the design have not been compared.
