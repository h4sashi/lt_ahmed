# VOCAL CORD VORTEX — taking the relay off air

Mission 08, built from `Docs/Cold_State_Campaign_Redesign_Master.md` (section 08) and four approved images: [overview](Evidence/vocal-cord-vortex/Vocal_Cord_Vortex_01.png), [gameplay](Evidence/vocal-cord-vortex/Vocal_Cord_Vortex_02.png), [map](Evidence/vocal-cord-vortex/Vocal_Cord_Vortex_03.png), [cutscenes](Evidence/vocal-cord-vortex/Vocal_Cord_Vortex_04.png).

Branch `codex/cold-state-campaign-redesign`, base `29ac407b`. Scene `Assets/Scenes/VOCAL CORD VORTEX.unity`, GUID `4558d5441be7b409ab4a79b0d70a8602`, catalog ID `LTA_008`, order 8, all unchanged. The catalog description is new. The scene is now switched on in the build list; without that, the game cannot launch or retry it. Unity 6000.2.6f2.

## World

- World positions are the brief's own X (east) and Z (north). The tower stands at (80, 48). The gameplay camera looks east.
- Three rings on a red mesa: the rim, the outer yard inside a fence of radius 46, and the inner yard inside the powered fence of radius 22. The pale track spirals from the west gate to the tower.
- The rim can be walked on the south-west only; rocks close both ends.
- The red fence lamps are one glowing mesh. Real lights: tower, radar truck, relay room and barracks.
- Prefabs used are listed in `Evidence/vocal-cord-vortex/resolved-assets.txt`. New materials, meshes and timelines are in `Assets/CampaignRedesign/VocalCordVortex`. The old level's objects are kept, inactive.

## Objectives

West gate or cut fence → locked relay gate → cut the power at the middle generator → relay room → take the relay off air (saves here) → pull the aerial cable → switch off the set → the car, by the north gate.

- The generator works before or after the gate is found. Its marker appears only within 17 units, so the yellow cable has to lead the way.
- The cable takes 2 seconds and is silent. The set takes 4 seconds and is heard within 24 units. Walking away pauses either one.
- Optional: the full log (20 seconds at the recorder, before the relay goes off air) and the blue switch, which flickers the barracks lights and draws G3.

| Card | Text |
|---|---|
| Record 0417 | Sent under: SWITCH. Move five from Larynx. Route D-17. Sent 21:10. Authorised 21:40. |
| Unknown message | "That transmission was altered." |
| Next lead | Copy to: WATCH TEAM, WHIRLWIND |
| The full log (optional) | Eleven other orders were sent under the same name that night. |

Mastery: ghost, no eliminations, full log, service door, under 14:00, not seen before the relay.

## The radio network

`VocalStation` (new, used only here) sets how far guards can call.

| When | Network | Guards |
|---|---|---|
| Until the relay is off | ON AIR | `WiderSearch`, up to 60 units |
| Relay off, in the cutscene | OFF AIR | `NearbyResponse` |
| Backup on | BACKUP | `WiderSearch` |
| Set switched off | OFF AIR | `NearbyResponse` |

The label at the top of the screen, the tower lights and the red light on the radar truck always show the same state. After a retry from the checkpoint the network is BACKUP. In the test, a report from the west gate brings help while on air, and nobody else while off air.

## Guards

Ten of the scene's 24. When the backup starts, G1, G3, G5, G6 and G7 walk to new posts; nobody sees the player for the first ten seconds, and G6 waits outside until the player has left the relay room. `GuardLookouts` from mission 07 makes guards turn to look while standing. G2, G3, G4 and G5's new post look onward and outward at the ends of their routes, not back along the track.

## Cutscenes (1:08)

| # | Scene | Plays | Length |
|---|---|---|---|
| 1 | The station | Mission start | 10 s |
| 2 | The fence | Follows 1 | 8 s |
| 3 | The rim | Follows 2 | 8 s |
| 4 | The voice | Taking the relay off air | 16 s |
| 5 | The record | Follows 4 | 8 s |
| 6 | The backup | Follows 5 | 8 s |
| 7 | Off air | Reaching the car | 10 s |

