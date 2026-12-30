# VEILED SURGE (mission 14)

Built from section 14 of the Campaign Redesign Master Document. Scene: `Assets/Scenes/VEILED SURGE.unity`. The scene as it was before is kept unchanged as `VEILED SURGE (Original).unity`, outside the build list.

## How it plays

The first cutscene has no Skip button, and the space key does not leave it. It opens outside the fence:

- The player and a guard run at each other for 4 seconds: seen from the front, over the shoulder, then from the side as they meet. A line at the bottom says what the button wants.
- The guard steps in and lands two punches. The fists meet the jaw in the frame with the sound (0 to 0.03 m off), the head and body answer each blow, and the player gets a guard up between them. The player answers with a spin kick (press STRIKE). The first STRIKE comes 5.5 seconds after the start.
- The second guard runs in. A kick spins him round, the player runs up behind and gets an arm round his neck. HOLD has to stay pressed until the ring is full.
- The third runs in for the last move (press STRIKE).

The ground they run over is a small settlement outside the fence: shacks and tents, a burnt truck and wrecks, crates and barrels along the fence, a road post, power poles with wires, trees, dry bushes and grass, with sand, gravel, oil, ash, boot prints and tyre tracks on the ground. Birds take off as the player runs past and others circle, bushes roll in the wind, flags and fires move, smoke rises, and a truck drives to the gate. All moving parts are gone when the fight ends. They are only a look: nothing there can be used.

A missed STRIKE, or letting go of HOLD, fails the mission: the guard hits back, the player goes down, and the failure screen says which button was missed. Retry starts again with the run. The three guards do not count as kills, so an unseen run stays possible.

Then:

1. Get the doors open. No container opens before both are done:
   - Take the keys off the duty officer near the tower, from behind. A takedown works too.
   - Switch off three alarm boxes: tower, barracks and warehouse.
2. Find the container with the records. Two signs, in any order:
   - Loading list, west end of the lane: listen to the guard at the west gate, then take the key from the barracks.
   - Power board, east end of the lane: clean the generator's filter, carry a can of fuel to it, and start it.
3. Only door 16 fits both signs. A wrong door shows ordinary cargo and makes a noise.
4. Search six shelves and open the record. Three pages, then the Commander's order and the refusal. The game saves.
5. The tower light comes on and five guards arrive. Get to the east end of the lane or behind the north row, and stay unseen for 5 seconds.
6. Take a field radio and listen to the team from the dark.
7. In any order: search vehicles until the wire cutter turns up in the fourth, pull the fuses of the runway lights on both sides (the runway then really is dark), and jam the radio at the mast.
8. Cut the wire in the north-west and leave, through the bush or by the hangars.

There are 14 guards on patrol and 5 more after the refusal, 19 in all. Before there were 8 and 3.

Guards see 10 units in the light and 5 in the dark. G2 and T1 carry torches and always see 10. The second copy at the scanner is optional.

## Measured on 30 December 2026, in the Unity editor

| What | Result |
|---|---|
| One clean pass by a script that knows the way | 14:28, plus 1:07 of cutscenes and 13 seconds of run and fight: about 15:50 in all |
| Estimated first clear by a person | about 19 minutes (not timed with a person) |
| Shortest safe gap at any checked place | 12 s, at the tower (at least 8 s was asked for) |
| Search team at the archive | 27 s after the refusal (25 s was asked for) |
| Tower light | first moves after 10 s, one loop 46 s |
| Opening | 4 s of running, then a fight of 8.9 s when the buttons are pressed in time (under 9 s was asked for) |
| Triangles drawn | 61,000 to 145,000, at 109 to 267 draw calls |

The estimate uses the same ratio between a script and a person as ALVEOLI ABYSS. That ratio is itself an estimate.

## Different from the document

- The listening, key, generator, shelves, field radio, vehicles and wire are new. The document's own steps are far shorter than 17 minutes.
- The opening fight is new. It was asked for on 30 December 2026.
- There are more guards than the document has (it asks for no extra ones). More enemies were asked for on 30 December 2026.
- Door 16 no longer opens at any time. The keys and the three alarm boxes come first, so that the level is long enough.
- The alarm boxes, the fuel, the runway lights and the radio mast are new, for the same reason.
- Guards pause 10 s at each end, the top of the range in the document.
- Body spot 3 moved from (149, 24) to (149, 20), because the generator stands there.
- The fog keeps the grey `#4B4E55` set for all levels, so the distance is greyer than in the reference pictures.
- The mission is in the catalog as LTA_014 but is not released, and the scene is not switched on in the build list.

## Not tested

- Frame rate and readability on a phone.
- A normal first clear by a person.
- Voices: the lines are timed subtitles until recordings are supplied.

## Shared parts that changed

- Dirt, tyre marks, paint and light patches in this level now lie at most 2.5 cm above the ground. They were up to 7.5 cm above it and covered the boots.
- What guards see is no longer drawn on the ground. It is drawn on the minimap and the large map: blue while calm, yellow while unsure, red once he has seen the player. How far guards see has not changed. This applies to every level.
- The minimap is 1.5 times nearer (27 m from middle to edge) in every level, so that these areas can be read. Guard markers are a little smaller.
- `TakedownContact` can fit the sleeper choke in a cutscene. In play it works as before.
- `MissionCinematicController` can play a fight before an opening, fail the mission when that fight is lost, and leave out the Skip button. Other levels do not use this and keep their Skip button.
- `LightZone`, `MissionClosingSequence`, `MissionInteractionPrompt` and `EnvironmentalIntel` have new settings. Other levels do not use them.
- Six light materials of VISIONS & VAPOUR now store their glow setting in the way Unity keeps. Before, Unity could reset it on its own.

## Where it is made

- Level and mission: `Assets/Editor/VeiledReconstruction*.cs`
- Rules in the game: `OpeningFight`, `FightScenery`, `VeiledSite`, `AirfieldWork` and `SearchlightSweep` in `Assets/Scripts/Missions`
- Test results and pictures: `Docs/CampaignRedesign/Evidence/veiled-surge`
