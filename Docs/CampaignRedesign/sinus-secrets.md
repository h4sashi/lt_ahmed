# SINUS SECRETS — the switched shipment

Mission 06, built from `Docs/Cold_State_Campaign_Redesign_Master.md` (section 06) and three approved images: [overview](Evidence/sinus-secrets/reference-overview.png), [map](Evidence/sinus-secrets/reference-map.png), [cutscenes](Evidence/sinus-secrets/reference-cutscenes.png).

Branch `codex/cold-state-campaign-redesign`, base `07e960ad`. Scene `Assets/Scenes/SINUS SECRETS.unity`, GUID `87b3af0632786421686d81c89e768e86`, catalog ID `LTA_006`, order 6, all unchanged. The scene is now switched on in the build list, as MEMO MELTDOWN was; without that, the game cannot launch or retry it. Unity 6000.2.6f2.

## World

- World positions are the map's own X and Z: the yard's south-west corner is at the origin.
- Water yard, box stores, loading street, dispatch office, exit yard, outbound yard and the hollow passage through the cargo stacks, all inside one fence. Ahmed's car is outside, to the west.
- The dividing fence has two ways through: the street gate and the passage.
- The street's west end has a gate that is always shut, so the cut fence is the way in. The tent's open side faces south, toward the camera.
- The stores and dispatch office have roofs in the opening only.
- Prefabs used are listed in `Evidence/sinus-secrets/resolved-assets.txt`. New materials, meshes, timelines and sounds are in `Assets/CampaignRedesign/SinusSecrets`. The old level's objects are kept, inactive.

## Objectives

Get inside → four labels, any order → container key (before, between or after the labels) → the right container → out through the passage → the car.

| Label | Clue | Rules out |
|---|---|---|
| Water yard, EAST CAMP | LOAD INTO: SQUARE MARK | OUT 1 |
| Box stores, RIVER POST | KEEP TOP CLEAR. DO NOT STACK | OUT 5 |
| Loading street, NORTH DEPOT | LOGGED AS: 0 KG | OUT 2 |
| Exit yard, SOUTH POST | FITTED WITH A ROOF VENT | OUT 4 |

- OUT 3 is left. The doors stay shut until all four labels are read and the key is taken, and say which is missing.
- A wrong container holds ordinary cargo. The noise sends G8, and it costs only the "No wrong cargo" mark.
- Optional: the second manifest in the tent, and using the hollow passage on the way in.
- The clues stay on screen under the minimap until the manifest is found.

## Lockdown

Scripted by `SinusYard`, used only in this scene. During cutscene 6 the street and exit gates shut and their red lamps come on. It is not a detection. When control returns, G3, G4, G7, G8 and G9 walk to new posts, and nobody sees the player for ten seconds.

## Checkpoint

`MissionCheckpoint` is new, shared and opt-in; only this scene has it.

- It saves once, when control returns after the manifest cutscene.
- Failing after that offers "Continue from checkpoint" and "Restart mission". Both go through the usual loadout screen.
- It restores objectives, gates, opened containers, guards, bodies, detections, eliminations and the clock.
- It is held in memory only. Restarting, leaving, finishing or closing the app drops it. Nothing is written to the save file.
- Not saved: health (the player returns at full health) and the number of stones thrown.

## Guards

Ten original guards, G1 to G10. Routes are straight, clear of objects and shared with nobody. Guards turn to look while standing. G7 looks into the passage for 5 seconds, then is away for about 12. Inside the passage his footsteps are heard, and also shown as text.

## Cutscenes (1:04)

| # | Scene | Plays | Length |
|---|---|---|---|
| 1 | The yard | Mission start | 10 s |
| 2 | The labels | Follows 1 | 8 s |
| 3 | The cut fence | Follows 2 | 8 s |
| 4 | The clean container | Opening OUT 3 | 12 s |
| 5 | The manifest | Follows 4 | 8 s |
| 6 | Locked in | Follows 5 | 8 s |
| 7 | The name | Reaching the car | 10 s |

Dialogue is timed subtitles, the five lines of the brief. No voices are recorded or synthesised. The labels, the manifest and its copy each have a card that survives Skip. The card font cannot draw a crossed-out number, so the card says "5 (6 crossed out)"; the page in the cutscene shows it struck out.

## Shared code

Small additions so a checkpoint can restore state: `MissionFlowController`, `MissionObjective`, `MissionComplication`, `MissionClosingSequence`, `EnvironmentalIntel`, `MissionMasteryTracker`, `NPCController`, `BodyHidingSpot`. Nothing calls them in a scene without `MissionCheckpoint`.

## Validation

Write a command to `Library/SinusReconstruction.request` with the Editor open: `build`, `validate`, `capture`, `capture-scenes`, `look`, or one of `story-`, `replay-`, `checkpoint-`, `checkpoint-end-`, `failure-`, `fence-`, `sight-`, `gaps-`, `gaps-after-`, `shift-`, `patrol-playtest`. `build` starts from the pre-redesign scene saved in `Library/SinusRecovery` and refuses to run if the scene was edited since the last build.

Results of 23 December 2026 (`edit-validation.txt`, `runtime-*.txt`). Play tests use a temporary save profile and an automatic player. Guards are paused except in the patrol, shift, gaps and sight tests.

| Test | Result |
|---|---|
| Scene checks | 21 passed |
| Story, every cutscene played | 66 passed |
| Replay: key first, passage, four wrong containers, second manifest, every cutscene skipped | 60 passed |
| Checkpoint: failing before and after, continuing twice | 58 passed |
| Checkpoint end: restart, app closed, leaving, one reward | 66 passed |
| Failure during cutscenes, and death | 20 passed |
| Fence and lockdown: only two ways through, nowhere to be trapped | 13 passed |
| Guard sight past containers, barrels, walls, shelves, crates | 10 passed |
| Safe gaps before / after the lockdown | 2 / 14 passed |
| Guard shift, including ten seconds unseen | 22 passed |
| Patrols | 10 passed |

Closing the app was tested by clearing the checkpoint the way a fresh start does, not by quitting a built game.

Run again because of the shared code: PAPER TRAIL PROTOCOL 1 containment (52), GENESIS OF BREATH (20), LARYNX LABYRINTH (9), MEMO MELTDOWN short (9) and story (77), WINDPIPE SURREAL (22). WINDPIPE failed one see-through check on its first run and passed the next two.

## Safe gaps

Longest unwatched time at each required crossing, over 75 seconds: at least 10 s before the lockdown (the passage doors; label 2 has 11 s) and at least 18 s after it (OUT 3).

## Time

- Cutscenes: 1:04, from the timelines.
- Gameplay, automatic player walking straight with guards paused:
  - 8:12 on the main route, with one early detour to the containers. At 0:07 inside, 2:04 first label, 3:43 fourth label, 5:47 key, 6:32 manifest, 6:58 back at the passage, 8:12 car.
  - 7:16 with all optional work and four wrong containers, using the passage both ways.
- These are lower bounds. A first clear by a person has not been measured, so the 17-minute target is **not confirmed**. If it plays under 16 minutes, lengthen patrol loops and pauses first.

## Known limits

- No device or build test.
- The mission picture on the complete and failed screens still shows the old island level.
- The footstep, container door and gate sounds are synthesised for this mission; the project had none.
