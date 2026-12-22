# LARYNX LABYRINTH — nineteen marks

Mission 04, built from `Docs/Cold_State_Campaign_Redesign_Master.md` (sections 4.2, 5, 6/04, 7) and three approved images: [cutscenes](Evidence/larynx-labyrinth/approved-cutscenes.png), [island](Evidence/larynx-labyrinth/approved-island.png), [map](Evidence/larynx-labyrinth/approved-map.png).

Branch `codex/cold-state-campaign-redesign`, base `730ad266`. Scene `Assets/Scenes/LARYNX LABYRINTH.unity`, GUID `e24a72d5a1ea442ca9ec7f54542aa46b`, catalog ID `LTA_004`, order 4, all unchanged. Unity 6000.2.6f2.

## World

- Island ground enlarged ×1.22 from (−16, −52). Both piers, both boats and the wrecked plane were moved whole, not stretched.
- Three lanes, 10 units wide, between container rows at Z −76, −91.6, −107.2 and −122.8. Two yellow containers are walk-throughs. D-11, D-71 and D-17 face west at X 80.
- The holding unit is an unmarked container under a camouflage net at (98, −130): three bunks, nineteen marks, a scratched tower, a forced roof vent.
- Radio table at the foot of the ruined tower; ledger office north of lane A.
- The seven old containers, rain, helicopters, hostage, briefcases and old triggers are kept, inactive, under `Legacy Larynx objects / preserved`. Objects the new yard would have grown through are listed in `put-away.txt`.
- Only existing project models were used (`resolved-assets.txt`), plus simple generated shapes. Materials specific to this scene are copies in `Assets/CampaignRedesign/LarynxLabyrinth`; shared originals are untouched.

## Objectives

Get ashore → read the yard register → inspect D-17 → holding unit → transfer order → lockdown → south pier → board the launch.

- The register can be read only after the two clerks have been overheard and have left.
- Taking the order supersedes the west exit with the south pier (`MissionComplication`). The search is scripted and is not a detection.
- Optional: stores ledger, west shore escape. D-11 and D-71 are ordinary stores: opening one loses "Correct cargo first" but does not fail the mission.
- Nine guards from the start. Two more appear after the courier scene. All eleven original guards are kept.

## Cutscenes (1:59)

| # | Scene | Plays | Length |
|---|---|---|---|
| 1 | Landfall | Mission start | 36 s |
| 2 | Not medicine | Inspecting D-17 | 12 s |
| 3 | Nineteen marks | Reaching the holding unit | 30 s |
| 4 | Every page | Taking the order | 12 s |
| 5 | The courier | Approaching the south pier | 14 s |
| 6 | Five still out there | Boarding the launch | 15 s |

Dialogue is timed subtitles. No voices are recorded or synthesised. The speaker name follows the selected character. Evidence cards stay up for nine seconds after a cutscene or Skip.

## Shared code

Optional fields that leave other missions as they were: `MissionMasteryTracker` (wrong-choice list), `EnvironmentalIntel` (hold cards through cutscenes, card time). `CampaignReadabilityCues` exposes two helpers to other editor scripts. New and used only here: `LarynxIsland`, `MissionOccluders` (containers between the camera and the player drop to a low outline; colliders and guard sight do not change).

## Validation

Write a command to `Library/LarynxReconstruction.request` with the Editor open: `build`, `validate`, `capture`, `capture-scenes`, `story-playtest`, `replay-playtest`, `failure-playtest`, `patrol-playtest`, `sight-playtest`, `speed-playtest`. `build` starts from the pre-redesign scene saved in `Library/LarynxRecovery` and refuses to run if the scene was edited since the last build.

Results are in `edit-validation.txt` and `runtime-*.txt`. Play tests use a temporary save profile, an automatic player, and paused guards except in the patrol and sight tests.

## Time against the 15-minute cap

- Cutscenes: 1:59, measured.
- Gameplay: the automatic player, walking straight between objectives with guards paused, took 3:15. That is a lower bound. A first clear by a person has not been measured, so the 12–13 minute target is **not confirmed**.

## Known limits

- No device or build test. Editor frame time was about 15–19 ms in normal play.
- Final human pacing and difficulty need a person to play it.

## Night look

Matched to GENESIS OF BREATH and WINDPIPE SURREAL: cool moonlight, cool dark ambient light, neutral grey fog halfway between the two (density 0.008, as the project owner set here) and amber work lights. `Larynx cloud sky.mat` draws two drifting cloud layers that fade into the fog at the horizon. The moon carries a soft cloud-shadow cookie, moved by `CloudShadowDrift`. `Larynx grade.asset` adds a little contrast, cool shadows with warm highlights, a light vignette and a small bloom. None of this has been measured on a phone.

## Island cliffs

The ground is a thin slab about eight metres above the sea. `LarynxCliffs` follows its real outline down into the water in layers: topsoil, clay, rock, dark rock and wet rock, with ledges, boulders and a waterline. It has no collision and does not change navigation.

## Boats

Both boats are at scale 1.7 (were 3.5), which matches the 2.97-unit characters. The opening shot and the three shots of the last cutscene are set from the boats' positions. Each boat has a small deck lamp.

The `atmosphere` command applies all of this without rebuilding the level.
