# VEIN VOYAGE (mission 17)

Built from the VEIN VOYAGE design document and its pictures, with the Cold State Train Kit. Scene: `Assets/Scenes/VEIN VOYAGE.unity`. The scene as it was before is kept unchanged as `VEIN VOYAGE (Original).unity`, outside the build list.

## How it plays

A rail yard at night, then a moving goods train.

In the yard:

1. Take the first shipment record from Octane's launch.
2. Take the signal key at the water tower.
3. Mend the signal wire in two places (2 × 16 seconds).
4. Turn the signal green in the signal box.
5. Fill the engine tank at the water tower (50 seconds).
6. Search three crates at the goods shed (3 × 13 seconds), then take the second record.
7. Set the points (26 seconds).
8. Take away three wheel blocks (3 × 14 seconds).
9. Climb on. The train leaves.

On the train:

10. Take the padlock key, then the third record from wagon D-17.
11. Cut the alarm wire, open the office safe (45 seconds) and take the route ledger. Two more guards arrive, the train is over the river, and the game saves.
12. Let the air out of the brakes at three valves (3 × 18 seconds).
13. Undo two safety chains (2 × 14 seconds).
14. Pull the pin. The last wagon stays behind.

The extra cargo record is optional.

- A long job goes on only while the player stands near it. Walking away keeps what is done.
- Some jobs are loud. The nearest guard comes to look, and the player has to hide.
- The pin cannot be pulled while a guard sees the player.

The long jobs (3, 5, the crates in 6, 7, 8, the safe in 11, two of the three valves in 12, and 13) are not in the document. They were asked for, to bring the mission to about 21 minutes.

## Measured on 1 January 2027, in the Unity editor

| What | Result |
|---|---|
| One clean pass by a script that knows the way, with the extra record | 13:24, plus 1:00 of cutscenes |
| The same pass before the long jobs were added | 3:50 |
| Time asked for | 21 minutes |
| First clear by a person | not timed |
| Story, retry and every step | 130 checks pass |
| Patrols, safe gaps, walls | 11 checks pass |
| All cutscenes as Ahmed | 44 checks pass |
| Cutscenes as Switch and Octane | 30 checks each, before the long jobs were added |

The script never searches, never studies a patrol and is never caught, so a person needs longer. Whether it comes to 21 minutes needs a playtest.

## Different from the document

- What guards see is drawn on the minimap and the large map, not on the ground. That was asked for in all levels on 30 December 2026.
- The fog keeps the grey `#4B4E55` set for all levels.
- The mission is in the catalog but not released, and the scene is not switched on in the build list, as before.

## Not tested

- A phone: frame rate, touch and readability.
- Missions other than this one.
