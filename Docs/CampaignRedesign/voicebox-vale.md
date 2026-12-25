# VOICEBOX VALE — bringing Lowtide out

Mission 07, built from `Docs/Cold_State_Campaign_Redesign_Master.md` (section 07) and three approved images: [overview](Evidence/voicebox-vale/reference-overview.png), [map](Evidence/voicebox-vale/reference-map.png), [cutscenes](Evidence/voicebox-vale/reference-cutscenes.png). The gameplay image named in the brief was not supplied.

Branch `codex/cold-state-campaign-redesign`, base `66da5b7d`. Scene `Assets/Scenes/Voicebox Vale.unity`, GUID `e2f650e3a43b04756a61b0d35d7f1e0b`, catalog ID `LTA_007`, order 7, all unchanged. The catalog description is new. The scene is now switched on in the build list; without that, the game cannot launch or retry it. Unity 6000.2.6f2.

## World

- World positions are the brief's own X (east) and Z (north), origin at zero. The gameplay camera looks east.
- West of the stream: goat path, lookout, old houses, field kitchen, old meeting house, pump shed. East of it: garden rows, barn, east gate, winch post, north gate and the car.
- The stream can be crossed only by the ford and the bridge.
- Bushes are used wherever the player hides; trees stay at the edges.
- The green has painted decals: grass, clover, flowers, dry patches and soft shading on the ground, tufts over the path edges, and leaves on the 60 bushes inside the valley. `VoiceReconstructionDecals.cs` draws the picture (1024 x 512) and builds plain meshes: 7,188 triangles in 56 pieces, one material, no colliders or shadows. They are drawn before the health bar and the objective markers. Trees and small plants are unchanged.
- Prefabs used are listed in `Evidence/voicebox-vale/resolved-assets.txt`. New materials, meshes, timelines and sounds are in `Assets/CampaignRedesign/VoiceboxVale`. The old level's objects are kept, inactive. The pilot's `MissionFlowController`, `MissionComplication`, `MissionInteractionPrompt` and extraction gate are kept and rewired.

## Objectives

Lookout → two signs of a trap, either order → Lowtide at the pump shed (saves here) → barn, by ford or bridge → winch, alone → Lowtide through the north gate → the car.

| Card | Text |
|---|---|
| The watcher's seat | A chair, a radio, a clear view of the meeting house door. |
| The hidden car | Engine still warm. It came in after the kitchen staff. |
| Lowtide, identity confirmed | "Six a day. Then they told me five." It matches manifest D-17. |
| Lowtide's note (optional) | Six a day until the storm. Five after it. Nothing after day 19. Nobody asked for the sixth tray back. |
| Lowtide is out | The order came through the relay: VOCAL CORD. |

Mastery: ghost, no eliminations, the note, the bridge route, under 14:00, Lowtide never seen.

## Leading Lowtide

`MissionEscort` is new and used only here. He follows or waits, nothing else.

- He crouches about 3.5 units behind Ahmed, on Ahmed's own path, and stops when Ahmed stops.
- One button at a shelter: WAIT HERE, then CALL LOWTIDE. The seven shelters are marked in yellow while he is being led.
- Guards see him with their normal field of view. It counts as the player being seen. A guard who reaches him ends the mission: "Lowtide was caught."
- More than 25 units away he waits, and the screen says so. Stuck for three seconds, he is moved behind Ahmed, off camera.
- He is never taken to the closed gate. In the barn the button says LEAVE HIM HERE; pressing it shows "Leave him here. The gate is shut."

## The road closes

Scripted by `VoiceValley`, used only here, through the existing `MissionComplication`. Lowtide reaching the barn plays cutscene 5; the truck, barriers, G9 and G10 arrive, and "Open the north gate" replaces the east gate. Nobody sees the player for ten seconds. The winch takes four seconds and stops if the player walks away. G11 comes to check about five seconds later.

## Guards

Eleven of the scene's 22: nine from the start, two who arrive. Routes are straight, clear of objects and shared with nobody. Pauses are 8 to 10 seconds. `GuardLookouts` (new, used only here) makes them turn to look while standing.

## Cutscenes (1:06)

| # | Scene | Plays | Length |
|---|---|---|---|
| 1 | The valley | Mission start | 10 s |
| 2 | Six trays | Follows 1 | 8 s |
| 3 | The goat path | Follows 2 | 8 s |
| 4 | Lowtide | Asking about the meals | 20 s |
| 5 | The road closes | Lowtide in the barn | 8 s |
| 6 | Safe | Reaching the car | 12 s |

