# MEMO MELTDOWN — the records purge

Mission 05, built from `Docs/Cold_State_Campaign_Redesign_Master.md` (section 05, revision of 23 December 2026) and three approved images: [overview](Evidence/memo-meltdown/approved-overview.png), [map](Evidence/memo-meltdown/approved-map.png), [cutscenes](Evidence/memo-meltdown/approved-cutscenes.png). The fourth image the document mentions, the gameplay view, was not supplied.

Branch `codex/cold-state-campaign-redesign`, base `0f7369d4`. Scene `Assets/Scenes/MEMO MELTDOWN.unity`, GUID `fc7f96e3d8b1449ce84477ed112d8150`, catalog ID `LTA_005`, order 5, all unchanged. Unity 6000.2.6f2.

## World

- World positions are the brief's local X and Z: the building's south-west corner is at the origin.
- `LowPolyOfficeInterior` shells at scale 3, walls 9 high. Furniture is sized to the 2.97-unit characters.
- West half: break room, lobby, administrative floor, director's office, meeting room. East half: records, mail hall, storeroom, copy room. The glass corridor joins them; the fenced burn yard leads to the car.
- Seventeen doors: the ten listed in the brief, plus seven open ones inside the west half and into the corridor. Locked doors are solid and cut the navigation mesh.
- The street is closed east of the mail hall, so the yard gate cannot be reached from outside.
- The old rooms are kept, inactive, under `Legacy Memo objects / preserved`. Materials specific to this scene are in `Assets/CampaignRedesign/MemoMeltdown`; shared originals are untouched.

## Objectives

Get inside → director's index → records room (the door seals) → another way in → correspondence → escape by car.

- The records door asks for the file until the index has been read. Visiting early changes nothing.
- The seal supersedes "Enter by the corridor door" through `MissionComplication`. It is scripted and is not a detection.
- Optional: backup copy (35 seconds of copying) and the storeroom escape.

## Purge clock

`MemoPurge` is new and used only in this scene. 8:30 from the moment control returns after cutscene 4. It stops when the correspondence is taken, and pauses in cutscenes, on evidence cards and in the pause menu. Warnings at 3:00, 1:00 and 0:30. Rows A, B and C empty in order; row D is never emptied. Running out calls `TryFailMission("The records were destroyed.")`.

## Guards

Twelve original guards. G1 to G10 patrol from the start; G11 and G12 join at the seal. G2, G3, G6 and G8 walk to their new posts, and G2 enters the corridor by its south end. Every route is a straight line or one loop, clear of objects and shared with nobody.

## Cutscenes (1:04)

| # | Scene | Plays | Length |
|---|---|---|---|
| 1 | The burn yard | Mission start | 10 s |
| 2 | The originals | Follows 1 | 10 s |
| 3 | The side door | Follows 2 | 10 s |
| 4 | Sealed | Reaching the records door | 12 s |
| 5 | What it says | Taking the correspondence | 10 s |
| 6 | No signature | Reaching the car | 12 s |

Dialogue is timed subtitles. No voices are recorded or synthesised. The index, the correspondence and the missing signature page each have an evidence card that survives Skip.

## Shared code

Additive only: `NPCController.StartRoute` (give a living guard a new route) and an optional extra line in `MissionMasteryTracker`. Other missions do not use either.

## Validation

Write a command to `Library/MemoReconstruction.request` with the Editor open: `build`, `validate`, `capture`, `capture-scenes`, `look`, or one of `story-`, `replay-`, `clock-`, `failure-`, `sight-`, `patrol-`, `shift-`, `gaps-playtest`. `build` starts from the pre-redesign scene saved in `Library/MemoRecovery` and refuses to run if the scene was edited since the last build.

Results on the final scene, 23 December 2026 (`edit-validation.txt`, `runtime-*.txt`). Play tests use a temporary save profile and an automatic player; guards are paused except in the patrol, shift, gaps and sight tests.

| Test | Result |
|---|---|
| Scene checks (doors, routes, hiding places, lines, lengths) | 21 passed |
| Story, every cutscene played | 71 passed |
| Replay: lobby entry, backup, storeroom, every cutscene skipped | 39 passed |
| Purge clock, warnings, failure, retry | 17 passed |
| Failure during cutscenes, and death | 10 passed |
| Patrols | 9 passed |
| Guard shift, including ten seconds unseen after cutscene 4 | 14 passed |
| Safe gaps | 5 passed |
| Guard sight past shelves, walls, containers | 7 passed |

LARYNX LABYRINTH was run again because of the shared code: scene checks, story (70) and patrols (19) pass. WINDPIPE SURREAL was not run again.

## Safe gaps

Longest unwatched time at each required crossing, over 75 seconds: at least 23 s before the seal, at least 11 s after it (shortest: the mail hall). G2 stands in the corridor itself after the seal, as the brief places him, and leaves only 5 s there. The way past him is the office floor and the lobby, which are unwatched.

## Time

- Cutscenes: 1:04, from the timelines.
- Gameplay: the automatic player, walking straight between objectives with guards paused, took 3:06 without the backup (7:30 left on the purge clock when the correspondence was taken) and 3:39 with the backup and storeroom route. These are lower bounds.
- A first clear by a person has not been measured, so the 14 to 15 minute target and the 8:30 clock are **not confirmed**.

## Known limits

- No device or build test. One corridor view drew 556 batches and 182,000 triangles in the Editor.
- The mission picture on the complete and failed screens still shows the old office.
- The approved overview is brighter; the scene follows the darker night look of the earlier missions.
