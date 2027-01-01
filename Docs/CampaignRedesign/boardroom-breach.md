# BOARDROOM BREACH (mission 19)

Built from the BOARDROOM BREACH design document and its pictures. Scene: `Assets/Scenes/BOARDROOM BREACH.unity`. The scene as it was before is kept unchanged as `BOARDROOM BREACH (Original).unity`, outside the build list.

## How it plays

An old government secretariat round a courtyard, at midnight.

1. Come in through the gap in the back wall and open the kitchen door lock (20 seconds).
2. Find the meeting in the file index, in the old files room (24 seconds).
3. Reach the tea pantry.
4. Listen at the hatch, in three parts (3 × 20 seconds). A guard looks in after the first and the second part, and the player hides behind the shelves.
5. The power goes, and the generator brings back half the lights.
6. Open the iron cabinet in the director's office (32 seconds, loud), then the desk drawer (26 seconds).
7. Take the leadership records and the photograph of Rook. The game saves, the kitchen side is locked and the search begins.
8. Take the payment book in the accounts office (26 seconds).
9. Draw the bolts of the side door (22 seconds, loud).
10. Leave by the side gate.

The meeting notes in the typing pool are optional. There are 12 guards.

The lock, the file index, the separate cabinet and drawer, the payment book and the bolts are not in the document. They were added to make the mission longer, as asked for VEIN VOYAGE.

## Measured on 1 January 2027, in the Unity editor

| What | Result |
|---|---|
| One clean pass by a script that knows the way | 6:27, plus 1:03 of cutscenes |
| Time asked for in the document | 17 minutes, plus cutscenes |
| First clear by a person | not timed, needs a playtest |
| Story, retry and every step | 91 checks pass |
| Patrols, safe gaps, walls | 13 checks pass |
| Cutscenes | 25 checks pass for each of Ahmed, Rook and Octane |
| The old scene is unchanged | yes |

## Different from the document

- What guards see is drawn on the minimap and the large map, not on the ground.
- When the player plays as Rook, the line "He's alive" is not spoken.
- The generator does not hide footsteps, because guards in this game do not hear footsteps.
- The mission is in the catalog but not released, and the scene is not switched on in the build list.

## Not tested

- A phone: frame rate, touch and readability.
- Missions other than this one.
