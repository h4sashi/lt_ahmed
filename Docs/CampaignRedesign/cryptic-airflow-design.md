# CRYPTIC AIRFLOW (mission 18): level design

Cold State | Sleepy Sailor Interactive | Taken from the Campaign Redesign Master Document on 31 December 2026

This file holds the full CRYPTIC AIRFLOW design and the shared rules it depends on. The section numbers are those of the master document. If the two ever differ, the master document wins.

### 18. CRYPTIC AIRFLOW

**Invocation:** `Redesign CRYPTIC AIRFLOW following the Campaign Redesign Master Document.`

**Target:** 17 minutes of gameplay for a normal first clear, plus 1:05 of cutscenes. One checkpoint (section 6.0). | Final intelligence cache.

**Story in one paragraph:** The route ledger from the train ends at one word: the cache. It is a container yard on the edge of a lagoon. Ahmed comes in by canoe at first light, in harmattan haze. Kenji has promised a boat at the jetty. Five containers carry the D-17 mark and a seal. Four of the seals are copies, put there to catch whoever comes looking. Only one matches the seal Ahmed found in ALVEOLI ABYSS. Inside it are the signatures of the people who ran everything, and the place of their next meeting. As he takes the papers, the yard is locked down. Switch told them he would come. Ahmed gets to the jetty and there is no boat. The only way left is a small gate in the east wall, and someone is already holding it open: Taji, the sixth prisoner, the one who got out. She sends him through and locks it behind him. He walks out through the waking streets and gets on a yellow bus. On the long bridge he hears on the radio that a woman was found at the gate, and that she is dead.

- **World redesign:** a container yard on the lagoon, an old wooden jetty, and the streets of zinc-roof houses beside it. Early morning, harmattan haze, low sun. A stilt village and a long road bridge stand in the water behind.
- **Tone:** quiet and sad, not explosive. Nobody in this mission shouts for long and nothing blows up. The loss is heard, not shown.
- **How it differs from its neighbours:** 17 is a moving train at night on red earth, and 19 is an office. This is grey concrete, pale sand, green water and coloured containers, in daylight.
- **Size:** the yard is about 174 by 102 units, the jetty 55 long, and the street area about 110 by 60.
- **Protect the current scene:** save a copy as `CRYPTIC AIRFLOW (Original)`, outside the build list, before changing anything. The mission keeps its name, its place in the campaign, its unlocks and its player and manager objects.
- **Images:** overview, gameplay view, layout map, cutscene sheet, evidence sheet, the search, and the street (`Cryptic_Airflow_01` to `07`). Copy them to `Docs/CampaignRedesign/Evidence/cryptic-airflow/` before starting. `Cryptic_Airflow_New_Look_01` to `04` show the first look.

**How this sits on the original document**

| The original section 18 said | This design |
| --- | --- |
| Identify the authentic cache using a clue the player must already have | Kept. The clue is the seal reference from the box in 11 |
| Separate archive cargo from decoy cargo | Kept. One real container, four copies |
| Extract during a scripted search | Kept. The search starts when the cache is taken |
| The planned way out is lost, because of Switch and Kenji's failed plan | Kept. The jetty is empty |
| Open another way that already exists, with a clear new objective | Kept. The small east gate, visible from the start but locked |
| Taji stays behind; her death is confirmed after the player is out | Kept. Heard on the radio in the last cutscene |
| All fixed lines for Ahmed, Kenji and Taji | Kept, word for word |
| The six stages and their times | Kept. No stage added or removed |

**New in this design, for Hanzo to approve:** the lagoon setting, the canoe, Kenji's short written message, the copied seals being traps, the walk through the street, the yellow bus, and two lines for guards on the radio.

**What is already in the scene, and what happens to it**

| In the current scene | Use |
| --- | --- |
| 22 containers with 88 doors | The stacks and the five D-17 containers. More copies of the same prefab are needed for the upper levels |
| 25 zinc shacks and 21 small sheds | The street and the houses behind the wall |
| 30 bridge pieces | The road bridge across the lagoon. Scenery only |
| 1 boat | Remove from the jetty. Its absence is the point |
| 22 guards | Use 12. Switch the others off; do not delete them |
| 12 civilians | Up to 6 indoors or far down the street. They never raise an alarm and cannot be targeted |
| 8 body hiding spots | Use 5, at the positions below |
| Destroyed guard towers | Remove. They look like a battlefield |
| Distance fog, already on | Keep, in a pale sand colour |

