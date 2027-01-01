# BOARDROOM BREACH (mission 19): level design

Cold State | Sleepy Sailor Interactive | Taken from the Campaign Redesign Master Document on 31 December 2026

This file holds the full BOARDROOM BREACH design and the shared rules it depends on. The section numbers are those of the master document. If the two ever differ, the master document wins.

### 19. BOARDROOM BREACH

**Invocation:** `Redesign BOARDROOM BREACH following the Campaign Redesign Master Document.`

**Target:** 17 minutes of gameplay for a normal first clear, plus 1:03 of cutscenes. One checkpoint (section 6.0). | Directorate leadership.

**Story in one paragraph:** The meeting card from the cache named a place: the boardroom. It is in an old government secretariat, a long low building with verandas, a courtyard and a mango tree. The black cars arrive at midnight. Ahmed comes in at the back, past the generator house and the kitchen, and ends up in the tea pantry, where a small serving hatch opens onto the boardroom. Through it he hears the people who signed for D-17 agree that it never happened. They will burn the records tonight and move the prisoners. Then the power goes, as it so often does, and the generator brings back only half the lights. In the director's office Ahmed finds what they were about to burn: a transfer slip with Rook's name on it, and a photograph of Rook alive, taken the day before, standing beside a scratched tower and rows of marks. He is being held at a place called RIBCAGE. Ahmed cannot go out the way he came, because the kitchen is being locked. He leaves through the offices, and stands under a street light outside with the photograph in his hand.

