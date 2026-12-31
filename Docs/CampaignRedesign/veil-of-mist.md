# VEIL OF MIST (mission 15)

Built from section 15 of the Campaign Redesign Master Document. Scene: `Assets/Scenes/VEIL OF MIST.unity`. The scene as it was before is kept unchanged as `VEIL OF MIST (Original).unity`, outside the build list.

## How it plays

The radio is dead. The player finds the way through a dark town in the fog by three lights, and restores its power on the way. Only a few civilians are still in the streets, besides the soldiers. The heading names the street of the next task. There is no arrow, no distance and no marker on the map: the player explores. A task has a gold ring and a beacon that show only once the player is near enough to see the place.

1. Red, on the water tower at (56, 13). It blinks slowly.
2. Shut the valve on the east side of the tower (hold 4 seconds). The water stops running into the fuse box.
3. Take the tool box at the tap and repair the fuse box where South street meets 2nd Street (hold 5 seconds). The valve and the tool box can be done in either order. A player who comes to a task too early is told what to do first.
4. Amber, on the broken end of the raised road at (110, 45). It blinks in pairs. The game saves after the armoured car has passed.
5. Cut the wires of the alarm box beside the main road (hold 5 seconds). From then on the armoured car calls one guard, not two.
6. Across the main road, where the armoured car drives.
7. Take the fuel can behind the van in North street and fill the generator at the station (hold 6 seconds).
8. Green, at the petrol station at (152, 71). It stays on. Yaaz gives the arrivals sheet and the coordinates. The game saves again.
9. Look for signs of the five: food tickets at the empty stall in North street (hold 4 seconds), then the register at the school (hold 3 seconds).
10. Out by the north end of 1st Street.

The signal log on 3rd Street is optional.

- Guards see 7 units in the fog. They see 10 in the car's headlights, and always 10 when they carry a torch (G1 and G11).
- The car stops and calls the two nearest guards when the player stands in its headlights for 0.8 seconds. Parked cars, slabs and barriers give cover.
- A player who is lost for 90 seconds gets one gentle turn of the camera, without words.
- When the player is Yaaz, a stand-in called SOURCE takes that part in the meeting, and the papers say so.

There are 11 guards. Five patrols keep to one side of their street, so that they do not stand in front of the traffic.

Six army vehicles (light armoured cars and pickups with a gun) search four streets, one way each: South street, 2nd Street, 3rd Street and North street. They look for the player:

- Standing in their headlights for one second gives the player away. The vehicle stops for 5 seconds and the nearest guard comes to look. Guards also see their full 10 units in that light. It reaches exactly as far as it is drawn, and walls and wrecks give cover.
- For 15 seconds after that, or while a guard sees the player, all of them drive 35 percent faster.
- They do not shoot, do not leave their street, and stop before the player, soldiers and each other. They cross the main road only when the big armoured car is far away.
- They find nobody in the first 10 seconds.

Fifteen civilians stand, talk or walk slowly on the pavements (six models from `Assets/Model/Ahmed New Models/Civilian`, `StreetPeople`):

- When a guard fires at the player, every civilian within 28 units of the guard or the player runs away from the shots.
- They are gone once they have run 10 units and are off the screen, and stay away until the mission is started again or continued from a save.
- They cannot be attacked, they do not call guards, and they never fail the mission. Vehicles stop for them.

The parked cars are burnt-out wrecks.

## Measured on 30 December 2026, in the Unity editor

| What | Result |
|---|---|
| One clean pass by a script that knows the way, with the log and all tasks (31 December) | 2:33 (602 units: 117 s walking, 13 s waiting, 24 s of tasks), plus 1:01 of cutscenes |
| Target in the document | 17:00, or 18:00 with the log |
| First clear by a person | not timed |
| Safe gap at the crossing after the car has passed | 31 to 34 s (at least 12 s was asked for) |
| Longest time the car blocks the crossing | 5.9 s |
| Shortest safe gap at any checked place | 14 s, on the south street (at least 8 s was asked for) |
| Real lights | 3 at once (at most 4 were asked for) |

**The length needs a decision after a first playtest.** The script knows the way and never searches. Most of the document's 17 minutes is meant to be spent finding the lights and watching patrols, and only a person can show how long that takes. The document says to lengthen the guard pauses first if a normal first clear is under 16 minutes.

## Different from the document

- The document has five steps. The eight tasks, the army vehicles and the much darker light were asked for on 31 December 2026. Townspeople were tried and taken out again the same day, and came back later with the project's own civilian models. The fog keeps its set colour, but the picture is darkened as a whole, so it looks darker too.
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
- Rules in the game: `ArmouredCar`, `MistSite` and `TownLife` in `Assets/Scripts/Missions`
- Test results and pictures: `Docs/CampaignRedesign/Evidence/veil-of-mist`