Dialogue is timed subtitles, eight lines. No voices are recorded or synthesised. The game's selected operative stands in for Ahmed, and the speaker's name follows, with one exception: Dial is a playable operative, and this mission must not name Dial. If the player has selected Dial, the lines stay credited to Ahmed.

## Changes from the brief

- G6 looks each way for 8 seconds, not 6. With 6 the gate was never free for 8 seconds.
- Positions corrected against real objects, mostly by 3 units or less. The console is at (82.7, 38.7) and the relay room at X 73.5 to 86.5, Z 32.4 to 41.4. The last body-hiding spot moved to (121.8, 51.8).
- The full log has its own recorder in the relay room, so that it cannot be confused with the console.
- "Say again? Say again?" is a subtitle in cutscene 6, when the tower goes dark, and again when the set is switched off.

## Shared code

- `GuardAlertCoordinator.SetEscalation`: called only by `VocalStation`; every other scene keeps its value.
- `MissionCinematicController.withheldSpeakers`: names that stay credited to Ahmed. Empty in every other scene.

## Validation

Write a command to `Library/VocalReconstruction.request` with the Editor open: `build`, `validate`, `capture-scenes`, `look`, or one of `story-`, `replay-`, `checkpoint-`, `checkpoint-end-`, `failure-`, `routes-`, `network-`, `sight-`, `gaps-`, `gaps-after-`, `shift-`, `patrol-playtest`. `build` starts from the pre-redesign scene saved in `Library/VocalRecovery` and refuses to run if the scene was edited since the last build.

Results of 25 December 2026 (`edit-validation.txt`, `runtime-*.txt`). Play tests use a temporary save profile and an automatic player. Guards are paused except in the patrol, shift, network, gaps and sight tests.

| Test | Result |
|---|---|
| Scene checks | 25 passed |
| Story by the relay gate and the east side, every cutscene played | 80 passed |
| Replay: rim, generator first, service door, full log, west side, cutscenes skipped | 51 passed |
| Checkpoint: failing before and after, continuing twice | 57 passed |
| Checkpoint end: restart, app closed, leaving, one reward | 52 passed |
| Failure during cutscenes, and death | 14 passed |
| Routes: two ways in, two inner doors, two ways out, and no others | 33 passed |
| Network in each state, and the blue switch | 40 passed |
| Guard sight | 25 passed |
| Safe gaps before / after the relay | 2 / 9 passed |
| Guards walking to their new posts | 20 passed |
| Patrols | 9 passed |

The last change was to cutscene 6, where the two guards now run in to the radar truck. After it, the scene was rebuilt and the scene checks, story, failure and new-post tests were run again. The other results are from the build just before.

Closing the app was tested by clearing the checkpoint the way a fresh start does, not by quitting a built game.

Run again because of the shared code, all passed: PAPER TRAIL PROTOCOL 1 containment, GENESIS OF BREATH, WINDPIPE SURREAL, LARYNX LABYRINTH story (70) and sight (6), MEMO MELTDOWN story (77) and sight (7), SINUS SECRETS story (66) and sight (10), VOICEBOX VALE story (106) and sight (25). Sinus, Memo, Larynx and Windpipe first timed out while the Mac was overheated and running at about a third of its speed; they passed once it had cooled.

## Safe gaps

Longest unwatched time at each required crossing, over 90 seconds: at least 8 s before the relay goes off air (past the south-west barracks; the relay gate has 10 s from either side) and at least 9 s after it (the east track; the backup cable has 10 s).

## Time

- Cutscenes: 1:08, from the timelines.
- Gameplay, automatic player walking straight with guards paused: 4:43. At 0:22 west gate, 1:13 locked gate, 1:44 power off, 2:33 relay room, 3:23 cable, 3:39 backup off.
- 5:06 by the rim, the service door and the west side, with the full log.
- These are lower bounds. A first clear by a person has not been measured, so the 17-minute target and the budget of each stage are **not confirmed**. If it plays under 16 minutes, lengthen patrol loops and pauses first.

## Known limits

- No device or build test.
- The mission picture on the complete and failed screens still shows the old island level.