- **World redesign:** one single-storey government building around an open courtyard, inside a walled compound. Red cement floors, cream walls with a green base, louvre windows with iron bars, ceiling fans, verandas with square columns. A car park, a generator house, a water tank and staff quarters outside.
- **Tone:** ordinary and cold. The frightening thing is how calm these people are. No shouting, no chase, no gunfire.
- **How it differs from its neighbours:** 16 is a modern tower at night, 18 is a yard by the water in the morning, and 20 is a fortified compound. This is an old, low, familiar building at midnight. (Changed from dusk on 31 December 2026, at Hanzo's request.)
- **Size:** the compound is about 182 by 126 units and the building 110 by 68.
- **Protect the current scene:** save a copy as `BOARDROOM BREACH (Original)`, outside the build list, before changing anything. The mission keeps its name, its place in the campaign, its unlocks and its player and manager objects.
- **Order of work:** build 13 first. This mission reuses its `PlayerVisibility`, `LightZone` and `EffectiveRadius`.
- **Images:** overview, gameplay view, layout map, cutscene sheet, evidence sheet, the power cut, and the meeting (`Boardroom_Breach_01` to `07`). Copy them to `Docs/CampaignRedesign/Evidence/boardroom-breach/` before starting.

**How this sits on the original document**

| The original section 19 said | This design |
| --- | --- |
| Watch a scripted conversation between the leaders while patrols search | Kept. Heard through the pantry hatch |
| The line “The operation never existed.” | Kept, word for word |
| Retrieve the leadership records, which include Rook's current detention transfer | Kept. In the director's office |
| A clear, dated picture of Rook alive, with the tower mark on a different wall | Kept |
| Leave before the search closes the safe route, with no timers that fail the mission | Kept. The kitchen side is locked by script, never by a clock |
| Meeting notes stay optional | Kept. In the typing pool |
| Leads to the compound where Rook is held, by fixed mission order | Kept. The slip says RIBCAGE |
| The six stages and their times | Kept. No stage added or removed |

**New in this design, for Hanzo to approve:** the old secretariat, the pantry hatch, the power cut and the generator, the lines of the conversation other than the required one, Ahmed's two words when he sees the photograph, and the ending under the street light.

**What is already in the scene, and what happens to it**

| In the current scene | Use |
| --- | --- |
| Office walls, 13 doors, desks, work chairs, shelves, storage boxes and plants | Furnish the offices, stores and typing pool |
| 27 cars and SUVs | Keep about 10, in the car park and on the east side. Remove the rest |
| 12 barracks blocks | Keep one or two as staff quarters |
| 28 guards | Use 12. Switch the others off; do not delete them |
| 10 body hiding cabinets | Use 5, at the positions below |
| 141 concrete base pieces and grass squares | Reuse for paths and lawns |
| 14 fires, 14 smoke effects and 8 radio towers | Remove. This is a quiet office, not a battlefield |
| Rain | Switch off. It is the dry season |

**The places**

| Place | Position (X, Z) | What it is |
| --- | --- | --- |
| Start | (-23, -6) | Gap in the back wall, south-west |
| Kitchen door | (20, 42) | West side |
| Hatch | (59.4, 80.4) | Tea pantry. Opens onto the boardroom |
| Boardroom | X 62 to 104, Z 70 to 88 | The player never enters it |
| Leadership records | (120.6, 75.4) | Desk in the director's office |
| Meeting notes | (36.6, 30.4) | A desk in the typing pool. Optional |
| Side door | (29.5, 20) | From the typing pool to the garden |
| Way out | (156, 4) | Small gate in the east wall |

The veranda is a ring 6 units wide around the courtyard, X 46 to 104 and Z 34 to 70. Every window has iron bars, so doors are the only way in or out. That is ordinary for such a building and also explains why the player cannot climb out.

**17-minute plan**

| # | Stage | What the player does | Budget | Notes |
| --- | --- | --- | --- | --- |
| 1 | Enter | Cross the back yard to the kitchen door | 2:00 |  |
| 2 | Reach a listening place | Go round through the kitchen, the stores and the old files to the pantry | 3:30 | New |
| 3 | Listen | Hear the conversation in three parts, and hide when a guard looks in | 2:30 |  |
| 4 | Leadership records | Cross to the director's office and find Rook's transfer | 3:30 | Saves here |
| 5 | The way back closes | Go round through the offices and the lobby | 3:00 | New |
| 6 | Exit | Along the front garden, past the drivers, to the side gate | 2:30 |  |
|  | **Gameplay total** |  | **17:00** |  |
|  | **With the meeting notes** |  | **18:00** |  |
|  | **Seven cutscenes, counted separately** |  | **1:03** |  |

- **Objective text:** “Get inside”, “Find a place to listen”, “Listen to the meeting”, “Search the director's office”, “Find another way out”, “Leave by the side gate”.

**Listening**

- The conversation has three parts of about 20 seconds. A part plays only while the player is within 3 units of the hatch. If he moves away it stops at the end of the line and waits. **Nothing can be missed.**
- After parts 1 and 2 a guard comes to look into the pantry. The player hears the steps 5 seconds before. He can step behind the shelves, (47.6, 86), or back through the door. If he is not seen, the talk goes on.
- The people in the boardroom never see the player. The hatch is not a line of sight for them.

| Part | Lines |
| --- | --- |
| 1 | Member: “Seven of us signed.” Official: “Seven of us signed for supplies.” |
| 2 | Member: “And the men?” Official: “Move them tonight. The one at RIBCAGE stays.” |
| 3, cutscene 3 | Member: “And if somebody asks?” Official: “The operation never existed.” |

- **Do not use names or titles.** They are “Member” and “Official” in subtitles. Do not show a flag, a crest or a party colour.
- **“Move them tonight” matters in 20,** where Rook says that the others were moved last night. Do not say where.
- The seven members and the speaker are civilians. They cannot be targeted.

**The power cut**

- **When:** right after part 3. It is an ordinary power cut, not sabotage, and the people in the room only sigh.
- **After it, the generator runs.** It feeds the boardroom, the lobby, the veranda and the director's office. The kitchen, stores, old files, pantry, typing pool, waiting room, accounts and the secretary's room stay dark until the mission ends.
- **In a dark room guards see half as far,** 5 units instead of 10. This is the rule from 13, with no new code: one `LightZone` for each room, and a few for the grounds.
- G8 and G12 carry torches after the cut, and always see 10 units.
- **The generator is loud.** Within 14 units of (-13, 80) footsteps are not heard.
- The player cannot switch the power on or off.
- **Outside it is dark from the start.** The back yard, the garden behind the southern hedge and the east side are dark areas: guards see 5 units there. Within 9 units of a lamp post, and between the front door and the parked cars, they see 10. The lamp posts are on the generator, so they stay on after the cut. G1 and G11 carry torches and always see 10 units.

**The way back closes**

- When the player takes the records, the kitchen door and the pantry door are locked from the inside. Cutscene 6 shows it. No guard may see the player in the first 10 seconds.
- **It is never a trap.** The way through accounts, the waiting room, the lobby and the typing pool is always open.
- Use `MissionComplication` to change the objective and the patrols.
- It is a search of the building, not an alarm. It does not count as being seen.

**The papers**

| Paper | Text | Meaning |
| --- | --- | --- |
| Decision | “D-17. NO RECORD TO BE KEPT. AGREED: 7 OF 7. BURN TONIGHT” | The leaders knew, and lied together |
| Transfer slip | “NAME: ROOK. TO: RIBCAGE. MOVED: 24 DAYS AGO. CONDITION: ALIVE” | Where he is now |
| Photograph, dated yesterday | Rook against a wall, with the tower and rows of marks | He is alive and still counting days |
| Meeting notes (optional) | “ITEM 3, STRUCK OUT: WHAT DO WE TELL THE FAMILIES? NO ANSWER” | Somebody asked |

- **Photograph:** use the existing model of Rook in a simple standing pose. The tower has the same shape as in 04 and 13. The wall is a different one.
- **23 marks.** There were nineteen on LARYNX. He started again on the day he was moved, 24 days ago, so the slip and the wall agree.
- **The Commander is not mentioned.** His part returns in 21.

**Two ways at each step**

| Step | Quiet way | Short way |
| --- | --- | --- |
| To the kitchen | Along the back wall, behind the staff quarters | Close to the building, past the crates |
| Pantry to the director's office | West and south sides of the veranda | North side, past the boardroom doors |
| Back to the lobby | Accounts and the waiting room, in the dark | East and south veranda, in the light |
| Garden to the gate | Behind the southern hedge, in the dark | Behind the parked cars, in the light |

**Cutscenes (1:03 in total)**

| # | Trigger | Length | Shots | Dialogue |
| --- | --- | --- | --- | --- |
| 1. The cars | Mission start | 9 s | Black cars turn in at midnight, headlights off; Ahmed behind the hedge; the lit front door | None |
| 2. The hatch | Reach the pantry | 6 s | Ahmed at the hatch; the table through the gap | None |
| 3. It never existed | End of part 3 | 12 s | Inside the boardroom, the speaker at the end of the table; nobody writes anything down | Official: “The operation never existed.” |
| 4. No light | Follows 3 | 6 s | The fans slow down and the light dies; a second of dark; the generator starts and half the windows come back | None |
| 5. Alive | Take the records | 14 s | The slip; the photograph; his thumb over the scratched tower | Ahmed: “He's alive.” |
| 6. The kitchen door | Follows 5 | 6 s | A guard shuts and locks the kitchen; another takes a torch | Guard: “Lock the back. Check the rooms.” |
| 7. Street light | Reach the side gate | 10 s | Ahmed outside with the photograph; the cars drive away behind him | None |

- **All seven play live in the game, not as video,** with the character the player chose (section 5, step 6). If that is Rook, the photograph stays and Ahmed's line is not spoken.
- **Interludes:** 1 is the opening (9 s) and 7 is the ending. Cutscenes 2 to 6 are allowed in addition to section 5.
- **Checkpoint:** saves when cutscene 6 ends, in the director's office, with the records in hand, the power half on and the kitchen locked. A retry starts from the same place, with the notes if they were found.
- **Skip and evidence:** the three parts of the talk go into the mission log as text, and the decision, slip and photograph appear on readable cards, so that skipping hides nothing.
- **Voice:** timed subtitles with voice slots until recordings are supplied.

**Guards**

Twelve, out of the 28 already in the scene.

| Guard | Before the records | After the records |
| --- | --- | --- |
| G1 | Back yard, with a torch: (-2, 16), (-2, 60) | Same |
| G2 | Kitchen: (24, 46.4), (41, 46.4) | (30, 41.5), (41, 41.5). Stands by the locked door |
| G3 | Stores: (25, 60.6), (42, 60.6) | Old files: (38, 67), (38, 80) |
| G4 | Old files: (29, 84), (29, 68). Looks into the pantry during stage 3 | Pantry: (51, 77), (59, 77) |
| G5 | West veranda: (49, 40), (49, 65) | (49, 66), (49, 52) |
| G6 | North veranda, boardroom doors: (66, 67), (98, 67) | (66, 67), (101, 67), (101, 54) |
| G7 | South and east veranda: (56, 37), (101, 37), (101, 63) | (100, 37), (56, 37) |
| G8 | Lobby: (73, 24), (85, 30.4) | Same, with a torch |
| G9 | Secretary's room: (112.4, 50), (127, 49.6) | Director's office: (115.6, 68), (122.4, 73), only after the player has reached accounts |
| G10 | Drivers and cars: (58, -4.6), (96, -4.6) | Same |
| G11 | East side, with a torch: (138, 20), (138, 72) | Same, the other way round |
| G12 | Typing pool: (56, 24), (24, 24) | (24, 24), (46, 24), with a torch |

- **Sight on the ground:** a very faint, unlit shape on the floor, cut off by walls, as in `Boardroom_Breach_02_gameplay_view`. No glow and no bright outline (Hanzo's rule for the whole game).
- **Safe gaps:** aim for at least 8 seconds on every required crossing. The hardest ones are the south veranda and the lobby.
- **Body hiding:** five proposed cabinets: (43.6, 36), (23, 85.6), (127.4, 22.6), (101.6, 31.6) and, outside, (-12, 66). Validate every one.
- **Pacing check:** the required route is about 575 units, roughly 82 seconds at the player's speed of 7 units per second, plus about 60 seconds of talk. The rest comes from watching patrols, hiding in the pantry, searching and waiting for gaps. If a normal first clear is under 16 minutes, lengthen guard pauses first. If it passes 18 without the notes, let the director's office be reached by the north veranda only. Do not add guards. Record measured times; the budgets above are estimates.

**How to build it, in order**

1. Save the copy of the original scene. Audit it and write down what is really there. Remove the fires, smoke, radio towers and rain.
2. Build the compound wall, the building, the veranda and the courtyard. Check that a player can walk every route on the map.
3. Furnish the rooms with the furniture already in the scene.
4. Move the twelve guards, set their first patrols, and test stages 1 and 2.
5. Build the hatch and the three-part conversation, with the guard who looks in.
6. Add one `LightZone` for each room, those for the grounds, and the power cut.
7. Add the records, the checkpoint and `MissionComplication`, with the locked doors and second patrols.
8. Add the garden, the drivers and the side gate.
9. Add the seven cutscenes, then the papers, the photograph and the mission log.
10. Set the midnight light last, test on a real phone, run the acceptance list below, report, commit and stop.

**Look and performance**

- **Light:** midnight. A deep blue sky with a moon and stars, cool moonlight on the ground, seven warm lamp posts and lit windows outside, warm yellow bulbs inside. Keep the moonlight strong enough that the player can always read the ground on a phone. The layout map and the power cut sheet are shown bright on purpose, so that they can be read.
- **To be made:** the building shell, louvre windows with bars, the ceiling fans, the long table and the hatch are simple shapes made for the pictures. The project's walls and doors can replace most of them. The mango tree can be `SM_Generic_Tree_01` in deep green at a larger size.
- **People in the boardroom:** use the project's Synty civilians, sitting, with brown skin and black or grey hair. The original textures are pale and some are blond, so make a second material; do not change the shared one.
- **Camera:** use `MissionOccluders`. Roofs are separate objects and hide when the player is inside. The pictures show them already hidden. Walls between the camera and the player show a low outline.
- **Mobile performance:** at most four real lights in view. Bulbs and lit windows are glowing shapes. Switch off the furniture of rooms more than 60 units from the player. The members in the boardroom animate only while the player is in the pantry.

- **Replay requirements:** full conversation heard without being seen in the pantry; the meeting notes; no detection.
- **Narrative handoff:** the records prove that the leaders knew and lied, and the slip names RIBCAGE. Ahmed goes to mission 20 for Rook, not because of an order.
- **Acceptance:** implement and verify the above plus all ten steps in section 5; confirm the 17-minute plan and checkpoint in section 6.0; confirm that the copy of the original scene opens and is unchanged, that no part of the conversation can be missed, that it waits when the player hides, that nobody in the boardroom can see or be hurt by the player, that the power cut happens once and also after a retry, that dark rooms halve guard sight and lit ones do not, that the player is never locked in, that the mission can be finished without a takedown and without being seen, that a retry from the checkpoint restores the records, the light and the locked doors, that all seven cutscenes restore control and work with at least three characters, including Rook, and that the measured time is reported; preserve original scene identity; commit and stop.

---

# Shared rules this mission uses

## From mission 13: light and dark, which this mission reuses

**Light and dark: what makes this level different**

- **The rule:** while the player is in the dark, guards see half as far. In this mission that is 5 units, down from 10. The angle stays at 90 degrees.
- **The player can see it.** Every guard's drawn sight cone shrinks at the same moment. A small eye icon on the screen closes. No tutorial text is needed beyond one line at the first lamp: “Guards see less far in the dark.”
- **Dark is not safe.** Inside 5 units the player is seen as usual. Running, takedowns and noise work exactly as now.
- **Guards with torches ignore the dark.** G3 and G9 carry torches and always see 10 units. A torch is a visible beam, so the player can tell them apart.
- **Always lit:** the truck's headlights, the burning barrels, the hangar work light, the control building and every lamp without a switch. These cannot be switched off.

| Switch | Position | Lamp it controls |
| --- | --- | --- |
| L1 | (32, 33) | Road |
| L2 | (84.4, 56) | Under the pipes |
| L3 | (133.6, 16) | West side of the burn yard |
| L4 | (183.4, 72.6) | East of the hangar |

- **Using a switch:** hold for 1 second. The lamp goes out and stays out. The click makes a small noise (`Sounds.MakeSound`, range 8), so a guard nearby comes to look.
- **Never required.** Every route can be finished with all four lamps on.

**How to build the dark (new code, small)**

- **`PlayerVisibility`** on the player. It holds `SightFactor`, which is 0.5 in the dark and 1 in the light. With no light zones in a scene it always returns 1, so the other missions do not change.
- **`LightZone`** on each lamp: a trigger the size of the pool of light. The player is lit when inside at least one zone that is switched on. Outside all of them the player is in the dark. Do not read real light levels. That is slow on a phone and hard to predict.
- **`MissionLightRules`** once in the scene, to turn the system on. Missions without it behave as they do today.
- **In `FieldOfView`:** add `public bool ignoresDark;` and one property, `EffectiveRadius`, equal to `viewRadius` multiplied by the player's `SightFactor`, or `viewRadius` alone when `ignoresDark` is true.
  - `FindPlayer()`: use `EffectiveRadius` in the `OverlapSphere`, and skip the player when `dstToTarget` is greater than it.
  - `ViewCast()`: use `EffectiveRadius` for the ray and for the end point, so the drawn cone always matches what the guard can see.
  - Change over 0.25 seconds, so the cone does not jump.
- **Do not change** `viewRadius` itself. Other scripts and the editor tool read it.
- **A guard who has already seen the player** uses the full 10 units until he gives up. Stepping into the dark must not end a chase at once.
- **Reuse:** the system can later be switched on in other night missions. Do not do that as part of this mission.

## From section 4: the setting

**Setting rule (Hanzo, 26 December 2026): the game is Nigerian-inspired.** Every level must look like it could be in Nigeria.

- **Land:** red earth, palms, plantain, tall green hardwoods, mangrove and lagoon in the south; dry grass, bare rock and harmattan dust in the north.
- **Weather:** rain, heat haze, harmattan dust, dry season. No snow, no pine or fir trees, no autumn colours.
- **Buildings and props:** zinc roofs, block walls, containers, generators, jetties, ordinary trucks. Keep them plain and used.
- **Tone:** calm and believable. Tension comes from guards, waiting and what Ahmed learns, not from big set pieces.

### 4.2 The LARYNX thread (added 22 December 2026)

Mission 04 changes the campaign question from “where did the supplies go?” to “where are the people?” Six members of Rook's team were held for nineteen days in an unmarked container on LARYNX island. One, Taji, escaped. The other five, including Rook, were moved shortly before Ahmed arrived. The operative named as missing in Genesis keeps his established identity; do not rename him.

**Four clues repeat.** Use the same wording and artwork each time so that players recognise them:

| Clue | First seen in 04 | Pays off |
| --- | --- | --- |
| **Six, then five** | A clerk carried six plates a day, then five | 06 ration count; 07 Lowtide; 10 Taji's hideout; 16 custody record |
| **Nineteen marks** | Tally on the holding-unit wall; the last mark is fresh | 11 conflicting dates; 13 incident report; 16 custody record |
| **The tower** | A chess tower scratched beside the tally | 13 team patch; 19 photograph; 20 Rook's door |
| **“Every page. No copies.”** | The Commander's order at the radio post | 12 the private copy; 14 the refusal |

**Rules.** From 05 onward these clues change only the content of beats that already exist. They add no objectives, required items, timers or missions. Two later revisions do add objectives and are separate from the clues: mission 05 (director's index, purge timer, longer target) and the 17-minute standard for 06–21 in section 6.0. The required clues in 04 are seen by every player, including on Skip. Ahmed may notice the tower in 04 but must not link it to Rook before 13. The Commander must sound sincere in 04; replaying the campaign is what makes his lines suspicious.

## 2. Branch and scope protection

- Inspect git status, current branch, project version, LFS availability and local Unity executable. Preserve dirty work; never reset or stash user changes without permission.
- Create or reuse `codex/cold-state-campaign-redesign` in a separate worktree from the intended current Solana baseline. Record base SHA. Do not recreate an existing branch or overwrite its commits. Verify branch before writing.
- Preserve scene GUIDs, stable mission IDs, campaign ordering, save compatibility, player purchases, backend/economy authority, enemy AI and existing input/camera systems. Do not modify other mission scenes, build enablement, production services or global assets in ways that change other missions. No merge or push unless separately authorized.
- Commit only target-scene changes, target assets, necessary backward-compatible shared code and the mission execution record. Stop after the named mission, even if another mission is ready.

## 5. Mandatory per-mission execution sequence

1. Resolve exact scene and stable mission ID; inspect baseline gameplay, existing objective and camera wiring. Record baseline screenshots, scene hierarchy, asset inventory and known defects. If Unity cannot run, do not claim visual or runtime verification.
2. Read the named mission brief below and existing lore. Author a scene-specific shot list, dialogue/subtitles, objective graph and layout plan. Implement them in the same run.
3. Block out the level with existing modular assets. Give each area a purpose: insertion, observation, objective, optional intel and exit where applicable. Provide at least two meaningful routes where geometry permits; differentiate route cost, visibility and optional rewards. Avoid empty traversal and enemy-count padding. Preserve mobile camera readability and performance.
4. Implement narrative props and objectives with existing interaction interfaces. Add only missing reusable components, such as MissionNarrativeDefinition, MissionCinematicController, MissionObjectiveDirector, EnvironmentalIntel, NarrativeTrigger and MissionMasteryTracker; inspect existing equivalents first. Existing GameManager remains completion authority. Required objectives gate success; optional objectives never block it. Keep objective state idempotent and resettable.
5. Author actual Timeline/PlayableDirector assets, Cinemachine virtual cameras, animation tracks, subtitle cues and scene bindings. Use Unity Editor APIs, not blind YAML replacement. Opening: 20–40 seconds, generally 3–5 shots; ending: 5–15 seconds if useful. Use existing humanoid locomotion, gestures, turns and crouch clips; retarget verified Mixamo clips if available. If missing, use available compatible clips or procedural staging and report substitutions. Do not claim voice acting: use timed subtitles and existing licensed audio, with voice slots for later recordings. No synthetic voice cloning. Avoid static player-idle plus typing text as the main briefing.
6. Camera direction: establishing wide, character medium/over-shoulder, clue insert, reaction and gameplay blend as appropriate. Check framing at landscape mobile aspect ratios, clipping, occlusion, animation foot sliding and character scale. Keep dialogue concise, readable and speaker-labelled. No new cinematic package upgrades. Skip and retry paths must restore input, gameplay camera, HUD, AI and timing exactly once; do not allow damage during intro. Start gameplay timer after control returns. Preserve pause/failure behavior.
   **Cutscenes play live in the game** (decided 24 December 2026). Never use pre-rendered video, so that every playable character can take the player's role without a separate version of the cutscene. The redesign branch already does this; use it and do not write a second system.
   - Opening: `MissionCinematicController`. Later cutscenes: `MissionClosingSequence`, with `playAfterObjectiveId` set and `requiresAllObjectives` off for one in the middle of a mission.
   - Set `playerActor` to the staged player in each one. `MissionCinematicCharacter` then swaps in the character the player chose, moves the Timeline tracks and cameras to that model, and scales it to the same height.
   - Write each of the player's subtitles with the prefix `AHMED:`, in capitals. It is replaced with the chosen character's name. Do not say “Ahmed” inside any line that must work for every character.
   - Where this document says “Ahmed” in a shot, read it as the player's character. Use only humanoid clips and aim cameras at bones, not at fixed heights.
   - Missions 01 to 03 stay locked.
   - If the chosen character also has a part in the scene as someone else, that part goes to a stand-in, so that nobody meets himself.
   - Test every cutscene with Ahmed and at least two other characters of different build.
7. Bake target scene NavMesh using existing agent types and surfaces. Revalidate paths to every required objective, alternate route, extraction, patrol waypoint and body-hiding approach/storage/removal anchor. Check dynamic obstacles, links, colliders and FOV occlusion. Reuse existing body-hiding validator; do not run a scene-mutating all-campaign tool. Avoid changes to global navigation settings.
8. Implement mission mastery using existing XP/reward authority: ghost, nonlethal where feasible, optional intel, route challenge and time target. Record results without duplicate rewards; retries/replays cannot regrant first-clear rewards. No new economy schema or live service calls. Cinematics do not count toward time targets.
9. Run compile, available EditMode/PlayMode tests and target-scene smoke tests. Exercise normal clear, failure/retry, skip, optional objective ignored/completed, replay and progression save. Capture before/after screenshots, shot previews and actual gameplay timing if possible. Profile on available hardware; do not label desktop results as mobile validation. Fix regressions or mark blocked. Human artistic and device QA remain outstanding unless performed.
10. Save a per-mission record under `Docs/CampaignRedesign/<scene-slug>.md` with base SHA, actual scene GUID, asset paths, objective graph, shot list, dialogue, timing, tests, evidence paths, limitations and commit SHA (or report SHA after commit). Review git diff, ensure no unrelated scenes changed, commit `Redesign <EXACT SCENE NAME>: narrative and gameplay`, then STOP. Report next suggested mission only; never execute it.

### 6.0 The 17-minute standard for missions 06 to 21 (added 23 December 2026)

Every mission from 06 to 21 targets **17:00 of gameplay for a normal first clear**. Accept a measured result between 16:00 and 18:00. Missions 01 to 05 are unchanged.

- **What counts:** gameplay only. Cutscenes are extra, at about 1 minute per mission. Optional objectives are extra, at 1:30 or less.
- **Where the time comes from:** things to do. Each mission has a 17-minute plan below. Stages marked **New** were added to reach the target. Do not reach it with longer walks, more guards, slower movement or timers.
- **What this replaces:** where a brief says “no new objective”, “no additional objective” or “no new objective count”, the stages marked New are the only exceptions. Everything else in that sentence still applies.
- **Story:** new stages add no plot facts and no speaking characters. They must not reveal anything earlier than the brief allows.
- **Route change:** where a plan closes a way out, use the existing `MissionComplication` to replace the objective. The replacement route must always be reachable, and no guard may see the player in the first 10 seconds.
- **Estimates:** the stage times are budgets, not measurements. Record the real times. If a clear is under 16:00, lengthen patrol loops and guard pauses first. If it is over 18:00, shorten the New stages first.

**One checkpoint per mission**

Restarting a 17-minute mission from the beginning is too harsh on mobile, and the project has no checkpoints today. Add one small shared component for missions 06 to 21 that saves at the stage marked **Saves here**. One save per mission is the rule. Mission 09 is the exception and has three, so the component must accept more than one save point; the latest one wins.

- **Save:** player position, completed objectives, collected evidence, objective replacements already applied, open and shut doors, hidden bodies, elapsed gameplay time and mastery counts.
- **Failing after it:** offer “Continue from checkpoint” and “Restart mission”. Guards return to the posts they had at the checkpoint, and none may see the player for the first 10 seconds.
- **Mastery:** detections, eliminations and wrong choices made before the checkpoint still count. Continuing never clears them and never pays a reward twice.
- **Scope:** the save lasts until the mission is left or completed. Do not write it to the player's cloud or purchase data. Do not change how missions 01 to 05 restart.
- **Build it once,** in mission 06, and reuse it. Test failing before it, failing after it, restarting, and closing the app.

## 7. Completion report contract

Return: requested scene and GUID; branch and commit SHA; implemented world changes; cinematic duration and shot list; objectives and mastery; NavMesh and test results; preview paths; measured versus target gameplay duration; remaining blockers and human QA. State explicitly whether any other mission scene changed. For mission 04, report measured gameplay and cutscene time separately, and the combined total against the 15-minute cap. For mission 05, report gameplay with and without the optional backup, cutscene time separately, and the time left on the purge timer. For missions 06 to 21, report gameplay with and without optional objectives, cutscene time separately, the time of each stage against its 17-minute plan, and checkpoint test results. For missions 12, 14 and 18–21, also verify mandatory discovery/copy, skip-safe revelations, scripted route closure with a reachable alternate, loss/cameo consistency and non-detection mastery during a scripted general search. Never mark unexecuted tests passed. Do not proceed to another mission.