**The places**

| Place | Position (X, Z) | What it is |
| --- | --- | --- |
| Start | (-20.4, 16) | Landing steps on the west quay |
| Container 1 | (-8, 58), seal at (-8, 49) | Copy |
| Container 2 | (96, 7), seal at (87, 7) | Copy |
| Container 3 | (48, 92), seal at (57, 92) | **The real cache** |
| Container 4 | (134, 36), seal at (134, 27) | Copy |
| Container 5 | (108, 92), seal at (99, 92) | Copy |
| Message | (-5.6, 79.3) | A table under the office awning. Optional |
| Pickup | (44, -50) | End of the jetty |
| Small gate | (152, 66) | East wall. Taji |
| Way out | (258, 76.6) | The bus, on the main street |

Four rows of stacks run west to east at Z 20, 38, 58 and 76. A gap of about 7 units separates the stacks in a row, and one wide cross lane runs north to south at X 79.

**17-minute plan**

| # | Stage | What the player does | Budget | Notes |
| --- | --- | --- | --- | --- |
| 1 | Enter | Climb the steps and get into the first lane | 2:00 |  |
| 2 | Find the real cache | Compare the seals on the D-17 containers | 4:00 | New |
| 3 | Recover the cache | Open the right one, take the papers, and get clear as the search begins | 1:30 | Saves here |
| 4 | Reach the pickup | Cross the yard to the jetty, with the patrols changed. No boat | 3:00 |  |
| 5 | The other way | Go back through the lanes to the small gate, where Taji is waiting | 3:30 |  |
| 6 | Escape | Walk out through the street to the bus while Taji holds the gate | 3:00 |  |
|  | **Gameplay total** |  | **17:00** |  |
|  | **With the optional message** |  | **18:00** |  |
|  | **Seven cutscenes, counted separately** |  | **1:05** |  |

- **Objective text:** “Find the real D-17 container”, “Take the cache”, “Get to the jetty”, “Find another way out”, “Get to the main street”.

**Finding the real cache**

- The seal reference from 11 stays in the corner of the screen: number 6184, a triangle, three notches. Nobody has to remember it.
- Each D-17 container has a seal by its doors. Hold for 1 second to look closely.

| Container | Number | Mark | Notches | Real? |
| --- | --- | --- | --- | --- |
| 1 | 6184 | Triangle | 2 | No |
| 2 | 6184 | Circle | 3 | No |
| 3 | 6184 | Triangle | 3 | **Yes** |
| 4 | 6148 | Triangle | 3 | No |
| 5 | 6184 | Triangle | 4 | No |

- **Any order works.** The five are spread out, so choosing a path through the yard is the puzzle, not the seals alone. In 11 the doors stood in one row; here they do not.
- **Opening a copy** makes a loud snap. The nearest guard walks over to look, and the doors stay shut. It is recoverable and never fails the mission.
- Reuse the seal check built for 11. The only new part is five positions.

**The search**

- **When:** as soon as cutscene 4 ends. No guard may see the player in the first 10 seconds.
- **What changes:** the eight yard guards move to their second patrols, and two more come in by the main gate at (26, 102). Use `MissionComplication`.
- **It is a search, not an alarm.** Nobody knows where the player is. It does not count as being seen, and a clean run stays clean.
- **Why he cannot leave the way he came:** G6 now stands at the landing steps.
- **At the jetty:** when cutscene 5 ends the player is on the jetty with one way back. No guard may come within 14 units of its landward end for 12 seconds.

**Taji at the gate**

- The small gate is locked during stages 1 to 4. It opens when “Find another way out” begins. It is far from the jetty, so the walk is the tense part.
- Cutscene 6 plays when the player reaches it. She talks, he goes through, she shuts it and locks it from the inside.
- **She is not a companion.** She does not follow, fight or need help. After the cutscene the gate is shut, and the player cannot go back.
- **During the escape** the player hears the gate rattle twice, then nothing. No gunfire and no scream.
- **Her death is fixed.** It is never the result of being slow or being seen. Do not add a timer, a choice or a way to save her, and do not hint that there was one.

**The street and the bus**

