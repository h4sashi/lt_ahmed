# VEIL OF MIST (mission 15)

Built from section 15 of the Campaign Redesign Master Document. Scene: `Assets/Scenes/VEIL OF MIST.unity`. The scene as it was before is kept unchanged as `VEIL OF MIST (Original).unity`, outside the build list.

## How it plays

The radio is dead. There is no arrow, no distance and no marker on the map. The player finds the way through an empty town in the fog by three lights:

1. Red, on the water tower at (56, 13). It blinks slowly.
2. Amber, on the broken end of the raised road at (110, 45). It blinks in pairs. The game saves after the armoured car has passed.
3. Across the main road, where the armoured car drives.
4. Green, at the petrol station at (152, 71). It stays on. Yaaz gives the arrivals sheet and the coordinates.
5. Out by the north end of 1st Street.

The signal log on 3rd Street is optional.

- Guards see 7 units in the fog. They see 10 in the car's headlights, and always 10 when they carry a torch (G1 and G11).
- The car stops and calls the two nearest guards when the player stands in its headlights for 0.8 seconds. Parked cars, slabs and barriers give cover.
- A player who is lost for 90 seconds gets one gentle turn of the camera, without words.
- When the player is Yaaz, a stand-in called SOURCE takes that part in the meeting, and the papers say so.

There are 11 guards.

## Measured on 30 December 2026, in the Unity editor

| What | Result |
|---|---|
| One clean pass by a script that knows the way, with the log | 2:13 (508 units: 98 s walking, 36 s waiting), plus 1:01 of cutscenes |
| Target in the document | 17:00, or 18:00 with the log |
| First clear by a person | not timed |
| Safe gap at the crossing after the car has passed | 31 to 34 s (at least 12 s was asked for) |
| Longest time the car blocks the crossing | 5.9 s |
| Shortest safe gap at any checked place | 14 s, on the south street (at least 8 s was asked for) |
| Real lights | 3 at once (at most 4 were asked for) |

**The length needs a decision after a first playtest.** The script knows the way and never searches. Most of the document's 17 minutes is meant to be spent finding the lights and watching patrols, and only a person can show how long that takes. The document says to lengthen the guard pauses first if a normal first clear is under 16 minutes.

## Different from the document

- What guards see is drawn on the minimap and the large map, not on the ground. That was asked for in all levels on 30 December 2026.
- The gameplay camera sees only about 31 units ahead, so a light 60 units away is off the screen. A soft glow in its colour at the edge of the screen shows its direction instead.
- The fog keeps the grey `#4B4E55` set for all levels.
- The mission is in the catalog as LTA_015 but is not released, and the scene is not switched on in the build list, as before.

## Not tested

- Three people who have not seen the level finding the lights without help.
- The fog on a mid-range phone. If it drops below 30 frames per second, remove the sheets of mist first and keep the distance fog.
- A normal first clear by a person.
- Voices: the lines are timed subtitles until recordings are supplied.

## Shared parts that changed

- `PlayerCameraOrbit` can turn the camera gently towards a point (`Guide`).
- `MissionFlowController` has an `unmarked` setting that hides the arrow, the route and the map markers. `TacticalMapView` follows it. Other levels do not use either.

## Where it is made

- Level and mission: `Assets/Editor/MistReconstruction*.cs`
- Rules in the game: `ArmouredCar` and `MistSite` in `Assets/Scripts/Missions`
- Test results and pictures: `Docs/CampaignRedesign/Evidence/veil-of-mist`
