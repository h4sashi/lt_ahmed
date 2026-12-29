# SILENT WHIRLWIND: build record

**Status:** second pass, 27 December 2026. Not accepted yet; see "Still open".

**Look:** green forest at midnight, from the New Look pictures of 26 December. They are newer than the red and gold forest of 24 December in the master document. `Autumn` in `WhirlwindReconstructionWorld.cs` switches the crowns and leaves back.
**Layout:** the map and tables of section 09.

## What is built

| Part | Where |
| --- | --- |
| Forest, three clearings, footpaths, road, six hides, 12 leaf drifts, moonlight | `Assets/Editor/WhirlwindReconstructionWorld.cs` |
| Twelve guards, objectives, seven cutscenes, evidence cards, mastery | `Assets/Editor/WhirlwindReconstructionMission.cs` |
| Binoculars, watched events, wind, leaves, truck, being seen | `Assets/Scripts/Missions/WhirlwindWatch.cs` |
| Ground decals, tyre marks, surface textures (all painted by code) | `Assets/Editor/WhirlwindReconstructionDecals.cs` |
| Tyre marks, wheels and dust behind a moving vehicle | `Assets/Scripts/Missions/VehicleTracks.cs` |
| The walk in the opening: pace, planted feet, camera 45 degrees in front | `Assets/Scripts/Missions/CinematicWalk.cs` |
| Guards who carry boxes (G1) and beds (G9) by hand | `Assets/Scripts/Missions/LoadCarrier.cs` |
| Camera swings round the player after the opening, off by default | `Assets/Scripts/PlayerCameraOrbit.cs`, `MissionCinematicController.cs` (`handoverAroundPlayer`) |
| One-second recognition delay, off by default | `Assets/FOV/Scripts/FieldOfView.cs` (`recognitionDelay`) |
| Three saves instead of one, off by default | `Assets/Scripts/Missions/MissionCheckpoint.cs` (`laterSaves`) |

The town of the old level is kept in the scene, switched off, under "Legacy Silent Whirlwind objects / preserved". The scene keeps its GUID.

## The walk clip

`H2H_Stealth_WalkForward_rm` has its forward travel baked into the pose. Halfway through a step the body sinks 0.41 units under the floor and moves 0.22 sideways; the root itself stays at zero. The opening and the player's `Walk` state (`Assets/Animation/playerAnim.controller`, every mission) now use the in-place clip `H2H_Stealth_WalkForward`, which has the same steps. Cutscenes of other missions still hold the old clip.

## Places moved from the table

| What | Table | Built | Why |
| --- | --- | --- | --- |
| G7 | (104.6, 46.4) | (108.6, 48.8) | The truck stops at (103, 44.8) and is 5 units wide |
| G8 | (84, 60.6) to (99, 50) | (86.2, 64.5) to (95.4, 66.6) | Beside the road, clear of the truck |
| Body hiding spots | on or beside a footpath | up to 3.4 units off it | They stood on the path |

## Checked in the Unity editor (27 December 2026)

- The mission can be finished from start to car without a takedown. Drivers moved the player between the hides and set most of the ring; nobody has played it through by hand.
- All six hides see their event and the detail to tap. Ring progress is kept after stopping.
- Three saves are taken. Continue was tested from the third one only: truck, beds and position come back, and the opening is skipped.
- Half a second in sight is a warning; about a second fails the mission with "You were seen." The bar over the guard fills during that second.
- Ten guards keep walking and never meet. A patrol comes by each hide every 13 to 22 seconds.

- The opening walk: 1.56 units a second, the planted foot still, soles within 0.03 of the ground, camera 45 degrees off the front.
- G1 carries the boxes and G9 the beds, hands on the load, rifle against the back, round the truck and not through it; through the binoculars only their own button is on the screen.

## Still open

- The patrol and being-seen checks were not repeated after the truck became an obstacle.
- In play the player moves at up to 5.2 units a second (capped in `PlayerScript.TopSpeed` for every scene); the walk clip covers about 1.6, so the feet still slide at full speed.

- Measured play time against the 17-minute plan.
- Continue from saves 1 and 2; silent leaves during a gust; body hiding spots; losing the truck; a noise or a found body alone not failing the mission.
- Playing as Kenji (stand-in and `STRANGER`) and as a third operative.
- A regression run of the other missions: sight and the single save share changed code, off by default.
- A test on a phone.