- Early morning, houses still shut, one lane with a side lane behind it. Two guards walk here, one in each.
- The bus waits on the main street at (262, 81.4). Reaching it ends the mission. It is an ordinary yellow bus. It is not a chase.
- **Civilians:** inside doorways or far away. They never react to the player.

**The papers**

| Paper | Text | Meaning |
| --- | --- | --- |
| Kenji's message (start) | “JETTY, SOUTH SIDE. I'LL BE THERE. K.” | Sets up the pickup |
| Cache list | “D-17. LARYNX, LAUNCH, VEIN. APPROVED BY:” and seven signatures | Everyone who signed. No names can be read by the player |
| Meeting card | “ALL MEMBERS. BRING EVERY D-17 RECORD. PLACE: THE BOARDROOM. AFTER: BURN” | Leads to 19 |
| Message to the yard (optional) | “HE WILL COME FOR THE CACHE. WATCH THE JETTY. SOURCE: SWITCH” | Why the boat did not come |

- **Do not name a member of the Directorate,** and do not mention where Rook is. That belongs to 19.
- **The Commander is not mentioned.** His part returns in 21.
- The optional message explains Switch's part. Kenji's line “They knew” must make sense without it.

**Two ways at each step**

| Step | Quiet way | Short way |
| --- | --- | --- |
| To container 3 | West side, past container 1 and the office | Through the cross lane at X 79 |
| Cache to jetty | West side: (8, 86), (5, 66), (5, 14) | Cross lane: (79.4, 86) to (79.4, 12) |
| Jetty to gate | Along the quay and up the east side | Cross lane, then the lane at Z 47 |
| Street to bus | Side lane at Z 90 | Straight down the main lane |

**Cutscenes (1:05 in total)**

| # | Trigger | Length | Shots | Dialogue |
| --- | --- | --- | --- | --- |
| 1. First light | Mission start | 9 s | The canoe slides up to the steps; wide view of the yard; the D-17 mark; insert of Kenji's message | None |
| 2. The real seal | Open container 3 | 5 s | The seal beside the reference; the doors swing open | None |
| 3. The cache | Follows 2 | 10 s | Ahmed at the box; insert of the seven signatures and the meeting card | Ahmed: “This is enough to name them.” |
| 4. The search | Follows 3 | 6 s | The main gate slides open and guards walk in | Guard (radio): “Shut the yard. Check every lane.” |
| 5. The empty jetty | Reach the end of the jetty | 10 s | Ahmed looks out: canoes, haze, the bridge, no boat | Kenji (radio): “The pickup is gone. They knew.” |
| 6. Taji | Reach the small gate | 13 s | Taji holds the gate; Ahmed goes through; she shuts it between them | Taji: “Six beds. I was the one who got out.” A pause. Taji: “Go. Get it out.” |
| 7. Over the bridge | Reach the bus | 12 s | The bus on the long bridge, the yard small in the haze; hold on it in silence | Guard (radio): “One woman, at the small gate. She's dead.” |

- **Ahmed says nothing in 6 and 7.** Do not add a line, and do not play music under the last radio call.
- **All seven play live in the game, not as video,** with the character the player chose (section 5, step 6). If that is Kenji or Taji, their part becomes a stand-in with the name `SOURCE`.
- **Interludes:** 1 is the opening (9 s) and 7 is the ending. Cutscenes 2 to 6 are allowed in addition to section 5.
- **Checkpoint:** saves when cutscene 4 ends, outside container 3, with the cache in hand and the search running. A retry starts from the same place, with the optional message if it was found.
- **Skip and evidence:** the list, the meeting card and the report about Taji must appear on readable cards and in the mission log, so that skipping hides nothing.
- **Voice:** timed subtitles with voice slots until recordings are supplied.

**Guards**

Eight in the yard, two who join the search and two in the street: twelve, out of the 22 already in the scene.