Dialogue is timed subtitles, the twelve lines of the brief. No voices are recorded or synthesised. The game's selected operative stands in for Ahmed, and the speaker's name follows.

## Changes from the brief

- The watcher (G4) stands by his chair; the project has no sitting animation.
- Positions corrected against real objects, by about 2 units or less unless noted: signs, winch, note, shelters 2, 3, 6 and 7, patrol ends.
- Body-hiding spots moved up to 7 units: (20, 38.4), (50.6, 62.2), (70, 26.2), (110, 63.4), (162, 24), (135, 81.6).
- G2 walks along Z 50.4 and G7 along Z 45.8, from X 114.6, so routes do not touch.

## Shared code

Small additions, unused in other scenes: `NPCController.SpotCompanion`, an optional escort on `MissionInteractionPrompt`, an optional second person on `MissionOccluders`. `MissionCheckpoint` no longer moves a guard who has not arrived yet.

## Validation

Write a command to `Library/VoiceReconstruction.request` with the Editor open: `build`, `validate`, `capture-scenes`, `look`, or one of `story-`, `replay-`, `checkpoint-`, `checkpoint-end-`, `failure-`, `crossing-`, `escort-`, `sight-`, `gaps-`, `gaps-after-`, `arrivals-`, `patrol-playtest`. `build` starts from the pre-redesign scene saved in `Library/VoiceRecovery` and refuses to run if the scene was edited since the last build.

Results of 24 December 2026 (`edit-validation.txt`, `runtime-*.txt`). Play tests use a temporary save profile and an automatic player. Guards are paused except in the patrol, arrivals, gaps and sight tests.

| Test | Result |
|---|---|
| Scene checks | 25 passed |
| Story by the ford, every cutscene played | 106 passed |
| Replay: signs in the other order, note, bridge, every cutscene skipped | 62 passed |
| Checkpoint: failing before and after, continuing twice | 54 passed |
| Checkpoint end: restart, app closed, leaving, one reward | 58 passed |
| Failure during cutscenes, and death | 25 passed |
| Crossings: only the ford and the bridge, nowhere to be trapped | 16 passed |
| Lowtide: both ways, all seven shelters, left behind, stuck, shut gate | 46 passed |
| Guard sight, and Lowtide seen or caught | 25 passed |
| Safe gaps before / after the road closes | 2 / 10 passed |
| Arrivals, ten quiet seconds, the winch noise | 21 passed |
| Patrols | 9 passed |

The story run failed once on the final scene: the test ran at four times speed, and slow Editor frames used up the ten quiet seconds before they were read. The test now returns to normal speed first; it then passed with 8.9 seconds left.

After the decals were added, the scene was rebuilt and these were run again: scene checks, story, patrols, guard sight, crossings and safe gaps before the road closes. The other results are from the scene without decals.

Closing the app was tested by clearing the checkpoint the way a fresh start does, not by quitting a built game.

Run again because of the shared code, all passed: PAPER TRAIL PROTOCOL 1 containment (52), GENESIS OF BREATH (66), WINDPIPE SURREAL (177), LARYNX LABYRINTH story (70) and sight (6), MEMO MELTDOWN story (77) and sight (7), SINUS SECRETS story (66), checkpoint (58), checkpoint end (66), sight (10), patrol (10) and shift (22).

In `play-caught.png` a crate covers the menu. That is the capture tool, which places menus in front of the camera; in the game they are drawn over everything.

## Safe gaps

Longest unwatched time at each required crossing, over 90 seconds: at least 13 s before the road closes (the watcher's seat; the bridge has 14 s) and at least 21 s after it (the road by the barn).

## Time

- Cutscenes: 1:06, from the timelines.
- Gameplay, automatic player walking straight with guards paused: 5:38 by the ford. At 0:24 lookout, 1:28 first sign, 2:29 second sign, 3:32 pump shed, 4:12 barn, 4:53 north gate open.
- 4:18 with the note, the bridge and the signs in the shorter order (car, then seat).
- These are lower bounds. A first clear by a person has not been measured, so the 17-minute target and the budget of each stage are **not confirmed**. If it plays under 16 minutes, lengthen patrol loops and pauses first.

## Known limits

- No device or build test.
- The mission picture on the complete and failed screens still shows the old island level.
- The winch, truck and stream sounds are synthesised for this mission.
