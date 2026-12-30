# VISIONS & VAPOUR (mission 13)

Built from section 13 of the Campaign Redesign Master Document. Scene: `Assets/Scenes/VISIONS & VAPOUR.unity`. The scene as it was before is kept unchanged as `VISIONS & VAPOUR (Original).unity`, outside the build list.

## How it plays

1. Listen to the guard on the road. The radio names the three places.
2. Find the three clues, in any order. Each has some work in front of it:
   - Duty sheet: search the six beds in the hangar.
   - Burned order: fetch a can, fill it at the water tank, put out the barrel, and gather six loose pages.
   - Photograph: switch on three power boxes and find the shutter key in the office.
3. The game saves. Put the three clues in order on the board. A wrong order can always be tried again.
4. The clearing team comes to the building. Leave by the south, north or east door.
5. Cut the truck's cable, silence the radio, open the lock and leave by the east gate.

Guards see 10 units in the light and 5 in the dark. G3 and G9 carry torches and always see 10. Four lamps can be switched off. Steam blocks sight for 5 seconds at a time. None of this is needed to finish.

## Measured on 30 December 2026, in the Unity editor

| What | Result |
|---|---|
| One clean pass by a script that knows the way | 11:22, plus 1:04 of cutscenes |
| Estimated first clear by a person | about 15:30 to 17:15 (not timed with a person) |
| Shortest safe gap found at any checked place | 15 s (at least 8 s was asked for) |
| First of the clearing team inside | 17 s after the horn (at least 10 s was asked for) |
| Triangles drawn, before the extra work was added | 34,000 to 147,000, at 68 to 169 draw calls |

The estimate uses the same ratio between a script and a person as ALVEOLI ABYSS. That ratio is itself an estimate.

## Different from the document

- The work before each clue and before the gate is new. Without it a clean pass took 2:05.
- The lamps, the guards' number and the three clue places are as written. Body spot 2 moved from (90, 78) to (93.5, 72.6), because the big tank stands there.
- The board stands on legs, so it stays when the wall behind it fades.
- The barrel with the order goes out when the player puts water on it. The yard stays lit by the others.
- The mission is in the catalog as LTA_013 but is not released, and the scene is not switched on in the build list.

## Not tested

- Frame rate and readability on a phone.
- A normal first clear by a person.
- A body found in the dark raising the alarm.

## Open question in the text

If the player chooses Rook, he says "The tower. He was on the island." about the person who scratched it. That may be Rook himself.

## Where it is made

- Level and mission: `Assets/Editor/VisionsReconstruction*.cs`
- Rules in the game: `VisionsSite`, `SiteWork`, `IncidentBoard`, `MissionLightRules`, `LightZone`, `PlayerVisibility` and `SteamLeak` in `Assets/Scripts/Missions`
- Test results and pictures: `Docs/CampaignRedesign/Evidence/visions-and-vapour`