| Guard | Before the cache | After the cache |
| --- | --- | --- |
| G1 | (8, 9), (62, 9) | (52, 8), (82, 10) |
| G2 | (12, 31), (70, 31) | Same |
| G3 | (70, 46), (12, 46) | Same |
| G4 | (79.4, 16), (79.4, 62) | (79.4, 46), (79.4, 86) |
| G5 | (20, 67), (72, 67) | (96, 31), (124, 31) |
| G6 | (66, 86), (22, 86) | (-15, 22), (-15, 12). Watches the steps |
| G7 | (88, 46.6), (124, 46.6), (124, 67), (88, 67) | (88, 67), (124, 67) |
| G8 | (142, 16), (142, 56) | (142, 56), (142, 16) |
| G9 | Off | From the main gate: (24, 98), (24, 87), (64, 87) |
| G10 | Off | From the main gate: (28, 98), (6, 84), (6, 34) |
| G11 | Off until the gate | Main lane: (228, 73.4), (192, 70) |
| G12 | Off until the gate | Side lane: (214, 91.2), (186, 89) |

- **Two areas, two groups.** When the player goes through the small gate, switch G1 to G10 off and G11 and G12 on.
- **Sight:** normal, 10 units and 90 degrees. The haze is only a look, and this mission does not use the dark rule from 13.
- **Sight on the ground:** a very faint, unlit shape on the floor, cut off by walls, as in `Cryptic_Airflow_02_gameplay_view`. No glow and no bright outline (Hanzo's rule for the whole game).
- **Safe gaps:** aim for at least 8 seconds on every required crossing.
- **Never at the gate:** G8 may not stand within 12 units of the small gate for more than 5 seconds once it is open.
- **Body hiding:** five proposed spots: (12, 86), (72, 48.4), (126, 8), (146, 84) in the yard and (172, 74) in the street. Validate every one.
- **Pacing check:** the required route is about 660 units, roughly 95 seconds at the player's speed of 7 units per second. The rest comes from watching patrols, comparing seals and waiting for gaps. If a normal first clear is under 16 minutes, lengthen guard pauses first. If it passes 18 without the message, move container 5 closer. Do not add guards. Record measured times; the budgets above are estimates.

**How to build it, in order**

1. Save the copy of the original scene. Audit it and write down what is really there.
2. Lay out the yard, wall, gates, quay and jetty with the scene's own containers. Check that a player can walk every route on the map.
3. Move the twelve guards, set their first patrols, and test stage 1.
4. Add the five seals, using the seal check from 11, and the reference in the corner.
5. Add the cache, the checkpoint and `MissionComplication`, with the second patrols and the two extra guards.
6. Add the jetty trigger, the change of objective and the small gate.
7. Build the street, its two guards and the exit at the bus.
8. Add the seven cutscenes, then the papers and the mission log.
9. Set the light, haze and water last, and test on a real phone.
10. Run the acceptance list below, report, commit and stop.

**Look and performance**

- **Light:** one low, warm sun from the south-east, soft long shadows, pale sand haze. No rain and no storm.
- **To be made:** the jetty, the cream and green wall with its two gates, the canoe, the stilt houses and the landing steps. The project has none of these; the ones in the pictures are simple shapes made for the pictures. The bus is `SM_Veh_Van_01` in yellow. Palms are `Palmtree1` and `SM_Env_Tree_Large_01` and `02`.
- **Water:** one flat surface with a simple moving normal map. No reflections in real time.
- **Camera:** use `MissionOccluders`. Stacks up to three high can hide the player from the south, so list the upper containers as separate objects that hide. The gameplay picture shows them already hidden.
- **Mobile performance:** share one material for all containers and use instancing. The bridge, the stilt village and the houses more than 60 units from the player need no colliders and no shadows. Switch the street off until the gate opens, and the yard guards off after it.

- **Replay requirements:** correct cache at the first try; the optional message; escape the search without being seen. The scripted search is not a stealth failure.
- **Narrative handoff:** the meeting card names the boardroom and sends Ahmed to mission 19. He now carries the signatures and Taji's words, and the Directorate knows what he has.
- **Acceptance:** implement and verify the above plus all ten steps in section 5; confirm the 17-minute plan and checkpoint in section 6.0; confirm that the copy of the original scene opens and is unchanged, that the five seals can be checked in any order, that only container 3 opens, that a wrong seal is recoverable, that the seals can be read on a phone, that the small gate cannot be opened before its objective, that the player is never trapped on the jetty, that the search guards appear once and also after a retry, that Taji's part plays the same after a clean run and a messy one, that the mission can be finished without a takedown and without being seen, that a retry from the checkpoint restores the cache and the search, that all seven cutscenes restore control and work with at least three characters, including Kenji and Taji, and that the measured time is reported; preserve original scene identity; commit and stop.

---

# Shared rules this mission uses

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
