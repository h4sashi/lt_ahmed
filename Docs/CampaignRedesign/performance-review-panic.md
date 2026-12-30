# PERFORMANCE REVIEW PANIC (mission 16)

Built from section 16 of the Campaign Redesign Master Document. Scene: `Assets/Scenes/PERFORMANCE REVIEW PANIC.unity`. The scene as it was before is kept unchanged as `PERFORMANCE REVIEW PANIC (Original).unity`, outside the build list.

## How it plays

The top floor of a government tower at night, in rain.

1. Take Rook's public file from the brown shelves in the open office.
2. Take the pass from the supervisor's desk.
3. Open the restricted room with the pass and take the custody record from the grey shelves.
4. Compare both records at the reading tables: tap “DEAD” and “ALIVE”. A wrong tap does nothing. The elevator bell rings, two more guards arrive, the elevators go dark, and the game saves.
5. Take the signed order from the copier in the print room.
6. Leave by the window cleaners' cradle.

The old roster is optional.

- Four switches each darken one room: hold for 1 second. Guards then see 5 units instead of 10. A guard comes, looks round and turns the light on again.
- G2 and G8 carry torches and always see 10.
- Glass stops people and shots, not eyes. A guard who sees the player through glass walks round it.
- The elevator only brings the player in. The west door needs the pass. The south door opens from inside.
- When the player is Rook, the papers say OPERATIVE 02.

There are 9 guards at the start and 2 more after the bell, 11 in all.

## Measured on 30 and 31 December 2026, in the Unity editor

| What | Result |
|---|---|
| One clean pass by a script that knows the way, with the roster | 1:44 (535 units: 103 s walking, 1 s waiting), plus 1:00 of cutscenes |
| Target in the document | 17:00, or 18:00 with the roster |
| First clear by a person | not timed |
| Shortest safe gap at any checked place, all rooms lit | 13 s, at the office door (at least 8 s was asked for) |
| Safe gap on the bridge | 18 s at its north end, longer elsewhere |
| Late guards come near the player's way | after 29 s (at least 20 s was asked for) |

**The length needs a decision after a first playtest.** The script knows the way, never searches and never studies a patrol. The document says to lengthen the guard pauses first if a normal first clear is under 16 minutes. A pass this short makes that likely.

## Different from the document

- What guards see is drawn on the minimap and the large map, not on the ground. That was asked for in all levels on 30 December 2026.
- The document says to tap the line that does not match. Both lines have to be tapped, one on each paper.
- A guard at the far end of a room runs the first part of the way to the switch, so that the light is back in about 20 seconds.
- The fog keeps the grey `#4B4E55` set for all levels, thin enough for the city to show.
- The mission is in the catalog as LTA_016 but is not released, and the scene is not switched on in the build list, as before.

## Known

- In the stride out of the elevator in cutscene 2, the player's boots are about 7 cm above the floor for a moment. They are below the edge of the picture. That stride is checked with a limit of 8 cm; everything else with 7 cm.

## Not tested

- Frame rate and readability on a phone.
- A normal first clear by a person.
- Voices: the line is a timed subtitle until a recording is supplied.

## Shared parts that changed

- Unity layer 17 is now called `Glass`.
- `Weapon` does no damage through a collider on that layer, and `NPCController` goes round it instead of shooting. Other levels have nothing on that layer, so nothing changes there.

## Where it is made

- Level and mission: `Assets/Editor/PanicReconstruction*.cs`
- Rules in the game: `PanicSite`, `RoomLightSwitch` and `SlidingDoor` in `Assets/Scripts/Missions`
- Test results and pictures: `Docs/CampaignRedesign/Evidence/performance-review-panic`
