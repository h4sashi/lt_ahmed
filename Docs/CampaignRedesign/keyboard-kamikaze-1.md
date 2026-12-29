# KEYBOARD KAMIKAZE 1: build record

**Status:** first pass, 27 December 2026. Not accepted yet; see "Still open".

**Design:** `Keyboard_Kamikaze_1_Level_Design.md` and the four pictures in `Evidence/keyboard-kamikaze-1/`.

## Before anything was changed

The signals campus is kept as `Assets/Scenes/KEYBOARD KAMIKAZE 1 (Campus).unity`, outside the build list. It is a byte copy of the scene as it was. The mission scene keeps its GUID, campaign entry, player, managers and menus.

`Assets/Editor/CampusLevelBuilder.cs` still targets the mission scene. Its menu command would build the campus over this design, so do not run it without changing `Target` first.

## What is built

| Part | Where |
| --- | --- |
| Jungle, river, waterfall, plane, wreckage, camp, north glade, light | `Assets/Editor/KeyboardReconstructionWorld.cs` |
| Eleven guards, objectives, seven cutscenes, evidence cards, play tests | `Assets/Editor/KeyboardReconstructionMission.cs` |
| Ground art: grass, soil, torn earth and stone textures, decals, boot prints, truck tracks | `Assets/Editor/KeyboardReconstructionDecals.cs` |
| Helpers shared by both | `Assets/Editor/KeyboardReconstructionKit.cs` |
| Generator, three light steps, terminal, archive pages, copy, send, inspection | `Assets/Scripts/Missions/KeyboardStation.cs` |
| The private copy as a story fact for missions 14 and 21 | `Assets/Scripts/Missions/StoryFacts.cs` |
| Player can face east while the camera looks north, off by default | `Assets/Scripts/PlayerScript.cs` (`startingCameraHeading`) |

Build command: write `build` into `Library/KeyboardReconstruction.request` while the editor is open. Every build restarts from the campus scene and stops if someone else changed the mission scene.

## Decisions

- Walkable ground exists only along the paths and in the clearings. The river has none except the south stones, the plane and the north stones, so nothing else can join the banks.
- The plane is one model cut into roof, low walls and two wings. Each part fades by itself for the camera.
- "Hold for 3 seconds" starts with the START GENERATOR button, then counts while the player stays beside it.
- Ground decals are flat cards sharing one picture (3,654 cards in 17 meshes), without collision or shadows. None uses bright orange, which belongs to the cable.
- Fog, camera background and near clip are the values set by hand in the editor on 28 December 2026 (grey 168, exponential squared, 0.01; black; 0.15). The builder uses the same values.
- The minimap uses the same camera settings as every other level (size 40.6, floor and markers only), and fog is switched off while any level's minimap is drawn.
- Cutscene actors are kept on the ground by their real boot soles (`MissionCinematicGrounding`), measured once per character.
- Guards see 9 units at 80 degrees. The camera uses distance 18.5, pitch 55, field of view 58.

## Checked (28 December 2026, Unity editor, automated play tests)

| Test | Result |
| --- | --- |
| Story: stones, generator, three light steps, terminal, archive, no sending before the copy, copy kept as a story fact, retry, inspection by G11, second dataset, ending without a takedown | 25 checks pass |
| Guards: all eleven walk, G2 waits at first, G5, G6 and G7 go to the generator, G7 stays, G5 and G6 go home | 5 checks pass |
| Opening cutscene hands over to play | 1 check passes, run before the last palms were moved |

The guard test found a fault in the shared `Assets/Scripts/NPCcontroller.cs`: a guard pushed off his stop by another guard froze there for good. It is fixed for every level. After the fix, only this level and ARCANE BREEZE were tested again.

The tests move the player between places. They do not show how long the mission takes or how hard it feels.

## Still open

- Not played by hand from start to finish; real mission time unknown.
- Not measured on a phone.
- The tests ran as Dial. Cutscenes with other characters, including the stand-in when the player is Kairo, are unchecked.
- Being seen, chased, and hiding a body are not tested in this level.
- Radio and dialogue are subtitles only; no voice lines are recorded.
