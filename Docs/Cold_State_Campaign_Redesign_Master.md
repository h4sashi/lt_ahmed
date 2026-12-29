# COLD STATE — Campaign Redesign Master
Sleepy Sailor Interactive | Codex execution specification | 15 December 2026 | Dramatic campaign revision (20 December 2026) | LARYNX LABYRINTH story revision (22 December 2026) | MEMO MELTDOWN 15-minute revision (23 December 2026) | SINUS SECRETS level design (23 December 2026) | 17-minute standard for missions 06–21 (23 December 2026) | Voicebox Vale level design (23 December 2026) | VOCAL CORD VORTEX level design (24 December 2026) | SILENT WHIRLWIND level design (24 December 2026)

## 1. Invocation contract

Place this file at `Docs/Cold_State_Campaign_Redesign_Master.md` in the redesign worktree. Each invocation authorizes exactly one named mission. Example:

> Redesign LARYNX LABYRINTH according to Docs/Cold_State_Campaign_Redesign_Master.md. Execute the implementation in Unity, validate it, commit only this mission and necessary shared infrastructure, then stop.

Use the exact scene name, case-insensitive only if uniquely resolved. Never infer the next mission or batch multiple scenes. If a name is ambiguous, stop and report candidates. The first invocation may create reusable infrastructure; later invocations must reuse it. PAPER TRAIL PROTOCOL 1, GENESIS OF BREATH and WINDPIPE SURREAL are locked for this revision: all three are already implemented, and WINDPIPE's recorded dialogue is final. Do not reopen, rename or change those scenes, their cinematics, clues, or saved progression to introduce characters. Begin the remaining rollout with LARYNX LABYRINTH unless separately instructed. Do not merely return a plan: implement, test and report. A blocked run must report its blocker rather than claim completion.

## 2. Branch and scope protection

- Inspect git status, current branch, project version, LFS availability and local Unity executable. Preserve dirty work; never reset or stash user changes without permission.
- Create or reuse `codex/cold-state-campaign-redesign` in a separate worktree from the intended current Solana baseline. Record base SHA. Do not recreate an existing branch or overwrite its commits. Verify branch before writing.
- Preserve scene GUIDs, stable mission IDs, campaign ordering, save compatibility, player purchases, backend/economy authority, enemy AI and existing input/camera systems. Do not modify other mission scenes, build enablement, production services or global assets in ways that change other missions. No merge or push unless separately authorized.
- Commit only target-scene changes, target assets, necessary backward-compatible shared code and the mission execution record. Stop after the named mission, even if another mission is ready.

## 3. Repository evidence and scope reconciliation

Reference snapshot: `a197c8d1538a494a5260782adc00194f3ace744b` in `h4sashi/lt_ahmed`. Inspect the current local checkout before each run. The earlier default-branch build settings showed 11 enabled gameplay scenes, plus disabled scenes and variants; the user specifies a 21-mission campaign. The 21 names below are the proposed campaign roster, not a verified release catalog. Resolve the actual catalog and scene GUIDs before editing; report any mismatch without enabling or renaming scenes. Other scenes (including MAILBOX INFILTRATION and OFFICE PARTY OPS) remain untouched unless separately requested and specified.

Read `ProjectSettings/EditorBuildSettings.asset`, `Packages/manifest.json`, `Docs/CampaignBodyHiding-placements.json`, `Docs/CampaignBodyHiding.md`, `Docs/MissionProgression_Implementation.md`, `Assets/Editor/CampaignBodyHidingSetup.cs`, `Assets/Scripts/GameManager.cs`, `Assets/Scripts/LevelManager.cs`, `Assets/Scripts/MissionSelector.cs` and the actual progression catalog implementation. Verify paths if moved. Reference package versions: Cinemachine 2.10.4, Timeline 1.8.9, AI Navigation 2.0.9, URP 17.2.0.

Verified scene object families from body-hiding placement data: CornerDesk1_C1, Shelf4_C2, StorageBox_C3, Desk2_C1, DeskLamp variants, SM_Prop_Container_01 LOD variants, SM_Prop_Container_Door variants, SM_Prop_Barrel variants, SM_Prop_Crate_Large_01, SM_Env_Tree variants, SM_Generic_TreeDead_01, SM_Env_Bush_Large_02, Palmtree1 and SM_Veh_Tank_USA_Turret_Barrel_01. These are object names, not guaranteed prefab paths. Use AssetDatabase to resolve real prefabs and dependencies; do not fabricate paths. Audit target scene visually and inventory meshes, materials, animations, colliders, lights, patrols, interaction points and existing objectives. Use existing modular geometry first; use simple original props only if needed. No external downloads or paid assets without approval.

## 4. Campaign bible (proposed creative canon)

Ahmed investigates an intelligence leak that leads to a clandestine Directorate manipulating records, logistics and military operations. Commander initially appears credible; evidence gradually contradicts his orders. Kairo is an ambiguous source who eventually helps Ahmed establish the truth. Do not portray Kairo as a confirmed villain early. The finale exposes the network rather than requiring a global catastrophe. Check existing lore before implementation; retain established character facts and flag material contradictions. Five districts: administrative offices, industrial logistics, security corridor, outer territories and Directorate compound. Reuse fictional insignia, shipment code D-17, recurring file references and consistent signage to connect locations. No new real-world political affiliations.

Act I (01–04): assignment and first discrepancies, ending when Ahmed learns that D-17 moves people, not supplies. Act II (05–08): logistics network. Act III (09–12): missing operatives and contradictory records. Act IV (13–17): betrayal and independent investigation. Act V (18–21): evidence chain and exposure. Optional intel enriches the story but mandatory beats remain understandable without it. Preserve linear campaign progression; optional choices affect local dialogue/debrief, not future mission unlocks unless explicitly specified.

### 4.1 Dramatic spine, character hierarchy and full roster

**The setup:** The Commander was Ahmed's mentor and once defended his decision to protect his team rather than follow protocol. That legitimate bond makes his manipulation personal. D-17 grew from an unauthorized security operation the Commander justified as necessary to prevent a wider crisis. Rook's team discovered the concealed consequences and were erased from official records. The Directorate used Ahmed's credentials to falsify subsequent authorizations. The Commander knowingly assigned Ahmed the leak investigation because a loyal, decorated officer could recover scattered evidence without raising suspicion; the intended outcome was for him to surrender the evidence and become the sole scapegoat. The Commander believes sacrificing one career and suppressing the truth will preserve institutional stability; he is culpable, not a cartoon villain. This is proposed canon, subject to established project lore.

**Early bond without reopening completed missions:** In mission 03, add a brief radio exchange recalling the Commander's personal support during an earlier assignment (not a new playable flashback): Commander: “I backed you when the board wanted your badge. I still do.” Ahmed: “I know, sir.” Use the existing intro or first safe observation beat. In mission 07 he protects Ahmed's discretion to extract Lowtide, reinforcing trust before breaking it. No direct edits to missions 01–02 under this revision. If the creator later authorizes a tiny mission-01 cinematic patch, seed the same relationship there instead, keeping Genesis and all objectives untouched; avoid repeating the line. That patch is not authorized by this document's default invocation.

**Character hierarchy:** The Solana commerce catalogue pack-pricing-v4 (11 verified playable characters, inspected 19 December 2026) establishes specialties, not biographies. Retain all characters as requested, but concentrate emotional weight on Ahmed, Commander, Kairo, Rook and the conflicted Switch. Combine Dial/Switch into one communications-and-command thread, and Papyrus/Yaaz into one records-and-witness thread. Other characters appear briefly and consequentially; avoid a parade of exposition or everyone returning for the finale.

| Character / catalogue ID | Verified specialty | Narrative function and consequence |
| --- | --- | --- |
| LT. AHMED / character:ahmed | Field Operative | Protagonist; chooses independent action and publicly owns his involvement rather than shifting blame. |
| Commander (NPC) | Story authority | Former mentor; knowingly frames Ahmed to protect the institution and the Directorate; final argument and refusal. |
| KAIRO / character:kairo | Recon Specialist | Challenges Ahmed to copy evidence in 12; helps after the betrayal; keeps transmission link open in 21 at personal risk. |
| ROOK / character:rook | Assault Operative | Missing-team thread (03, 13, 16); his scratched tower mark is first seen, unnamed, in 04; recent detention evidence (19), identifiable in-person rescue/payoff (20). |
| SWITCH / character:switch | Tactical Specialist | Original order reference (08, 11, 14); coerced into revealing Ahmed's location (17–18); his compromised route closes rather than magically resolving the danger (20). |
| DIAL / character:dial | Recon Specialist | One communications thread with Switch (08, 12); keeps Ahmed informed during hunt, loses live contact (20). |
| OCTANE / character:octane | Mobility Specialist | Courier (03); arrives by launch to clear the holding unit in 04, and Ahmed escapes in that launch; route record returns in 17; no finale exposition. |
| PAPYRUS / character:papyrus | Recon Operative | Preserves correspondence during purge (05); his original document later supports Yaaz's account (16). |
| LOWTIDE / character:lowtide | Field Support | Packed the island's meals (six a day, then five); informant and escort target (06–07); forces Ahmed to prioritize a living person over blind orders; safe exit closes his arc. |
| KENJI / character:kenji | Infiltration Specialist | Covert observation contact (09); extraction plan fails during the hunt (18), forcing Ahmed onto an alternate existing route. |
| TAJI / character:taji | Assault Operative | The sixth detainee, who escaped the 04 holding unit; prior victim-team member (10, 13); aids Ahmed during hunt (18), sacrifices his chance to escape and is confirmed killed in a non-graphic scripted beat. |
| YAAZ / character:yaaz | Support Specialist | Reluctant former Directorate support operative (15); risks exposing his own role by supplying personnel lead (16); owns the records thread with Papyrus. |

**Reveal through play:** Mission 04 proves that people were held. It must not reveal who they were, who ordered it or whether they are alive. Keep Act III ambiguous: show a disputed unit seal, inconsistent dates or missing identifiers, not a definitive authorization by Ahmed's organization. The mandatory archive-copy interaction in 12 makes Ahmed's later refusal possible. In 14 the required mission-history interaction reveals his own name and a prospective scapegoat disposition; juxtapose the Commander's signed recovery directive with the altered authorization. The player sees the proof before dialogue explains it. In 16 compare records to discover Rook is alive in detention (or if established canon prevents this, show definitive evidence of his actual fate and use the same gameplay beat for a meaningful closure). 19 shows a recent detention transfer and concrete visual of Rook; 20 pays it off in person. Preserve any named missing operative established in Genesis: Rook may be a member of the same team rather than a retroactive rename.

**Climax through pressure:** Act V is four escalating stealth missions, not five people authenticating evidence. (18) hunted due to Switch's betrayal; Kenji's extraction fails and Taji makes a fatal sacrifice; (19) expose leadership and discover Rook's location under a closing search; (20) recover the existing two evidence components while freeing Rook, lose communications and an escape route; (21) risk the transmission, reject the Commander's rationale and extract. No extra mission, boss, escort AI, or branching campaign. Use existing scene-local AI alert/patrol hooks, objective triggers, gates, clues and Timeline. Search escalation is scripted but player detection remains avoidable; preserve stealth mastery where possible. Fixed narrative losses must never punish the player for a perfect stealth run or introduce invisible failure conditions. Use the 17-minute standard in section 6.0. Keep stable IDs, world design, inventory and progression. Stage pressure within the current objectives and available assets, not a new chase engine.

**Implementation and compatibility:** Each playable character needs an identifiable existing-model cameo, archived visual or credited radio beat; no character-name-only reference as sole appearance. Use scene-local NPC copies and verified assets. Do not alter selection, unlocks, stats, economy or shared character prefabs. If existing lore contradicts an assigned fate/relationship, flag it before changing that beat; do not invent claims of prior implementation. Preserve remaining roster coverage and map any additional verified local characters to minor unfinished-scene cameos. Use the timings in section 6.0, keep optional items optional, and no extra mandatory dependency on an earlier optional item. All vital reveals must also be available on cinematic skip and replay.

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

## 6. Mission-specific requirements

Each brief supplies the minimum creative direction. Dialogue is proposed subtitle text; Codex may refine wording without changing the story beat. Durations are first-clear gameplay targets, not measured results. Optional route and mastery targets must be adjusted to the actual scene after testing.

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

### 01. PAPER TRAIL PROTOCOL 1

**Invocation:** `Redesign PAPER TRAIL PROTOCOL 1 following the Campaign Redesign Master Document.`

**Target:** 6–8 minutes | Administrative archive; first contradiction.

- **World redesign:** Office desks, shelves, storage boxes; reception and records room connected by a service corridor.
- **Gameplay sequence:** Retrieve the classified file, then reach exit; optional D-17 memo.
- **Cinematic and dialogue:** Wide facility arrival; medium Ahmed walking; insert occupied desk; blend at cover. Commander: “The building was cleared two hours ago.” Ahmed: “Then somebody forgot to tell them.”
- **Replay requirements:** Ghost clear; optional memo; service route.
- **Narrative handoff:** File references missing operative in Genesis.
- **Acceptance:** implement and verify the above plus all ten steps in section 5; preserve original scene identity; commit and stop.

### 02. GENESIS OF BREATH

**Invocation:** `Redesign GENESIS OF BREATH following the Campaign Redesign Master Document.`

**Target:** 7–9 minutes | Missing operative’s last location.

- **World redesign:** Inspect existing geometry first; stage abandoned workstation, disturbed furniture and a concealed evidence point using verified office props if compatible.
- **Gameplay sequence:** Inspect two clues in either order, recover operative log, extract; optional personal note.
- **Cinematic and dialogue:** Slow reveal of abandoned post; insert discarded log; Ahmed turns toward objective. Ahmed: “He didn’t leave voluntarily.” Commander: “Recover his report.”
- **Replay requirements:** Clue-order variation; all evidence; nonlethal clear.
- **Narrative handoff:** Log identifies a scheduled exchange.
- **Acceptance:** implement and verify the above plus all ten steps in section 5; preserve original scene identity; commit and stop.

### 03. WINDPIPE SURREAL

**Invocation:** `Redesign WINDPIPE SURREAL following the Campaign Redesign Master Document.`

**Target:** 8–10 minutes | Suspicious exchange.

- **World redesign:** Audit existing scene; create observation positions and two approaches around exchange area using local cover.
- **Gameplay sequence:** Observe exchange, identify correct courier through scripted clue, recover dropped manifest; optional second observation.
- **Cinematic and dialogue:** Wide exchange area; cut to two NPCs gesturing; reaction and gameplay blend. Commander: “Identify the courier before you act.” Use Octane as the identifiable courier in the existing two-NPC exchange shot; his face/appearance and the scripted identification clue must agree. Preserve the Commander’s line and existing objective resolution. Before the exchange, seed the mentor bond: Commander: “I backed you when the board wanted your badge. I still do.” Ahmed: “I know, sir.” Use a short safe radio beat within the original cinematic budget; do not edit mission 01 or 02.
- **Replay requirements:** Correct identification without alert; alternate observation point.
- **Narrative handoff:** Manifest identifies logistics compound. **Character cameo:** the existing mandatory manifest also names ROOK in a personnel/transfer reference connected to the Genesis investigation. Do not require a new clue, new dialogue or edits to Genesis; preserve the established missing operative identity.
- **Acceptance:** implement and verify the above plus all ten steps in section 5; preserve original scene identity; commit and stop.

### 04. LARYNX LABYRINTH

**Invocation:** `Redesign LARYNX LABYRINTH following the Campaign Redesign Master Document.`

**Target:** 12–13 minutes of gameplay plus about 2 minutes of cutscenes. **Hard cap: 15 minutes in total for a normal first clear.** | The cargo was people.

**Story in one paragraph:** Ahmed lands on LARYNX island to find missing supplies. The register lists D-17 as medical equipment, but the container holds food, enough for people who appear on no list. He follows it to an unmarked container hidden behind the crashed plane and finds six beds, nineteen marks on the wall and a scratched tower. The people have gone. The Commander asks for the paper that moved them. Taking it exposes Ahmed's boat and locks down the island, so he leaves in the launch that Octane brought to remove the evidence.

- **World redesign:** Keep the existing island, both piers, both boats, the crashed plane, tents, ruined control tower and firing range. Enlarge the walkable island by about 22% in each direction (about 1.5 times the area). Widen the container lanes from about 8 to 10 units. Six areas, each with one job: west pier (insertion), register tent, container lanes, crash site and holding unit, radio post at the ruined tower, south pier (escape). Dead trees and rocks give cover on the west shore.

**Gameplay sequence**

| # | Objective | What the player does | First-clear budget |
| --- | --- | --- | --- |
| 1 | Get ashore | Leave the west pier unseen, past the first guard | 1:15 |
| 2 | Read the yard register | Reach the register tent, overhear two clerks from cover, then check the D-17 entry | 1:45 |
| 3 | Inspect D-17 | Cross the lanes and choose between D-11, D-71 and D-17 | 3:15 |
| 4 | Find who the food is for | Follow the trolley tracks behind the crashed plane to the unmarked container | 1:45 |
| 5 | Recover the transfer order | Go north along the east side to the radio post | 2:00 |
| 6 | Escape the lockdown | Cross back over the island during the search and take Octane's launch | 2:15 |
|  | **Gameplay total** |  | **12:15** |
|  | **Six cutscenes** |  | **1:59** |
|  | **Full first clear** |  | **14:14** |

- **Optional ledger:** in the small building north of lane A. It names the office that receives the island's paperwork. It never blocks progress.
- **Wrong cargo:** opening D-11 or D-71 shows ordinary stores and loses the “correct cargo first” award. It does not fail the mission.
- **Two escape routes:** straight back through the lanes (shorter, searched) or along the west shore and firing range (longer, more cover).
- **Lockdown:** apply when objective 5 completes. The west boat is found, so the original exit is replaced by the south pier. The existing `MissionComplication` supports this: it supersedes one stage with another and switches scene objects on and off. The search is scripted and does not count as being detected.
- **Guards:** keep the existing eleven. Nine patrol from the start; two arrive with the launch.

**Cutscenes (1:59 in total)**

| # | Trigger | Length | Shots | Dialogue |
| --- | --- | --- | --- | --- |
| 1. Landfall | Mission start | 36 s | Boat drifts in; island wide; tracking shot along the containers; insert of a D-17 stencil; blend to Ahmed on the pier | Commander: “Someone is stealing hospital supplies. Find out where they go.” Ahmed: “And if they’re still here?” Commander: “Then count them, and come home.” |
| 2. Not medicine | Inspect D-17 | 12 s | From inside the container, looking out over open sacks at Ahmed | Ahmed: “These shipments aren’t on the register. This is food.” Commander: “For the garrison?” Ahmed: “They eat in the tents. Who is this for?” |
| 3. Nineteen marks | Enter the holding unit | 30 s | Ahmed at the door; slow push past six beds; insert of the tally and tower; insert of the forced roof vent; reaction | Ahmed: “Sir. It isn’t cargo. They were keeping people in here.” (Pause.) Commander: “Are you certain?” Ahmed: “Six beds. Nineteen marks. The last one is fresh.” Commander: “Then find me the paper that moved them. I’ll carry it upstairs myself.” |
| 4. Every page | Take the transfer order | 12 s | Ahmed at the radio table; insert of the order; the radio wakes | Ahmed: “Five transferred. There were six beds.” Commander: “Bring me every page. No copies.” Guard (radio): “West boat. It isn’t ours. Lock the island down.” |
| 5. The courier | Approach the south pier | 14 s | Over Ahmed's shoulder: Octane and two guards come ashore; they leave for the crash site | Guard: “What was in it?” Octane: “I move them. I don’t open them. I want it gone before light.” |
| 6. Five still out there | Board the launch | 15 s | From the water, Ahmed looks back at the island; insert of a unit patch with the name cut away | Commander: “You did well. Come home.” Ahmed: “Five of them are still out there, sir.” |

- **Overheard conversation (gameplay, not a cutscene):** Clerk 1: “Seventeen’s down as medical.” Clerk 2: “Then why was I carrying six plates a day?” Clerk 1: “Five, since the storm. None, since last night.” Play it once as subtitles while the player is hidden nearby. The register repeats the six and five, so nothing is lost if the player misses it.
- **Skip and evidence:** each required discovery also appears on a readable evidence card: the register entry, the food inventory, the wall marks and the transfer order. Skipping a cutscene must not hide the story or change an objective.
- **Transfer order text:** “HOLDING UNIT / 5 TRANSFERRED / 19 DAYS / DESTINATION WITHHELD / AUTHORITY: SEE CORRESPONDENCE.” Do not show a name in the authority field.
- **Voice:** use timed subtitles with voice slots until recordings are supplied. For this mission, the four mid-mission interludes are allowed in addition to the opening and ending described in section 5.

**Reference layout (Unity X, Z, centre of each object)**

| Element | Position | Notes |
| --- | --- | --- |
| Lane rows | Z -76, -91.6, -107.2, -122.8 | Containers at X 18, 36 and 54; long side along X |
| Open rows | (36, -76) and (36, -107.2) | Gaps for the ledger office and between lanes B and C |
| Walk-through containers | (36, -91.6) and (54, -122.8) | Yellow, turned 90 degrees, open at both ends |
| Marked cargo | X 80; Z -83.8, -99.4, -115 | D-11, D-71, D-17; doors face west |
| Register tent | (-2, -61) | Existing tent |
| Ledger office | (30, -62) | Existing small building |
| Holding unit | (99, -130) | Unmarked, under a camouflage net, open to the north |
| Radio post | (70, -72) | Table at the foot of the ruined tower |
| South pier | X 51.5; from Z -166 south | Moved with the enlarged shoreline |

Ground tiles were enlarged and objects repositioned from the anchor (X -16, Z -52) by a factor of 1.22. Move piers, boats and the crashed plane as complete groups; do not stretch them. Treat these positions as a starting point and correct them against real colliders and the baked NavMesh.

- **Camera:** keep lane cover below about 3 units and avoid double-stacked containers beside a lane. The gameplay camera sits 15 units away, and taller objects hide the player.
- **Body hiding:** keep five spots. Move any that now fall inside a container and revalidate all five.
- **Pacing check:** the required route is only about 450 units, roughly 65 seconds at the player's speed of 7 units per second. The time must come from patrols, listening and inspection. If a normal first clear is under 11 minutes of gameplay, lengthen patrol loops and guard pauses first. If the total passes 15 minutes, shorten objective 3 first. Do not add guards, walking distance or timers. Record measured times; the budgets above are estimates.
- **Replay requirements:** Correct cargo first; ledger; ghost; nonlethal; west shore escape; gameplay under 12:30.
- **Narrative handoff:** The required transfer order proves that five people were moved and sends Ahmed to the correspondence office for the authority behind it. Mission 05 therefore works even if the optional ledger is skipped. The register, food and transfer order also contradict Octane's transport record from mission 03.
- **Acceptance:** implement and verify the above plus all ten steps in section 5; confirm that all six cutscenes restore control correctly, that the lockdown exit is always reachable, and that a normal first clear stays within 15 minutes; preserve original scene identity; commit and stop.

### 05. MEMO MELTDOWN

**Invocation:** `Redesign MEMO MELTDOWN following the Campaign Redesign Master Document.`

**Target:** 14–15 minutes of gameplay for a normal first clear, plus about 1 minute of cutscenes. | Evidence suppression.

**Story in one paragraph:** The LARYNX transfer order sends Ahmed to the correspondence office to find who authorised moving five people. Outside, soldiers are already burning files. He reads the director's index and learns that the D-17 correspondence is in row D of the records room. As he reaches the records door it seals and the purge begins, so he goes round through the mail hall, storeroom and copy room while the shelves are emptied. The correspondence shows five people filed as returned equipment. The signature page has already been torn out.

- **World redesign:** One office building split into two halves by a glass corridor. West: break room, lobby, administrative floor, director's office and meeting room. East: records room, mail hall, copy room and storeroom. A fenced burn yard joins the records room to the exit car. Use the existing `Assets/LowPolyOfficeInterior` modules at scale 3 (7.5-unit grid, walls 9 units high) with the project's Synty containers, trucks, crates and barrels in the yard. This building is larger than the current one; keep the scene and its GUID, and extend the layout inside it.
- **Approved images:** overview, gameplay view, layout map and cutscene sheet (`Memo_Meltdown_v2_01` to `04`). Copy them to `Docs/CampaignRedesign/Evidence/memo-meltdown/` before starting.

**Gameplay sequence**

| # | Objective | What the player does | First-clear budget |
| --- | --- | --- | --- |
| 1 | Get inside | Use the break room side door, or the lobby street door (quicker, guarded) | 1:00 |
| 2 | Read the director's index | Cross the administrative floor between two patrols; the index says “D-17: ROW D, BAY 3” | 3:00 |
| 3 | Reach the records room | Enter the glass corridor. The door seals and the purge timer starts | 1:15 |
| 4 | Find another way in | Mail hall, storeroom, copy room, then the records room's south door | 3:45 |
| 5 | Take the correspondence | Search row D, bay 3, while guards clear the shelves | 2:30 |
| 6 | Escape by car | Through the burn yard, or back through the storeroom | 2:30 |
|  | **Gameplay total** |  | **14:00** |
|  | **With the optional backup** | Added during step 4 | **15:00** |
|  | **Six cutscenes, counted separately** |  | **1:04** |

- **Required index:** the records door shows “Find out where the file is first” until objective 2 is complete. Entering the corridor early does not start the purge.
- **Optional backup copy:** the copier in the copy room, on the way round. It takes about a minute with the timer running. It never blocks progress, and the required correspondence never depends on it.
- **Door seal:** use the existing `MissionComplication`. When “Reach the records room” completes, it supersedes “Enter by the corridor door” with “Find another way in” and switches scene objects on and off. The purge is scripted and does not count as being detected.
- **Two escape routes:** the burn yard (shorter, brightly lit, up to four guards) or the storeroom (back through the copy room, quieter).

**Purge timer**

- Starts when control returns after cutscene 4. Stops when the correspondence is taken.
- **Length: 8:30.** Steps 4 and 5 are budgeted at 6:15, or 7:15 with the backup, which leaves at least 1:15 spare. Tune this after a person has played it.
- Show it on the HUD throughout. Give a radio warning and subtitle at 3:00, 1:00 and 0:30 remaining. As time passes, empty rows A, B and C in that order so the player can see the threat. Row D goes last.
- Pause it during cutscenes, evidence cards and the pause menu. Reset it on retry.
- If it runs out, fail the mission through the existing `GameManager.TryFailMission` with the reason “The records were destroyed.” The project has no checkpoints, so this restarts the mission; that is why the timer is generous. Do not shorten it to add difficulty.
- No reusable purge timer was found in the mission scripts. Add one small scene-local component and leave other missions unchanged.

**Cutscenes (1:04 in total)**

| # | Trigger | Length | Shots | Dialogue |
| --- | --- | --- | --- | --- |
| 1. The burn yard | Mission start | 10 s | Wide on the yard: soldiers feed files into burning barrels | Ahmed: “Five people were moved. Someone signed for it.” |
| 2. The originals | Follows 1 | 10 s | Papyrus hidden behind a shelf, watching two soldiers empty the records room | Papyrus: “They’re removing the originals. They filed them as returned equipment.” |
| 3. The side door | Follows 2 | 10 s | Ahmed approaches the side door; blend to gameplay | Commander: “Get the correspondence before it disappears.” |
| 4. Sealed | Reach the records door | 12 s | Over Ahmed's shoulder: the light turns red and the door seals | Guard (radio): “Records is sealed. Burn the rest.” |
| 5. What it says | Take the correspondence | 10 s | Insert of the page and the torn signature strip | None. The page is readable. |
| 6. No signature | Reach the car | 12 s | Ahmed at the gate, looking back at the fires | Ahmed: “The signature page is gone. Someone got here first.” |

- **Opening and Papyrus:** cutscenes 1 to 3 are the mission opening (30 s). Papyrus stays a recon operative preserving evidence before the purge. She is not in the level during play.
- **Interludes:** cutscenes 4 and 5 are allowed in addition to the opening and ending described in section 5.
- **Correspondence text:** “CORRESPONDENCE D-17 / CLASS: RETURNED EQUIPMENT / UNITS: 5 / ROUTE: FREIGHT, D-17 / APPROVED BY: SEE SIGNATURE PAGE.” The strip below is torn off. Do not show a name.
- **Skip and evidence:** the index, the correspondence and the missing signature page must each appear on a readable evidence card. Skipping a cutscene must not hide the story or change an objective.
- **Voice:** timed subtitles with voice slots until recordings are supplied.

**Reference layout (local X, Z)**

The origin is the south-west corner of the building's bounding box, with X running east and Z north. Choose where that corner sits in the scene, then add it to every position below. These come from an illustration, not from Unity: correct them against real colliders and the baked NavMesh.

| Area | X range | Z range | Purpose |
| --- | --- | --- | --- |
| Break room | 0 to 22.5 | 7.5 to 22.5 | Quiet entry |
| Lobby | 22.5 to 60 | 0 to 22.5 | Guarded entry |
| Administrative floor | 0 to 60 | 22.5 to 60 | Observation; two desk banks with a cabinet row between |
| Director's office | 0 to 22.5 | 60 to 75 | Index |
| Meeting room | 22.5 to 60 | 60 to 75 | Alternative way to the corridor |
| Glass corridor | 60 to 67.5 | 7.5 to 82.5 | Turning point |
| Records room | 67.5 to 127.5 | 37.5 to 82.5 | Rows A, B, C and D at Z 44.2, 51.4, 61.4 and 68.6 |
| Mail hall | 67.5 to 97.5 | 0 to 37.5 | Way round, first part |
| Storeroom | 97.5 to 127.5 | 0 to 15 | Way round, second part; quiet escape |
| Copy room | 97.5 to 127.5 | 15 to 37.5 | Backup copy; way into records |
| Burn yard | 127.5 to 176 | 0 to 90 | Fenced; four burning barrels |

| Objective or prop | Position |
| --- | --- |
| Player start | (-8.5, 9.5) |
| Director's index | (8, 69.4), on the desk |
| Purge trigger | Corridor near (63, 58) |
| Correspondence | Row D, bay 3: approach from (104, 65) |
| Backup copier | (118.5, 36.4) |
| Exit car | (186, 14) |
| Yard gate | X 175.5, between Z 8 and 22 |
| Containers | (168.5, 52), (168.5, 68) and (148, 36.5); the last is turned 90 degrees |
| Burning barrels | (140, 58), (144.6, 62), (143.6, 54.4), (137.4, 65.4) |

**Doors**

| Door | Position | Before the purge | After the seal | After the correspondence |
| --- | --- | --- | --- | --- |
| Side door to break room | (0, 11.25) | Open | Open | Open |
| Street door to lobby | (41.25, 0) | Open | Open | Open |
| Inside the west half, and west half to corridor | Several | Open | Open | Open |
| Corridor to records | (67.5, 63.75) | Shut | **Sealed, red light** | Sealed |
| Corridor to mail hall | (67.5, 18.75) | Locked | Open | Open |
| Mail hall to storeroom | (97.5, 11.25) | Open | Open | Open |
| Storeroom to copy room | (116.25, 15) | Open | Open | Open |
| Copy room to records | (108.75, 37.5) | Open | Open | Open |
| Mail hall street door | (78.75, 0) | Locked | Locked | Locked |
| Storeroom to yard | (127.5, 3.75) | Locked | Locked | Open |
| Records to yard | (127.5, 56.25) | Open | Open | Open |
| Yard gate | (175.5, 15) | Shut | Shut | Open |

The locked doors matter: without them the player could enter the east half from outside and skip the purge. Close every gap in the yard fence for the same reason.

**Guards**

Ten patrol from the start and two join at the seal, twelve in total. Use the guards already in the scene, including its inactive ones; do not create a new enemy type.

| Guard | Start post | Patrol before the purge | After the seal |
| --- | --- | --- | --- |
| G1 | (12, 38.4) | Round the west cabinet row | No change |
| G2 | (43, 45.4) | Along Z 45.4, from X 27 to 54 | Corridor, (63.8, 31); arrives through the lobby |
| G3 | (47, 6) | Lobby, along Z 6 from X 32 to 54 | Mail hall, (80, 10.2); along the lane from X 72 to 92 |
| G4 | (63.8, 70) | Stands in the corridor | Guards the sealed door; mostly faces it |
| G5 | (90, 56.4) | Records centre aisle, X 72 to 112 | No change |
| G6 | (112, 66) | East end of the rows, Z 58 to 72 | Aisle beside row D, (97, 64.8), X 72 to 112 |
| G7 | (82, 20.4) | Mail hall centre, round (72, 16) to (92, 22) | No change |
| G8 | (114, 22) | Copy room, Z 19 to 33 | Records south aisle, (103, 41), X 72 to 112 |
| G9 | (133.6, 45) | Yard, along X 130.6 from Z 28 to 50 | No change |
| G10 | (147.5, 66) | Between the burning barrels and the trucks | No change |
| G11 | (150, 26) | Not active | Joins: yard south, X 150 from Z 18 to 30 |
| G12 | (134, 72) | Not active | Joins: yard north, X 134 from Z 70 to 82 |

- **Slower loops:** each walking patrol pauses 6 to 10 seconds at each end and turns to look before moving on. Announce the turn with the existing animation so the player can read it. Aim for a safe gap of at least 8 seconds on every required crossing.
- **Shift after the purge:** the four moving guards must walk to their new posts, not teleport. None may see the player for the first 10 seconds after cutscene 4. Bring G2 in at the south end of the corridor, never through the glass door beside the player.
- **G4:** after the seal, faces the door for 12 seconds and looks south for 5, so the player can slip away.
- **Body hiding:** five spots, at (3.4, 62.6), (58.4, 20.4), (70, 34.2), (123.6, 42) and (163.5, 46). Use the existing validator; earlier placement data gave this scene no valid spot, so check every one.
- **Camera:** the gameplay camera sits 15 units away and the walls are 9 units high. Use the existing `MissionOccluders` for walls and tall shelves between the camera and the player. Do not change guard sight or colliders.
- **Pacing check:** the required route is about 475 units, roughly 68 seconds at the player's speed of 7 units per second. The time must come from patrols, reading and searching. If a normal first clear is under 13 minutes, lengthen patrol loops and guard pauses first. If it passes 15 minutes without the backup, shorten objective 4 first. Do not add guards or walking distance. Record measured times; the budgets above are estimates.
- **Replay requirements:** Backup recovered; ghost; nonlethal; storeroom escape; correspondence taken within 6:30 of the seal; gameplay under 13:00.
- **Narrative handoff:** Correspondence identifies D-17 shipment. Papyrus’s existing correspondence exposes unauthorized cargo routing; mission 06 traces the corresponding D-17 label. **From 04:** the required correspondence shows that people were recorded as freight under D-17. The signature page has already been removed, so it does not reveal who approved it.
- **Acceptance:** implement and verify the above plus all ten steps in section 5; confirm that the purge cannot be skipped by any outside door, that the sealed door always leaves a reachable way round, that the timer pauses, resets and fails correctly, that both escape routes work, that all six cutscenes restore control, and that the measured time is reported; preserve original scene identity; commit and stop.

### 06. SINUS SECRETS

**Invocation:** `Redesign SINUS SECRETS following the Campaign Redesign Master Document.`

**Target:** 17 minutes of gameplay for a normal first clear, plus about 1 minute of cutscenes. One checkpoint (section 6.0). | Cargo investigation.

**Story in one paragraph:** The correspondence from MEMO MELTDOWN sends Ahmed to the freight yard that handles D-17. Water, rations, beds and air vents all carry the same shipment number but four different destinations. Read together, the labels point to one outbound container that is logged as empty. He takes the key from the dispatch office and opens it. Inside are six clean beds: a new holding unit, never used. The manifest shows the meals dropping from six a day to five, and the name of the person who signed for them: LOWTIDE. Then the yard locks down with Ahmed inside, and the only way back is through the cargo stacks.

- **World redesign:** A fenced freight yard at sunset, sorted by fictional markings painted on the ground and on signs. Water yard (blue circle), box stores (yellow triangle) and outbound yard (green square), joined by a loading street. A block of stacked containers separates the water yard from the outbound yard. Its middle row is three empty containers open at both ends, which form the **hollow passage**. A fence at X 98.2 divides the yard; the only ways through it are the street gate and the passage.
- **Assets:** the project's Synty containers, barrels, pallets, crates, trucks, fences and bunk beds, with `Assets/LowPolyOfficeInterior` walls and shelves at scale 3 for the box stores and dispatch office. This layout replaces the current one inside the same scene; keep the scene and its GUID.
- **Images:** overview, gameplay view, layout map and cutscene sheet (`Sinus_Secrets_v2_01` to `04`). Copy them to `Docs/CampaignRedesign/Evidence/sinus-secrets/` before starting.

**Gameplay sequence**

| # | Objective | What the player does | First-clear budget |
| --- | --- | --- | --- |
| 1 | Get inside | Through the cut fence panel on the west side | 0:45 |
| 2 | Inspect the shipment labels (0/4) | Read four D-17 labels in any order: water yard, box stores, loading street, exit yard | 6:30 |
| 3 | Get the container key | From the dispatch office desk. Can be done before, between or after the labels | 2:30 |
| 4 | Recover the manifest | Work out which outbound container is right, reach it and open it. **Saves here** | 2:15 |
| 5 | Get out of the yard | Both gates shut. Go back through the hollow passage, across the water yard and out by the cut fence to the car | 5:00 |
|  | **Gameplay total** |  | **17:00** |
|  | **With the optional second manifest** | In the tent at the end of the exit yard, before or during the lockdown | **18:00** |
|  | **Seven cutscenes, counted separately** |  | **1:04** |

**The label puzzle**

Each label opens a readable evidence card. Each card rules out exactly one wrong container, so four labels always leave one answer.

| Label | Shipment | Destination | Contents | Clue on the card | Rules out |
| --- | --- | --- | --- | --- | --- |
| Water yard | D-17 | EAST CAMP | Water | LOAD INTO: SQUARE MARK | OUT 1 |
| Box stores | D-17 | RIVER POST | Rations | KEEP TOP CLEAR. DO NOT STACK | OUT 5 |
| Loading street | D-17 | NORTH DEPOT | Beds | LOGGED AS: 0 KG | OUT 2 |
| Exit yard | D-17 | SOUTH POST | Air vents | FITTED WITH A ROOF VENT | OUT 4 |

| Container | Mark | Logged load | Stacked on? | Roof vent | Result |
| --- | --- | --- | --- | --- | --- |
| OUT 1 | Triangle | 0 kg | No | Yes | Wrong |
| OUT 2 | Square | 18,400 kg | No | Yes | Wrong |
| **OUT 3** | **Square** | **0 kg** | **No** | **Yes** | **Correct** |
| OUT 4 | Square | 0 kg | No | No | Wrong |
| OUT 5 | Square | 0 kg | Yes | Yes, on the door plate | Wrong |

- **The vent matters later:** the LARYNX holding unit had a roof vent, and its missing cover turns up in Taji's hideout in mission 10. Use the same vent model in all three places. Ahmed does not comment on it here.
- **Reading first:** until all four labels are read, the outbound doors show “Find out which container first”. After that, without the key, they show “Padlocked. Find the key”. This stops the player from guessing on arrival.
- **Notes:** show collected clues beside the objective so the player never has to remember them.
- **Wrong container:** it holds ordinary cargo. The door is noisy and sends the outbound guard (G8) to look. It costs the “no wrong cargo” mastery and nothing else. It never fails the mission.
- **Readability:** marks differ by shape as well as colour. Put the mark and number on the door plate, the side and the roof, because the gameplay camera looks down.

**The two routes to the outbound yard**

- **Street gate (shorter):** open, lit, and on the patrol line of G4. It also leads to the exit yard, so most players use it at least once.
- **Hollow passage (longer):** through the containers, out of sight of the street. G7 stands at the east end and looks in for 5 seconds, then walks away for 12 seconds. The player cannot see him from inside, so his footsteps are the cue.

**The lockdown**

- **Trigger:** control returns after cutscene 6. The street gate at (98.2, 48) and the exit gate at (150, 76) shut and show red lights. “Leave by the exit gate” is replaced by “Get out through the cargo stacks”.
- **How:** use the existing `MissionComplication`. It switches the gates and the shifted guards. It is scripted and does not count as being detected.
- **Why the passage:** with the gate shut, it is the only way through the fence, so every player uses it. Players who found it earlier already know the way. For the rest, light the open doors at the east end and put the objective marker there.
- **No timer.** The pressure comes from the guards.
- **The second manifest** can still be collected during the lockdown, because the exit yard is on the same side of the fence as the outbound yard.

**Cutscenes (1:04 in total)**

| # | Trigger | Length | Shots | Dialogue |
| --- | --- | --- | --- | --- |
| 1. The yard | Mission start | 10 s | Wide over the yard and its markings, guards on the street | Commander: “D-17 came through this yard. Find the manifest.” |
| 2. The labels | Follows 1 | 8 s | Close-up of two boxes: same number, different destinations | Ahmed: “Same shipment. Different destination.” |
| 3. The cut fence | Follows 2 | 8 s | Ahmed goes through the fence; blend to gameplay | None |
| 4. The clean container | Open OUT 3 | 12 s | Ahmed from behind, facing six made beds and blank walls | Ahmed: “They’re getting ready to do it again.” |
| 5. The manifest | Follows 4 | 8 s | Insert of the page | None. The page is readable. |
| 6. Locked in | Follows 5 | 8 s | The street gate shuts under a red light; two guards in front of it, Ahmed watching from cover | Guard (radio): “Both gates are shut. Nobody leaves.” |
| 7. The name | Reach the car | 10 s | Ahmed outside the cut fence, looking back at the yard | Ahmed: “Lowtide signed for the meals. I need to find him.” |

- **Interludes:** cutscenes 1 to 3 are the opening (26 s) and 7 is the ending. Cutscenes 4 to 6 play together when OUT 3 is opened and are allowed in addition to section 5.
- **Echo of 04:** frame cutscene 4 like the holding-unit shot in LARYNX LABYRINTH, with the same bunk layout. The walls are blank: no tally and no tower. The player should notice what is missing before Ahmed speaks.
- **Manifest text:** “MANIFEST D-17 / MEALS A DAY: 6 (struck out) 5 / UNIT 1: EMPTIED / UNIT 2: READY / SIGNED: LOWTIDE / COLLECTS AT: VOICEBOX VALE.”
- **Do not reveal** who ordered the second unit, who it is for, or where the five people are.
- **Second manifest:** a carbon copy with the same text and one added line, “COPY TO: DIRECTORATE”. It never blocks progress, and nothing later depends on it. It is in the tent, not in the dispatch office, so that it stays a detour.
- **Skip and evidence:** each label and the manifest must appear on a readable evidence card. Skipping a cutscene must not hide the story or change an objective.
- **Voice:** timed subtitles with voice slots until recordings are supplied.

**Reference layout (local X, Z)**

The origin is the south-west corner of the yard fence, with X running east and Z north. Choose where that corner sits in the scene, then add it to every position below. These come from an illustration, not from Unity: correct them against real colliders and the baked NavMesh.

| Area | X range | Z range | Purpose |
| --- | --- | --- | --- |
| Whole yard | 0 to 150 | 0 to 96 | Fenced |
| Water yard | 3 to 51 | 3 to 39 | Label 1; barrel cover |
| Container stacks | 53.5 to 96.5 | 4.5 to 24 | Hollow passage along Z 14.2, from X 53.5 to 95 |
| Weighbridge | 55 to 97 | 24 to 41 | Cover between street and stacks |
| Outbound yard | 98 to 147 | 3 to 39 | The five containers |
| Loading street | 0 to 150 | 42.5 to 53.5 | Label 3; the street gate crosses it at X 98.2 |
| Box stores | 6 to 58.5 | 57.5 to 91.25 | Label 2. Doors at (17.25, 57.5), (47.25, 57.5) and (58.5, 81) |
| Dispatch office | 81 to 96 | 70.5 to 85.5 | Container key. Door at (84.75, 70.5); keep the east door locked |
| Exit yard | 98.2 to 150 | 53.5 to 96 | Label 4; second manifest |
| Dividing fence | 98.2 | 0.5 to 95.5 | Openings only at Z 11 to 17.4 (passage) and Z 42.5 to 53.5 (street gate) |

| Objective or prop | Position |
| --- | --- |
| Player start | (-6, 14.8) |
| Cut fence panel | X 0, between Z 11 and 18.6 |
| Label 1 | (42.4, 25.6) |
| Label 2 | (50.3, 80.8) |
| Label 3 | (73, 49.1) |
| Label 4 | (126.9, 62.6) |
| Container key | (88.6, 82.6), on the dispatch desk |
| OUT 1, 2, 3, 4, 5 | X 134, at Z 6.2, 13.2, 20.2, 27.2 and 34.2; doors face west |
| Second manifest | (137, 88), in the tent |
| Street gate | X 98.2, between Z 42.5 and 53.5 |
| Exit gate | X 150, between Z 70 and 82 |
| Ahmed's car | (-29.8, 13), on the west road |

**Guards**

Ten. The scene already contains 21 guard objects; reuse those and leave the rest inactive. Do not create a new enemy type. No guards are added during the mission; five change posts at the lockdown.

| Guard | Start post | Patrol before the lockdown | After the lockdown |
| --- | --- | --- | --- |
| G1 | (22, 26) | Water yard, along Z 24 from X 12 to 30 | No change |
| G2 | (44, 20.5) | Water yard east side, along X 47.5 from Z 20.5 to 30 | No change |
| G3 | (30, 46.4) | Street west, X 8 to 58 | Water yard, (18.6, 30); walks to (18.6, 18) and back |
| G4 | (84, 47.6) | Street east, X 64 to 94 | West side of the shut street gate, (95, 46) |
| G5 | (26.4, 71) | Box stores aisle, X 11 to 43 | No change |
| G6 | (46.6, 77) | Near label 2, along Z 78 from X 43.6 to 56 | No change |
| G7 | (101, 14.2) | East end of the passage; walks to (104, 19) and back | Leaves the passage for (107, 30); searches along Z 30 from X 101 to 117 |
| G8 | (116, 24) | Outbound yard, along X 117.5 from Z 7 to 37 | Searches the container row, along X 124.6 from Z 29.4 to 36 |
| G9 | (114, 69) | Exit yard, along Z 69 from X 102 to 128 | East side of the street gate, (102, 40) |
| G10 | (145, 73) | Stands at the exit gate; looks west for 8 seconds, then south for 6 | No change |

- **Shift at the lockdown:** the five guards walk to their new posts, not teleport. None may see the player for the first 10 seconds. G7 must leave the passage before the player can reach it.
- **Slower loops:** each walking patrol pauses 6 to 10 seconds at each end and turns to look before moving on. Aim for a safe gap of at least 8 seconds on every required crossing.
- **Body hiding:** six proposed spots, at (5.6, 31.4), (9, 88.4), (65.4, 28), (147, 39.8), (75.4, 74) and (104.6, 84). The scene has seven `BodyHidingSpot` objects to move and reuse. Validate every one.
- **Camera:** use the existing `MissionOccluders` so that container roofs and walls fade when they are between the camera and the player. Test the hollow passage first: it is the hardest place to see. Do not change guard sight or colliders.
- **Pacing check:** the required route is about 480 units, roughly 70 seconds at the player's speed of 7 units per second: about 330 to the container and 150 back out. The time must come from patrols, reading and working out the answer. If a normal first clear is under 16 minutes, lengthen patrol loops and guard pauses first. If it passes 18 without the second manifest, shorten objective 5 first. Record measured times; the budgets above are estimates.
- **Replay requirements:** No wrong cargo interactions; hollow passage used on the way in; second manifest; ghost; nonlethal; gameplay under 14:00.
- **Narrative handoff:** Manifest names the informant location, VOICEBOX VALE, and identifies the contact by the callsign LOWTIDE. Use the existing mandatory manifest; no new interaction. **From 04:** the ration count drops from six to five, matching the clerks on LARYNX. LOWTIDE signed for the meals.
- **Acceptance:** implement and verify the above plus all ten steps in section 5; confirm that the labels and the key work in any order, that the outbound doors stay shut until all four labels are read and the key is held, that each wrong container is recoverable, that nothing but the street gate and the passage crosses the dividing fence, that the lockdown can never trap the player, that the checkpoint restores and restarts correctly, that the player stays visible in the hollow passage, that all seven cutscenes restore control, and that the measured time is reported; preserve original scene identity; commit and stop.

### 07. Voicebox Vale

**Invocation:** `Redesign Voicebox Vale following the Campaign Redesign Master Document.`

**Target:** 17 minutes of gameplay for a normal first clear, plus about 1 minute of cutscenes. One checkpoint (section 6.0). | Informant extraction.

**Story in one paragraph:** LOWTIDE collects the prisoners' meals from a field kitchen in a quiet valley. Ahmed gets there at dawn and finds that the meeting place is being watched. He meets Lowtide somewhere else, asks how many meals he packed, and gets the answer that only the right man would know: six a day, then five. The Commander lets Ahmed protect him. The road out is closed before they reach it, so Ahmed leaves Lowtide in a barn, opens the north gate alone, and brings him out. Lowtide's last words point to the relay at VOCAL CORD.

- **World redesign:** A green valley at dawn between two walls of rock, with a dirt road, a stream, old village houses and a field kitchen. West of the stream: lookout, old houses, kitchen, the old meeting house and the pump shed. East of it: garden rows, a barn, the east gate, a winch post and the north gate. It must feel open and calm, unlike the container yards of 04 and 06.
- **Assets:** the project's Synty village houses, tents, rocks, trees, bushes, cooking pots, tables, containers, barrels, cardboard boxes, trucks and fences. The meeting house and barn are simple roofless shells so the camera can see inside.
- **Sightlines:** use bushes, not trees, wherever the player must hide. In the test images full trees hid the player from the gameplay camera. Keep trees to the edges.
- **What is in the scene now:** an integrated pilot mission, LTA_007 (recover three packages). This brief replaces its objectives. Keep the scene, its GUID, the `MissionFlowController`, `MissionComplication`, `MissionInteractionPrompt` and extraction gate, and rewire them.
- **Images:** overview, gameplay view, layout map and cutscene sheet (`Voicebox_Vale_01` to `04`). Copy them to `Docs/CampaignRedesign/Evidence/voicebox-vale/` before starting.

**17-minute plan**

| # | Objective | What the player does | Budget | Notes |
| --- | --- | --- | --- | --- |
| 1 | Reach the lookout | Follow the goat path from the west to the low hill | 2:00 |  |
| 2 | Make sure he was not followed (0/2) | Find two signs of a trap, in either order | 3:30 | New |
| 3 | Meet Lowtide | At the pump shed, not the old meeting house | 2:00 | Saves here |
| 4 | Lead Lowtide to the barn | From shelter to shelter, by the ford or by the bridge | 4:00 |  |
| 5 | Open the north gate | The east gate is closed. Leave him in the barn and work the winch alone | 3:00 | New |
| 6 | Get Lowtide out | Fetch him and take him through the north gate to the car | 2:30 |  |
|  | **Gameplay total** |  | **17:00** |  |
|  | **With the optional note** | In Lowtide's tent behind the kitchen, during step 2 | **18:15** |  |
|  | **Six cutscenes, counted separately** |  | **1:06** |  |

**The two signs of a trap**

| Sign | Where | What the card says | What it tells the player |
| --- | --- | --- | --- |
| The watcher's seat | Under a camouflage net west of the old meeting house, (52.4, 11.6) | “A chair, a radio, a clear view of the meeting house door.” | Someone is waiting for them |
| The hidden car | Under a net north-east of the kitchen, (87.5, 66) | “Engine still warm. It came in after the kitchen staff.” | He was followed here |

- When both are found, the objective changes from the old meeting house to the pump shed. Use the existing prompt and marker; no cutscene is needed. The player sees Lowtide walk from the kitchen to the shed.
- **Seen in the opening:** the hidden car is visible behind Lowtide in cutscene 2. Do not point it out.
- The old meeting house can be entered. The watcher (G4) sees anyone at its north door or inside. Nothing is gained there.

**Leading Lowtide**

The project has no escort code. Add one small component with two states, and nothing more:

- **Follow:** he crouches and stays 3 to 4 units behind Ahmed, using the NavMesh. He stops when Ahmed stops.
- **Wait:** at a marked shelter, one button tells him to wait. The same button calls him back.
- **Shelters:** seven marked places. Guards do not look for him there and he cannot be seen while waiting. This lets the player go ahead, check a patrol and come back.
- **Being seen:** guards see him with the same field of view as Ahmed, and it counts as the player being detected. If a guard reaches him, fail the mission with the existing `GameManager.TryFailMission` and the reason “Lowtide was caught.” The player continues from the checkpoint at the pump shed.
- **He never** fights, runs off, blocks a doorway or needs healing. If he is stuck for 3 seconds, move him to the nearest point behind Ahmed that is off camera.
- **Distance:** if Ahmed gets more than 25 units away while Lowtide is following, he waits where he is and the HUD shows “Lowtide is waiting”.

| Way across (step 4) | Length | What it is like |
| --- | --- | --- |
| **By the ford** | About 60 units | Stepping stones, then the garden rows. One guard (G8) walks the lane beside the path. Good cover |
| **By the bridge** | About 95 units | Along the bank, over the bridge behind G6, then north of the road. Fewer places to hide, but no guard in the lane |

**The road closes**

- **Trigger:** Lowtide reaches the barn. Cutscene 5 plays. A truck and two guards (G9, G10) arrive at the east gate.
- **How:** the existing `MissionComplication` replaces “Take Lowtide to the east gate” with “Open the north gate” and switches on the truck, the barriers and both guards.
- **Alone again:** Lowtide must wait in the barn. If the player tries to take him, the prompt says “Leave him here. The gate is shut.”
- **The winch** takes 4 seconds and is loud. G11 walks over to check it 5 seconds later, so the player must move away at once.

**Cutscenes (1:06 in total)**

| # | Trigger | Length | Shots | Dialogue |
| --- | --- | --- | --- | --- |
| 1. The valley | Mission start | 10 s | Wide from the hill over the kitchen and the road, mist behind | Commander: “Lowtide collects here at first light. Bring him in.” |
| 2. Six trays | Follows 1 | 8 s | Lowtide behind a row of six trays. Five are full and one is empty | None |
| 3. The goat path | Follows 2 | 8 s | Ahmed on the path; blend to gameplay | Commander: “Make sure nobody followed him.” |
| 4. Lowtide | Meet him at the pump shed | 20 s | Over Ahmed's shoulder, the stream behind them | See below |
| 5. The road closes | Reach the barn | 8 s | From behind Ahmed and Lowtide: the truck and guards at the gate | Guard (radio): “Close the road. Check every face.” |
| 6. Safe | Reach the car | 12 s | Lowtide and Ahmed by the car, the open gate behind them | Lowtide: “The order came through the relay. Vocal Cord.” Ahmed: “Go. Don't stop.” |

- **Cutscene 4 dialogue:** Lowtide: “They know I talked.” Ahmed: “How many meals?” Lowtide: “I packed the meals. Six a day. Then they told me five.” Ahmed: “What happened to the sixth?” Lowtide: “Nobody would say.” Commander (radio): “You have my trust. Get him out.” Ahmed: “Stay close.”
- **Confirming who he is:** Ahmed's question is the identity check. The manifest from 06 showed six meals crossed out and five written in, so the answer proves he is LOWTIDE. The prompt reads “Ask about the meals”.
- **The Commander must sound sincere.** His trust here is what makes Ahmed's refusal in 14 painful. Do not hint at the betrayal.
- **The trays in cutscene 2** are the kitchen's own breakfast. The five and one only echo the count. Do not say or suggest that the five prisoners are still being fed: whether they are alive stays open until 16.
- **Cutscene 5** shows three guards: G9, G10 and G7, who has walked over from the road. G7 returns to his patrol.
- **Interludes:** cutscenes 1 to 3 are the opening (26 s) and 6 is the ending. Cutscenes 4 and 5 are allowed in addition to section 5.
- **Optional note:** in Lowtide's tent. “Six a day until the storm. Five after it. Nothing after day 19. Nobody asked for the sixth tray back.” It counts to nineteen, like the marks in 04. It never blocks progress.
- **Skip and evidence:** both signs, the meal answer and the relay name must be readable on an evidence card or in the objective text, so that skipping a cutscene hides nothing.
- **Voice:** timed subtitles with voice slots until recordings are supplied.

**Reference layout (local X, Z)**

Choose where the origin sits in the scene, then add it to every position below. X runs east and Z north. These come from an illustration, not from Unity: correct them against real colliders and the baked NavMesh.

| Area | X range | Z range | Purpose |
| --- | --- | --- | --- |
| Whole valley | -8 to 168 | 0 to 86 | Rock on the north, south and east sides |
| Lookout | 25 to 49 | 58 to 78 | Low hill, 2 units high, with ramps |
| Old houses | 2 to 50 | 5 to 34 | Cover on the way to the first sign |
| Field kitchen | 42 to 92 | 32 to 68 | Busy; five guards in or near it |
| Old meeting house | 62 to 79 | 9 to 22 | Watched |
| Pump shed | 83 to 95 | 14 to 31 | Safe meeting place |
| Stream | 97 to 105.5 | all | Cross by the ford at Z 13.4 or the bridge at Z 44 |
| Garden rows | 110 to 132 | 8 to 25 | Three rows of bushes |
| Barn | 130 to 144 | 27 to 38 | Doors at (130, 32.4) and (139.6, 38) |
| Winch post | 126 to 150 | 63 to 80 | Opens the north gate |

| Objective or prop | Position |
| --- | --- |
| Player start | (-5, 68.4) |
| Lookout point | (34, 67) |
| Sign 1, watcher's seat | (52.4, 11.6) |
| Sign 2, hidden car | (87.5, 66) |
| Lowtide at the start | (72.6, 48.5), behind the trays |
| Meeting point | (91.6, 17) |
| Optional note | (76, 74), in the tent |
| Barn waiting place | (134, 33) |
| Winch | (141.4, 70.6) |
| East gate | X 168, between Z 38.6 and 49.4 |
| North gate | Z 86, between X 146.2 and 154.4 |
| Exit car | (153.6, 106) |
| Shelters | (95, 10.6), (110, 16.6), (123, 23), (114.6, 58), (126.6, 39.6), (145.4, 52.6), (147, 76) |

**Guards**

Nine from the start and two who arrive when the road closes, eleven in total. The scene already contains 22 guard objects, eight of them active; reuse those. Do not create a new enemy type.

| Guard | Start post | Patrol |
| --- | --- | --- |
| G1 | (22, 45) | West road, X 6 to 42 |
| G2 | (66, 55) | Kitchen north side, along Z 49.8 from X 52 to 90 |
| G3 | (69, 34.6) | Kitchen south side, along Z 34.6 from X 69 to 80 |
| G4 | (53.8, 13.8) | The watcher. Sits facing the old meeting house; looks round every 12 seconds |
| G5 | (86, 59.6) | Near the hidden car, along Z 58 from X 82 to 93 |
| G6 | (94, 44) | Bridge, X 92 to 112 |
| G7 | (130, 45) | East road, X 112 to 148 |
| G8 | (121, 12.4) | Garden lane, along Z 12.8 from X 112 to 134 |
| G9 | (158.6, 43.6) | Arrives when the road closes; faces west |
| G10 | (161, 49) | Arrives when the road closes; faces south-west |
| G11 | (137, 66.6) | Winch post, along Z 67 from X 126 to 147 |

- **Slower loops:** each walking patrol pauses 6 to 10 seconds at each end and turns to look before moving on. Aim for a safe gap of at least 10 seconds on every crossing made with Lowtide, because two people need longer than one.
- **Arrivals:** G9 and G10 arrive with the truck, not from thin air, and may not see the player for the first 10 seconds after cutscene 5.
- **Body hiding:** six proposed spots, at (23, 38), (44, 62), (70, 24), (110, 63), (156, 24) and (131, 79.6). The scene has eight `BodyHidingSpot` objects to move and reuse. Validate every one. A body left in Lowtide's path does not affect him.
- **Camera:** use the existing `MissionOccluders` for tents, houses and the pump shed. Both Ahmed and Lowtide must stay visible while he follows.
- **Pacing check:** the required route is about 440 units, roughly 65 seconds at the player's speed of 7 units per second. The time must come from watching, waiting and leading Lowtide. If a normal first clear is under 16 minutes, lengthen patrol loops and guard pauses first. If it passes 18 without the note, shorten step 5 first. Record measured times; the budgets above are estimates.
- **Replay requirements:** Informant never seen; optional note; bridge route; ghost; nonlethal; gameplay under 14:00.
- **Narrative handoff:** Informant reveals communications relay at VOCAL CORD. His safe exit closes his part in the story; do not bring him back in danger. **From 04:** six meals, then five, is confirmed by the man who packed them. Nobody here knows that the sixth person escaped.
- **Acceptance:** implement and verify the above plus all ten steps in section 5; confirm the 17-minute plan and checkpoint in section 6.0; confirm that the two signs work in either order, that Lowtide can cross by both ways without getting stuck, that every shelter is reachable, that he waits and returns correctly after a retry from the checkpoint, that he can never be taken to the closed gate, that the north gate always opens, that all six cutscenes restore control, and that the measured time is reported; preserve original scene identity; commit and stop.

### 08. VOCAL CORD VORTEX

**Invocation:** `Redesign VOCAL CORD VORTEX following the Campaign Redesign Master Document.`

**Target:** 17 minutes of gameplay for a normal first clear, plus about 1 minute of cutscenes. One checkpoint (section 6.0). | Communications disruption.

**Story in one paragraph:** Lowtide's order came through the relay at VOCAL CORD, a round radio station on top of a red mesa. Ahmed spirals in, cuts the power to the inner fence and reaches the relay. As he takes it off air, an unknown voice breaks in: “That transmission was altered.” The record on the screen agrees. The order that moved five people off LARYNX was sent thirty minutes before anyone authorised it. A backup transmitter wakes up, he shuts it down in the middle of a search, and he leaves with one lead: a copy went to a watch team at WHIRLWIND.

- **World redesign:** A flat-topped red mesa under a dark storm sky, reached by one raised road. Three rings, one inside the other: the open rim, the outer yard, and the inner yard behind a powered fence. The radio tower stands in the exact middle and can be seen from everywhere, so the player always knows which way is in. One pale dirt track spirals from the west gate to the tower. That spiral is the vortex in the name.
- **Assets:** the project's Synty radio tower, satellite dishes, radar vehicle, control cabins, large generators, speaker poles, barracks, containers, barrels, crates and fences. The relay room is a simple roofless shell so that the camera can see inside.
- **What is in the scene now:** two inactive objectives, 24 guards and eight body hiding spots. There is no `MissionFlowController`; add the one used in VOICEBOX VALE. Keep the scene and its GUID.
- **Images:** overview, gameplay view, layout map and cutscene sheet (`Vocal_Cord_Vortex_01` to `04`). Copy them to `Docs/CampaignRedesign/Evidence/vocal-cord-vortex/` before starting.

**17-minute plan**

| # | Objective | What the player does | Budget | Notes |
| --- | --- | --- | --- | --- |
| 1 | Enter the station | Through the west gate, or along the rim to a gap in the fence | 2:00 |  |
| 2 | Cut the power to the relay fence | Find the locked relay gate, then follow the yellow cable back to its generator | 3:30 | New |
| 3 | Reach the relay | Through the relay gate or the small service door | 2:30 |  |
| 4 | Take the relay off air | Copy the full log first if wanted | 1:30 | Saves here |
| 5 | Stop the backup (0/2) | Pull the aerial cable on the radar truck, then switch off the set in the cabin | 4:00 | New |
| 6 | Escape by the north gate | Round the ring, by the east side or the west side | 3:30 |  |
|  | **Gameplay total** |  | **17:00** |  |
|  | **With the optional full log** | Hold for 20 seconds at the relay, before taking it off air | **17:45** |  |
|  | **Seven cutscenes, counted separately** |  | **1:08** |  |

**The radio network: what makes this level different**

While the station is on air, guards can call for help from far away. When it is off air, they cannot. The project already has both behaviours in `GuardAlertCoordinator`: `WiderSearch` (helpers from up to 60 units) and `NearbyResponse` (only guards close by).

| Part of the mission | Network | Guard response | Shown to the player |
| --- | --- | --- | --- |
| Steps 1 to 4 | On air | `WiderSearch` | Red lights on the tower; HUD: “Network: on air” |
| Relay off, before the backup | Off air | `NearbyResponse` | Tower lights go out |
| Step 5, until both parts are done | Backup on air | `WiderSearch` | Red light on the radar truck; HUD: “Network: backup” |
| Step 6 | Off air | `NearbyResponse` | All red lights out; HUD: “Network: off air” |

- **Code needed:** the setting is a private field today. Add one small public method that changes it during play and leaves every other scene on its current value. Nothing else in the guard AI changes.
- **Teach it once:** when the relay goes off air, a guard's radio is heard hissing, followed by “Say again? Say again?” as a subtitle.

**Following the cable**

- The relay gate has a box with two cables. **Yellow** runs round the ring to the middle generator, about 95 degrees away. **Blue** runs further, to the barracks lights.
- Switching off the yellow supply turns off the red lights on the fence and unlocks both the relay gate and the service door. Blue is not needed. Its switch only makes the barracks lights flicker, and G3 goes to look, so it can be used as a distraction.
- The player may find the generator first. Its switch works at any time, and the objective then completes early.
- **The fence does not hurt the player.** It is a locked barrier with lights, not a damage trap.
- Cables differ by thickness and by a label at each end (F for fence, B for barracks), not only by colour.

**Routes**

| Choice | Shorter | Quieter |
| --- | --- | --- |
| Way in (step 1, then to the gate) | West gate, past G1, then round the north side: about 120 units | Rim path outside the fence, through the gap, then round the south side: about 155 units |
| Into the inner yard (step 3) | Relay gate, past G6 | Service door on the south-west, behind crates, past G10 |
| Way out (step 6) | West side: about 90 units, past the barracks | East side: about 110 units, along the containers, with more cover |

**The backup**

- **Trigger:** control returns after cutscene 6. Use `MissionComplication` to replace “Leave by the north gate” with “Stop the backup” and to move the five guards.
- **Two parts, in order:** pulling the aerial cable is silent and takes 2 seconds. Switching off the set in the cabin takes 4 seconds and is heard by guards close by.
- **North gate:** use the existing extraction gate. It stays shut until both parts are done, and the HUD says why.
- **No timer.** The pressure is that every sighting now brings help.

**Cutscenes (1:08 in total)**

| # | Trigger | Length | Shots | Dialogue |
| --- | --- | --- | --- | --- |
| 1. The station | Mission start | 10 s | High and wide over the rings and the tower | Commander: “Take the relay offline.” |
| 2. The fence | Follows 1 | 8 s | Red lights on the relay fence; two cables leaving the box | None |
| 3. The rim | Follows 2 | 8 s | Ahmed runs along the edge of the mesa; blend to gameplay | Ahmed: “I'll copy its records first.” |
| 4. The voice | Use the relay | 16 s | Over Ahmed's shoulder at the console; the sound waves jump | Unknown: “That transmission was altered.” Ahmed: “Who is this?” (Static.) |
| 5. The record | Follows 4 | 8 s | Insert of the screen | None. The screen is readable. |
| 6. The backup | Relay goes off air | 8 s | Tower lights go out; the radar truck lights up red; two guards run to it | Guard (radio): “Main's down. Bring up the backup.” |
| 7. Off air | Reach the car | 10 s | Ahmed by the car, the dark tower behind him | Ahmed: “Sir, that order was sent before it was signed.” Commander: “Then leave it with me.” |

- **Screen text:** “ARCHIVED ORDER, RECORD 0417 / ORDER: MOVE FIVE FROM LARYNX / ROUTE: D-17 / SENT UNDER: SWITCH / SENT: 21:10 / AUTHORISED: 21:40 / COPY TO: WATCH TEAM, WHIRLWIND.”
- **The voice** is Dial. Credit it as UNKNOWN until mission 12, and do not name Dial anywhere, including in file names shown to players.
- **Do not accuse anyone.** “Sent under: Switch” means that the name was used. Ahmed does not say that Switch did it. The Commander's last line must sound helpful, not threatening.
- **Tie to earlier missions:** D-17 is the shipment number from 04 to 06, and this is the order that moved the five people off LARYNX. Do not reveal who changed it.
- **Optional full log:** the same record, plus a list of eleven other orders sent under the same name on the same night. It never blocks progress, and nothing later depends on it.
- **Interludes:** cutscenes 1 to 3 are the opening (26 s) and 7 is the ending. Cutscenes 4 to 6 play together at the relay and are allowed in addition to section 5.
- **Skip and evidence:** the record, the unknown message and the WHIRLWIND lead must appear on readable evidence cards, so that skipping a cutscene hides nothing.
- **Voice:** timed subtitles with voice slots until recordings are supplied.

**Reference layout (local X, Z)**

The centre of the mesa is (80, 48). Choose where it sits in the scene, then shift every position below by the same amount. X runs east and Z north. These come from an illustration, not from Unity: correct them against real colliders and the baked NavMesh.

| Area | Distance from the centre | Purpose |
| --- | --- | --- |
| Rim | 46 to 57 | Rim path on the south-west; elsewhere rocks close it off |
| Outer fence | 46 | Openings: west gate, south-west gap, north gate |
| Outer yard | 22 to 46 | Barracks, generators, containers, backup, dish field |
| Relay fence | 22 | Powered. Openings: relay gate, service door |
| Inner yard | 0 to 22 | Tower, relay room, dishes |

| Objective or prop | Position |
| --- | --- |
| Player start | (4, 46.4), on the raised road |
| West gate | (34, 48) |
| Gap in the outer fence | (60.6, 6.3) |
| Relay gate | (100.9, 54.8) |
| Service door | (62.2, 35.1) |
| Fence generator switch | (62.4, 77.3) |
| Relay room | X 73.5 to 86.5, Z 33.4 to 42.4; doors at (77.5, 42.4) and (86.5, 38) |
| Relay console | (82.6, 40.6) |
| Backup, aerial cable | (97.8, 24.4), on the radar truck |
| Backup, set in the cabin | (86.8, 18.4) |
| North gate | (75.2, 93.7) |
| Exit car | (75.4, 112) |

**Guards**

Ten. The scene already contains 24 guard objects; reuse those and leave the rest inactive. Do not create a new enemy type. No guards are added; five change posts when the backup starts. Patrols follow the rings, so give each one enough waypoints to walk a curve without cutting through the fence.

| Guard | Start post | Patrol | After the backup starts |
| --- | --- | --- | --- |
| G1 | (37, 47.2) | West gate, out along the road to X 26 and back | Goes to (69.6, 19.4), south side |
| G2 | (58.9, 29) | South-west curve, beside the barracks | No change |
| G3 | (54.4, 62.8) | North-west curve, beside the barracks | Goes to (56.3, 36.4), outside the service door |
| G4 | (67.3, 77.8) | Generators | No change |
| G5 | (80, 78) | North curve, across the track to the north gate | Goes to (108.1, 44), east side |
| G6 | (106.2, 54.5) | Stands outside the relay gate; looks each way for 6 seconds | Goes into the relay room, (80.6, 38) |
| G7 | (115.4, 49.2) | East curve, between the containers | Goes to the radar truck, (104.7, 28.7) |
| G8 | (78.8, 12.2) | Dish field, south curve | No change |
| G9 | (76.8, 61) | Inner yard, north side of the tower | No change |
| G10 | (74.5, 33) | Inner yard, south of the relay room | No change |

- **Leaving the relay room:** the five guards walk to their new posts, not teleport. None may see the player for the first 10 seconds. G6 enters by the east door only after the player has left the room.
- **Slower loops:** each walking patrol pauses 6 to 10 seconds at each end and turns to look before moving on. Aim for a safe gap of at least 8 seconds on every required crossing.
- **Body hiding:** six proposed spots, at (72.5, 90.7), (46.1, 54), (69.5, 5.7), (113, 61.3), (63.4, 57.6) and (121.9, 37.5). The scene has eight `BodyHidingSpot` objects to move and reuse. Validate every one.
- **Camera:** the ring means the player walks in every direction, so test the camera all the way round. Use the existing `MissionOccluders` for the fences, containers and barracks.
- **Mobile performance:** many small red lights are expensive. Use glowing materials for the fence lights and keep real lights to the tower, the radar truck and the relay room.
- **Pacing check:** the required route is about 390 units, roughly 55 seconds at the player's speed of 7 units per second. The time must come from patrols, tracing the cable and the search during step 5. If a normal first clear is under 16 minutes, lengthen patrol loops and guard pauses first. If it passes 18 without the full log, shorten step 5 first. Record measured times; the budgets above are estimates.
- **Replay requirements:** Full log recovered; no detection before the relay goes off air; service door route; nonlethal; gameplay under 14:00.
- **Narrative handoff:** The record's copy line, WATCH TEAM, WHIRLWIND, points to a surveillance operation and sends Ahmed to mission 09. It is part of the mandatory record, so skipping the optional log loses nothing.
- **Acceptance:** implement and verify the above plus all ten steps in section 5; confirm the 17-minute plan and checkpoint in section 6.0; confirm that the network setting changes at the four points above and that no other scene is affected, that a retry from the checkpoint restores the correct network state, that the generator works before or after the gate is found, that both ways in, both inner doors and both ways out work, that no guard cuts through a fence, that all seven cutscenes restore control, and that the measured time is reported; preserve original scene identity; commit and stop.

### 09. SILENT WHIRLWIND

**Invocation:** `Redesign SILENT WHIRLWIND following the Campaign Redesign Master Document.`

**Target:** 17 minutes of gameplay for a normal first clear, plus 1:16 of cutscenes. Three saves, one after each clearing (section 6.0). | Reconnaissance.

**Story in one paragraph:** The relay record was copied to a watch team at WHIRLWIND. Ahmed drives out to an autumn forest at midnight, finds them there and does nothing but watch, through binoculars. In the first clearing, files marked D-17 are loaded onto a truck. In the second, six field packs are laid out in a line, and the sixth is empty. He follows the truck on foot to a third clearing, where soldiers are burning six folded beds. He knows those beds: they were on LARYNX. Kenji, a stranger who was watching from the same trees, tells him where the truck came from: an old storage site that is supposed to be closed.

- **World redesign:** An autumn forest at midnight (decided 24 December 2026): red, gold and orange trees under a full moon, with dark blue mist between the trunks. Three clearings work like three small stages, joined by one dirt road. The player stays in the trees around them, on narrow footpaths. It should feel quiet, open and exposed, not like another base.
- **Light:** cool moonlight everywhere, just bright enough that the footpaths, Ahmed and the guards can always be read on a phone in daylight. Warm light only where people are: camp lamps, a glow inside the tents, the truck's headlights and the fire. Warm light always means danger, so the player can plan a route from the light alone.
- **Light is a look, not a rule.** Guards see the same distance in light and in shadow, because the project has no light-based detection. Keep every hide and footpath out of the warm pools, so that what the player sees and how guards behave agree.
- **Leaf drifts at night:** keep them bright enough to notice. Add a faint moonlit edge to the drift material if they are hard to see.
- **Performance:** one shadow-casting moonlight. Use baked or shadowless lights for the camp lamps and the fire, and glowing materials for the headlights, with one real headlight cone on the moving truck. Ahmed's car needs its own only during cutscene 1.
- **Night levels nearby:** 04 and 05 are also set at night. This one is told apart by its autumn colours, the moon and the fire.
- **Assets:** the project's Synty generic trees, bushes, ferns, stumps, rocks, tents, trucks, crates and camouflage nets. Tint copies of the generic tree material to autumn colours; do not change the shared material. Folded beds, field packs, logs and leaves are simple low-poly shapes.
- **Trees and the camera:** beside every footpath, use tall trees whose crowns start above the gameplay camera (about 11 units up). Low, full crowns hide the player, as the VOICEBOX VALE tests showed. Keep those for the background.
- **What is in the scene now:** a town layout, two inactive objectives, 13 guards and five body hiding spots. There is no `MissionFlowController`; add the one used in VOICEBOX VALE. Replace the town with the forest and switch off its civilians (approved 24 December 2026). Keep the scene and its GUID.
- **Images:** overview, gameplay view, layout map, cutscene sheet, the three watched events through the binoculars, Ahmed with the binoculars, the arrival, and Kenji in the shadows (`Silent_Whirlwind_01` to `08`). Copy them to `Docs/CampaignRedesign/Evidence/silent-whirlwind/` before starting.

**17-minute plan**

| # | Objective | What the player does | Budget | Notes |
| --- | --- | --- | --- | --- |
| 1 | Reach the edge | Follow the footpath to either hide at the records camp | 1:30 |  |
| 2 | Watch the records camp | Pick one of two hides and watch | 3:30 |  |
| 3 | Watch the six packs | Move round the second clearing and watch | 3:30 | Saves here, when the records are done |
| 4 | Follow the truck | Keep it in sight on foot, through three stops | 3:00 | New. Saves here, when the packs are done and the truck sets off |
| 5 | Watch the burn pit | Pick one of two hides and watch | 3:00 |  |
| 6 | Withdraw | Leave by the south or north path, past a new patrol | 2:30 | Saves here, when the beds are done |
|  | **Gameplay total** |  | **17:00** |  |
|  | **With the optional logbook** | At the look-out in the north | **18:15** |  |
|  | **Seven cutscenes, counted separately** |  | **1:16** |  |

**How watching works**

The project has nothing for this yet. Add one small component, used six times (two hides for each clearing).

- **Binoculars** (decided 24 December 2026): Ahmed watches through binoculars. Use the project's own model, `SM_Item_Binoculars_01` in PolygonMilitary. They are ordinary binoculars, not night vision, so the moonlight and autumn colours stay.
- **Start:** in a hide, press “Watch”. Ahmed crouches and raises the binoculars, about half a second seen from outside. Then the view changes to what he sees: zoomed in, inside two round lenses with a dark edge. Use `SuspendForCinematic` and `ResumeFromCinematic` on the existing `PlayerCameraOrbit`.
- **Look around:** drag to move the view, up to about 25 degrees left or right and 10 degrees up or down. Start with a field of view of about 27 degrees; the normal game view is 60. Fade out any tree or bush of the hide itself while the lenses are up.
- **Fill the ring:** the ring fills only while the clearing's event is inside the lenses, so the player has to find it and follow it. It keeps its progress when the player looks away or stops, so watching can be done in pieces. The fill times below count only time spent on the event.
- **Stop:** press again, or press any movement control. The binoculars drop at once and control returns within a quarter of a second.
- **Watching is not safe:** Ahmed can be seen while he watches. A patrol passes every hide about every 20 seconds. The lenses hide everything to the sides, so the warning must work through them: rustling leaves on the side he comes from, and a red arrow on the dark edge of the screen, both 4 seconds before he can see the hide.
- **The detail:** when the ring is three-quarters full, the important thing happens in the scene and the player taps it. A wrong tap does nothing. After 6 seconds without a tap, the detail is outlined, and an arrow points to it if it is outside the lenses. Tapping it completes the watch and opens an evidence card.
- **New pieces to build:** the lens overlay (one full-screen image, no post-processing), the drag-to-look camera with its limits, and a pose for raising the binoculars. The project has no such pose: use the crouch with both hands moved to the eyes. Hide his rifle while they are up.
- **Two hides for each clearing:** a near one that fills quickly and a far one that is safer.

| Clearing | Near hide | Time to fill | Far hide | Time to fill |
| --- | --- | --- | --- | --- |
| Records camp | South log, (44, 48.6) | 14 s | West trees, (17, 66) | 26 s |
| Six packs | East path, (93, 28) | 14 s | West log, (52.5, 21) | 26 s |
| Burn pit | South log, (128, 19.4) | 14 s | North log, (133, 58.5) | 26 s |

**The three events**

| Event | What happens | What to tap | Evidence card |
| --- | --- | --- | --- |
| 1. The records | Two soldiers load file boxes onto a truck | The label D-17 on a box | “They are moving the D-17 files.” |
| 2. The six packs | An officer walks along six field packs, ticking a list. He stops at the last one | The sixth pack, which is empty | “Six packs. One has been emptied.” |
| 3. The burn pit | Six folded beds come off the truck. One is already burning | Any of the beds | “Six folded beds, the same as on LARYNX. They are burning them.” |

- **Do not explain the empty pack.** It quietly fits 04, where six people became five. Ahmed only notes it. Whether that person is alive stays open until 18.
- **Event 3 is the required link to the earlier field team.** The packs and the beds together show that this watch team is cleaning up after them.
- If a guard hears something and goes to look, the scene in the clearing pauses, and it continues when he is back at his post. An event can never be missed.

**Wind and leaves: what makes this level different**

- **Drifts of dry leaves** lie across the footpaths. Walking or running through one is loud. Crouching through it is quieter but still heard by a guard close by.
- **The wind** blows for 6 seconds about every 25 seconds. Leaves fly across the screen and nothing the player does can be heard. That is the moment to cross.
- **Going round:** every drift can be avoided, but the way round is closer to a guard.
- **Code needed:** one small script on each drift that calls the existing `Sounds.MakeSound` while the player moves through it, and one wind timer that switches those scripts off during a gust. Guards already react to sounds, so nothing changes in the guard AI. Do not use `TriggerSound` for this: it is written for sounds such as a guard's death.
- **Suggested ranges:** running 12 units, walking 8, crouching 3. Tune by playing.
- **Teach it once:** the first drift is on the main path before any guard can hear it, and the first gust blows as the player reaches it.
- **Mobile performance:** use one pooled particle system for the gust, and none between gusts.

**Following the truck**

- The truck drives from the records camp to the burn pit at about 3 units per second and stops three times: at the fallen tree, at the road gate and at the edge of the third clearing. Each stop lasts 15 to 20 seconds.
- The player keeps to the footpath south of the road, which stays within sight of it.
- **Losing it is not a failure.** If the truck is out of sight for 10 seconds, the HUD shows “You're losing it”, and it waits at its next stop until the player has caught up.
- It is the same truck as in events 1 and 3. The images show it in both places at once.

**No contact**

- Nothing in this mission needs a takedown. Takedowns still work, but one eliminated guard loses the “no eliminations” mastery.
- **Being seen fails the mission** (decided 24 December 2026). The moment a guard recognises Ahmed, call the existing `GameManager.TryFailMission` with the reason “You were seen.” This applies from the start of play to the exit car, including while watching from a hide.
- **What counts as seen:** a guard raising `IncidentConfirmed` with the evidence `IdentifiedPlayer`. Listen for it on every guard in this scene. Do not change `NPCController` or how any other mission treats being seen.
- **What does not fail the mission:** a guard hearing a noise, coming to look, or finding a body. Those are warnings, and the player can still slip away.
- **Make it fair:** a guard needs about 1 second of clear sight before he recognises Ahmed, with a warning icon over his head during that second. The current sight check in `FieldOfView` runs every 0.2 seconds and has no build-up, so this delay must be added. Add it as a setting that is off by default and switched on in this scene only. Never let a guard recognise Ahmed from off screen without a warning.
- **Tell the player first:** the first objective reads “Reach the edge. Don't be seen.” Show the rule once more when the first guard comes into view.
- **After failing:** the player continues from the last clearing he finished watching. Before the first one is finished, the mission restarts from the beginning. The three saves (decided 24 December 2026):

| Save | When | Player returns to | World at that moment |
| --- | --- | --- | --- |
| 1 | The D-17 label is tapped | The hide he watched from | The truck is loaded and stands at the records camp |
| 2 | The empty pack is tapped | The hide he watched from | The truck is about to set off |
| 3 | A bed is tapped, after cutscene 6 | The hide he watched from | The truck stands at the burn pit, the beds are burning, G12 has not arrived yet |

- The player comes back standing in the hide with the binoculars down. A finished clearing never has to be watched again.

**Cutscenes (1:16 in total)**

| # | Trigger | Length | Shots | Dialogue |
| --- | --- | --- | --- | --- |
| 1. The arrival | Mission start | 14 s | **The drive (6 s):** the camera follows Ahmed's car from behind and above as it comes down a grass track, headlights on the trees, a fire far ahead. **Lights off (4 s):** seen from the side, Ahmed at the wheel; the headlights go out and the car rolls on in moonlight. **On foot (4 s):** the car parked under the trees, Ahmed crouched beside it, looking towards the fire | None |
| 2. The forest | Follows 1 | 10 s | Slow move between the crowns, down to the records camp | Ahmed: “No contact. I need to see what they're doing.” |
| 3. The wind | Follows 2 | 8 s | A loaded truck waits at the fallen tree as leaves blow across the road | None |
| 4. The path | Follows 3 | 8 s | Ahmed on the footpath; blend to gameplay | None |
| 5. Kenji | “Reach the edge” is completed, on entering either hide at the records camp | 12 s | Ahmed crouches into the hide and sees a man in the shadows between the trees, about 9 units away. The man points towards the camp, says one line, turns and slips off into the dark | Kenji: “Watch the records they're moving.” |
| 6. The beds | Finish watching the burn pit | 14 s | Five beds in a row and one in the fire; close on the frames | Ahmed: “Those beds were on LARYNX.” |
| 7. The old site | Reach the car | 10 s | Ahmed looks back through the falling leaves | Kenji (radio): “That truck came from the old storage site. It's supposed to be closed.” |

- **Playing as someone else:** all seven cutscenes play live with the character the player chose (section 5, step 6). Three places need care:
  - **At the wheel:** use `seatedHeadHeight` on the staged driver, so that every character sits at window height with hands on the wheel.
  - **Binoculars:** place the hands by the character's own bones, at eye level, so the pose works for everyone.
  - **Playing as Kenji:** he is a playable character. If he is chosen, the man in the trees and the voice on the radio become a stand-in: another existing model, kept in the dark, with the name `STRANGER` in the subtitles.
- **One small addition needed:** `MissionCinematicController` always plays the opening when the scene loads. After a retry in the same mission it must hand over control at once.
- **Kenji** is never beside Ahmed. Keep his face in shadow, with moonlight only on his edge, and more than 8 units between them (decided 24 December 2026). He says one line and leaves before Ahmed can answer. He does not explain who he is. After he has gone, the hide is free to use.
- **The arrival** (added 24 December 2026)
  - **The car:** `SM_Veh_SUV_01`, the same car that already stands at the exit. He parks at the exit position and leaves in his own car, so the player has seen the goal before play begins.
  - **From the car to the start:** he parks at the east end and play starts at the west end. The cut to cutscene 2 covers his walk round the forest. No distance or route changes.
  - **Why nobody hears him:** he switches off the lights, and a gust of wind covers the engine. It also shows the player the wind for the first time.
  - **Not driveable:** move the car along a path in Timeline, turn the wheels, and stop. No driving controls or vehicle physics.
  - **Driver:** seat Ahmed with a sitting pose and hands on the wheel; make the car's glass see-through in this shot.
  - **What must not be seen yet:** the truck and the folded beds are not at the burn pit at this point. Only the fire is burning.
  - **On retry:** skip it. Play it only on the first start of the mission, and always allow a skip.
- **Interludes:** cutscenes 1 to 4 are the opening (40 s, the limit in section 5) and 7 is the ending. Cutscenes 5 and 6 are allowed in addition to section 5.
- **Optional logbook:** at the look-out. “Day 20. Nobody in. Nobody out. One still not found. Keep watching.” It never blocks progress. It continues the count of nineteen days from 04.
- **Skip and evidence:** all three details, and Kenji's line about the old storage site, must appear on readable evidence cards, so that skipping a cutscene hides nothing.
- **Voice:** timed subtitles with voice slots until recordings are supplied.

**Reference layout (local X, Z)**

Choose where the origin sits in the scene, then add it to every position below. X runs east and Z north. These come from an illustration, not from Unity: correct them against real colliders and the baked NavMesh.

| Area | Centre | Size | Purpose |
| --- | --- | --- | --- |
| Whole forest | (83, 44) | 182 by 92 | Thick undergrowth closes the edges |
| Records camp | (42, 66) | 37 by 29 | Event 1 |
| Six packs | (74, 24) | 32 by 25 | Event 2 |
| Burn pit | (136, 40) | 38 by 30 | Event 3 |

| Objective or prop | Position |
| --- | --- |
| Player start | (-9, 27.6) |
| File boxes | (37, 59) |
| Sixth pack | (82, 23.4) |
| Truck stops | (92, 56.4), (103, 44.8), (115, 39) |
| Folded beds | X 129 to 140, Z 33.3 to 34.6 |
| Fire | (139, 38.6) |
| Look-out and logbook | (106, 77) |
| Exit car, also where Ahmed parks | (173.4, 38) |
| Track he drives in on | (262, 22), (238, 25), (220, 30), (205, 32.4), (192, 30.6), (181, 33.4), (173, 37.4) |
| Leaf drifts | (30, 41), (26, 58), (55, 49), (58, 31), (66, 43.5), (85, 44), (100, 30), (112, 24), (118, 51), (145, 24), (149, 58), (162, 32) |

**Guards**

Eleven from the start and one who arrives for the way out, twelve in total. The scene has 13 guard objects; reuse twelve and leave one inactive. Do not create a new enemy type.

| Guard | Start post | Patrol |
| --- | --- | --- |
| G1 | (40.4, 63.4) | Loads the truck; stays in the clearing |
| G2 | (42, 54) | South side of the records camp, X 30 to 56. Passes the south hide |
| G3 | (23.4, 72) | West side of the records camp, Z 56 to 78. Passes the west hide |
| G4 | (70, 26.4) | Beside the packs; stays in the clearing |
| G5 | (58.6, 26) | West side of the packs, Z 13 to 37. Passes the west hide |
| G6 | (88, 20) | East side of the packs, Z 12 to 25. Passes the east hide |
| G7 | (104.6, 46.4) | Stands at the road gate |
| G8 | (87, 59) | On the road, between (84, 60.6) and (99, 50) |
| G9 | (136.4, 42.8) | Tends the fire; stays in the clearing |
| G10 | (138, 54.6) | North side of the burn pit, X 126 to 150. Passes the north hide |
| G11 | (140, 25) | South side of the burn pit, X 124 to 150. Passes the south hide |
| G12 | (158, 44) | Arrives after event 3; walks Z 30 to 57, across both ways out |

- **Slower loops:** each walking patrol pauses 6 to 10 seconds at each end and turns to look before moving on. Leave at least 12 clear seconds at every hide between two passes.
- **Arrival:** G12 walks in from the road, not from thin air, and may not see the player for the first 10 seconds.
- **Body hiding:** five proposed spots, at (28, 48.6), (63, 36.5), (84, 12), (121, 29.6) and (148, 50.6). The scene has five `BodyHidingSpot` objects to move and reuse. Validate every one.
- **Pacing check:** the required route is only about 240 units, roughly 35 seconds at the player's speed of 7 units per second. Almost all the time comes from waiting, watching and moving with the wind. If a normal first clear is under 16 minutes, make the rings fill more slowly first. If it passes 18 without the logbook, shorten the truck's stops first. Record measured times; the budgets above are estimates.
- **Is it boring?** This is the quietest mission in the campaign, so test it early with someone who has not seen it. If they stop paying attention, bring patrols past the hides more often before adding anything new.
- **Replay requirements:** No eliminations; all three events from the near hides; optional logbook; cleared without failing once; gameplay under 14:00.
- **Narrative handoff:** Kenji names the old storage site, which sends Ahmed to mission 10. It is part of the required ending. **From 04:** the six beds are the ones from the holding unit.
- **Acceptance:** implement and verify the above plus all ten steps in section 5; confirm the 17-minute plan and the three saves; confirm that ring progress is kept after stopping, that an event can never be missed, that the camera always returns to the player after watching, that drifts are silent during a gust and loud outside one, that losing the truck never blocks progress, that each of the three saves restores the right truck, beds, guards and evidence, that all cutscenes work with Ahmed, Kenji and one other character, with the right name in the subtitles, that the mission can be finished without any takedown, that being recognised by any guard fails it with the right message, that a noise or a found body alone does not, that being seen in every other mission works as before, that all seven cutscenes restore control, that the arrival is skipped on a retry, that the binocular view always closes and returns control, that the patrol warning can be seen and heard while the lenses are up, and that the measured time is reported; preserve original scene identity; commit and stop.

### 10. ARCANE BREEZE

**Invocation:** `Redesign ARCANE BREEZE following the Campaign Redesign Master Document.`

**Target:** 17 minutes of gameplay, plus about 1 minute of cutscenes. | Abandoned operation.

- **World redesign:** Dead trees and containers; contrast deserted storage with occupied sector. **From 04:** dress one corner as a recent hideout: bedding, an empty meal tray and the missing roof-vent cover from the LARYNX holding unit.
- **Gameplay sequence:** Investigate abandoned site, recover operation tag, extract; optional evidence of previous team.

**17-minute plan**

| # | Stage | What the player does | Budget | Notes |
| --- | --- | --- | --- | --- |
| 1 | Approach | Enter the deserted storage area | 2:00 |  |
| 2 | Search the site | Inspect the abandoned equipment and stores | 4:00 |  |
| 3 | Follow the trail | Three small signs lead to the hideout and the missing vent cover | 3:00 | New |
| 4 | Recover the tag | Take the operation tag | 1:30 | Saves here |
| 5 | Slip the sweep | A patrol arrives to search the deserted sector | 3:30 | New |
| 6 | Extract | Cross the occupied sector to the exit | 3:00 |  |
|  | **Total** |  | **17:00** |  |

- **Cinematic and dialogue:** Wide deserted yard; insert abandoned equipment. Ahmed: “Someone was here before us.” The operation tag includes Taji’s field-unit identifier. Show a brief dated archival image of Taji in the existing abandoned-equipment insert, or reserve the identifiable model cameo for mission 13.
- **Replay requirements:** All clues; alternate approach; ghost.
- **Narrative handoff:** Tag identifies hidden storage facility. The required tag links Taji and Rook’s former team to the hidden cache; it does not resolve Rook’s fate. **From 04:** this is where the sixth person hid after escaping. The tag links the escape to Taji's unit; whether he survived stays open until 18.
- **Acceptance:** implement and verify the above plus all ten steps in section 5; confirm the 17-minute plan and checkpoint in section 6.0; preserve original scene identity; commit and stop.

### 11. ALVEOLI ABYSS

**Invocation:** `Redesign ALVEOLI ABYSS following the Campaign Redesign Master Document.`

**Target:** 17 minutes of gameplay, plus about 1 minute of cutscenes. | Hidden evidence cache.

- **World redesign:** Trees and container doors; create quiet entry and concealed cargo zone.
- **Gameplay sequence:** Search facility, discover evidence implicating prior orders, recover cache and exit; optional extra file.

**17-minute plan**

| # | Stage | What the player does | Budget | Notes |
| --- | --- | --- | --- | --- |
| 1 | Quiet entry | Get inside the facility | 2:00 |  |
| 2 | Search the facility | Find where the hidden cargo is kept | 4:00 |  |
| 3 | Match the seal | Compare seal numbers to find the right door | 3:00 | New |
| 4 | Recover the cache | Take it and examine the two dates | 2:30 | Saves here |
| 5 | Shift change | Cross back while a new shift takes its posts | 3:30 | New |
| 6 | Exit | Leave by either way out | 2:00 |  |
|  | **Total** |  | **17:00** |  |

- **Cinematic and dialogue:** Quiet establishing shot; player examines disputed unit seal, redacted operative identifiers and two conflicting dates. Ahmed: “The seal matches, but the dates don’t.” Switch appears in the existing short archived briefing: an authentic instruction differs from Dial’s altered transmission. Do not establish whose signature authorizes the counterfeit or identify Ahmed’s organization definitively yet. **From 04:** one of the conflicting dates falls inside the nineteen days counted on LARYNX. The official record says the team was already dead by then.
- **Replay requirements:** Extra file; no alert; alternate exit.
- **Narrative handoff:** Cache contains encrypted records reference. The mandatory cache includes Kenji’s authentic seal reference and the encrypted archive index. No optional item is a prerequisite.
- **Acceptance:** implement and verify the above plus all ten steps in section 5; confirm the 17-minute plan and checkpoint in section 6.0; preserve original scene identity; commit and stop.

### 12. KEYBOARD KAMIKAZE 1

**Invocation:** `Redesign KEYBOARD KAMIKAZE 1 following the Campaign Redesign Master Document.`

**Target:** 17 minutes of gameplay, plus about 1 minute of cutscenes. | Encrypted records.

- **World redesign:** Crates, barrel stacks, desk and palm assets; stage a temporary records station.
- **Gameplay sequence:** Retrieve encrypted archive through existing interaction. At the same terminal, player explicitly selects or confirms a local COPY before surrendering the transmitted report; this is a mandatory beat of the existing retrieval, not an extra roaming objective. Optional second dataset remains separate. Copy persists in narrative state without requiring an optional mastery item.

**17-minute plan**

| # | Stage | What the player does | Budget | Notes |
| --- | --- | --- | --- | --- |
| 1 | Reach the station | Get to the edge of the records station | 2:00 |  |
| 2 | Restore the power | The terminal is dead. Start the generator, then move before guards come to look | 3:30 | New |
| 3 | Reach the terminal | Cross the desks | 3:00 |  |
| 4 | Archive and copy | Retrieve the archive and make the private copy | 2:00 | Saves here |
| 5 | Wait out the inspection | A guard checks the terminal. Stay hidden close by until he leaves | 2:30 | New |
| 6 | Exit | Leave by the far side | 4:00 |  |
|  | **Total** |  | **17:00** |  |

- **Cinematic and dialogue:** Medium Ahmed approaching terminal; insert screen. Kairo (radio): “Read the archive before you hand it over.” Player opens archive and makes the private copy using existing interaction. Kairo: “Keep one for yourself.” Ahmed hesitates, then complies. Do not reveal his name in the altered authorizations until 14. **From 04:** Kairo's request directly opposes the Commander's order on LARYNX. When Ahmed hesitates, he says: “He told me no copies.” Kairo: “That’s why.”
- **Replay requirements:** Both datasets; ghost; alternate approach.
- **Narrative handoff:** The privately retained archive identifies Dial and an earlier erased operation; Ahmed now possesses a backup the Commander does not know about. It leads to the scene investigation in 13.
- **Acceptance:** implement and verify the above plus all ten steps in section 5; confirm the 17-minute plan and checkpoint in section 6.0; preserve original scene identity; commit and stop.

### 13. VISIONS & VAPOUR

**Invocation:** `Redesign VISIONS & VAPOUR following the Campaign Redesign Master Document.`

**Target:** 17 minutes of gameplay, plus about 1 minute of cutscenes. | Reconstruct earlier incident.

- **World redesign:** Barrels and trees; arrange three evidence locations into a readable environmental sequence.
- **Gameplay sequence:** Inspect three clues, assemble incident report, exit; optional fourth clue.

**17-minute plan**

| # | Stage | What the player does | Budget | Notes |
| --- | --- | --- | --- | --- |
| 1 | Enter the site | Reach the aftermath area | 1:30 |  |
| 2 | First clue | Reach and inspect it | 3:30 |  |
| 3 | Second clue | Reach and inspect it | 3:30 |  |
| 4 | Third clue | Reach and inspect it, including the team photograph | 3:30 | Saves here |
| 5 | Rebuild the incident | Put the three clues in the right order. A wrong order can be tried again | 2:00 | New |
| 6 | Exit | Leave past a team sent to clear the site | 3:00 | New |
|  | **Total** |  | **17:00** |  |

- **Cinematic and dialogue:** Wide aftermath; three short clue inserts during gameplay. Ahmed: “The report left out an entire team.” Use one existing required clue insert as a dated archival visual of Rook with his team before the disappearance (existing model, simple pose or existing animation). This is historical evidence, not a new live encounter or additional cinematic. Include Taji alongside Rook in the same existing dated archival visual; contextualize Rook’s operation without inventing his fate. **From 04:** the team's patch in the archival visual carries the tower scratched on the LARYNX wall. Ahmed now connects the mark to Rook: “The tower. He was on the island.” Six people appear in the picture.
- **Replay requirements:** All evidence; no eliminations; alternate clue order.
- **Narrative handoff:** Report connects Commander to next operation.
- **Acceptance:** implement and verify the above plus all ten steps in section 5; confirm the 17-minute plan and checkpoint in section 6.0; preserve original scene identity; commit and stop.

### 14. VEILED SURGE

**Invocation:** `Redesign VEILED SURGE following the Campaign Redesign Master Document.`

**Target:** 17 minutes of gameplay, plus about 1 minute of cutscenes. | Conflicting orders.

- **World redesign:** Trees, bushes and container doors; create two routes from evidence area to exit.
- **Gameplay sequence:** Recover mission history and open the existing authorization record. The player sees their own operative name attached to falsified orders and the planned scapegoat disposition. Commander orders destruction; the player refuses as a fixed narrative beat and extracts with the mandatory history. Optional second preserved copy remains for mastery only. No branching unlocks. **From 04:** the falsified authorization is for the LARYNX transfer. Ahmed's name appears as the officer who approved moving the five people he was sent to find.

**17-minute plan**

| # | Stage | What the player does | Budget | Notes |
| --- | --- | --- | --- | --- |
| 1 | Enter | Cross the cargo perimeter | 2:00 |  |
| 2 | Find the evidence door | Use two signs to pick the right container door | 3:30 | New |
| 3 | Recover and read | Open the history and the authorization record | 3:00 | Saves here |
| 4 | Lose the retrieval team | After the refusal, a team comes for the file. Stay hidden and move on | 3:30 | New |
| 5 | Exit | Take one of the two routes out | 5:00 |  |
|  | **Total** |  | **17:00** |  |

- **Cinematic and dialogue:** Wide cargo perimeter; player opens the existing document: authentic Switch order, counterfeited authorization with AHMED as approving operative, and separate internal instruction assigning Ahmed to recover evidence and accept sole responsibility. Show this clearly before dialogue. Commander: “Destroy that file.” Ahmed: “Why is my name on it?” Commander: “I can still protect you. Do as I say.” The former mentor is trying to preserve his scapegoat plan; Ahmed refuses. His private copy from 12 prevents a clean cover-up. **From 04:** before refusing, Ahmed says: “Every page. No copies. You already knew what I’d find.” The Commander does not deny it.
- **Replay requirements:** Preserve copy; unseen exit; alternate route.
- **Narrative handoff:** Ahmed has tangible proof he was chosen to recover incriminating evidence and take the fall. The Commander revokes his trust; the independent investigation begins. Retain personal ownership of the evidence regardless of optional copy.
- **Acceptance:** implement and verify the above plus all ten steps in section 5; confirm the 17-minute plan and checkpoint in section 6.0; preserve original scene identity; commit and stop.

### 15. VEIL OF MIST

**Invocation:** `Redesign VEIL OF MIST following the Campaign Redesign Master Document.`

**Target:** 17 minutes of gameplay, plus about 1 minute of cutscenes. | Loss of guidance.

- **World redesign:** Audit existing geometry; use modest fog only if mobile profiling permits; landmarks and readable routes.
- **Gameplay sequence:** Locate three navigation landmarks, recover independent contact coordinates, exit; optional signal log.

**17-minute plan**

| # | Stage | What the player does | Budget | Notes |
| --- | --- | --- | --- | --- |
| 1 | Enter | Radio fades; set off without guidance | 1:30 |  |
| 2 | First landmark | Find it | 3:00 |  |
| 3 | Second landmark | Find it | 3:30 | Saves here |
| 4 | Cross the road | A patrolled road, with no radio warnings | 2:30 | New |
| 5 | Third landmark | Find it and receive the coordinates from Yaaz | 3:30 |  |
| 6 | Exit | Follow the coordinates out | 3:00 |  |
|  | **Total** |  | **17:00** |  |

- **Cinematic and dialogue:** Wide obscured landscape; radio fades. Ahmed: “Commander? ... I’ll find my own way.” During the existing third-landmark/contact-coordinate beat, Yaaz appears briefly as the independent contact, identifies the personnel-record lead and departs: “The records don’t match what happened.” Use an existing compatible character model and short subtitle/gesture; no escort, additional objective or new encounter system. **From 04:** Yaaz also says: “I signed for five from the island. The file says none arrived.”
- **Replay requirements:** All landmarks; optional log; ghost.
- **Narrative handoff:** Coordinates point to personnel records.
- **Acceptance:** implement and verify the above plus all ten steps in section 5; confirm the 17-minute plan and checkpoint in section 6.0; preserve original scene identity; commit and stop.

### 16. PERFORMANCE REVIEW PANIC

**Invocation:** `Redesign PERFORMANCE REVIEW PANIC following the Campaign Redesign Master Document.`

**Target:** 17 minutes of gameplay, plus about 1 minute of cutscenes. | Falsified personnel reports.

- **World redesign:** Shelves, corner desks and storage boxes; distinguish administrative and restricted records rooms.
- **Gameplay sequence:** Compare two personnel records and recover signed authorization; optional unaltered roster.

**17-minute plan**

| # | Stage | What the player does | Budget | Notes |
| --- | --- | --- | --- | --- |
| 1 | Enter the office | Get past reception | 2:00 |  |
| 2 | Public record | Find Rook’s entry in the administrative room | 3:30 |  |
| 3 | Get the pass | Take the restricted-room pass from the supervisor’s office | 3:00 | New |
| 4 | Custody record | Enter the restricted room and compare the two records | 3:30 | Saves here |
| 5 | Signed authorization | Recover it | 2:00 |  |
| 6 | Exit | Leave by a different way | 3:00 |  |
|  | **Total** |  | **17:00** |  |

- **Cinematic and dialogue:** Office establishing shot; insert conflicting reports. Ahmed: “They rewrote the casualty report.”
- **Replay requirements:** Both records; roster; no unnecessary eliminations.
- **Narrative handoff:** Required personnel comparison connects Papyrus’s preserved correspondence with Yaaz’s account: Rook is listed dead/disappeared in the public roster, but the internal custody record documents a live detainee. If verified lore explicitly contradicts survival, use definitive fate evidence instead and adapt the 19–20 closure without changing objective count. Signed authorization identifies remaining supply route. **From 04:** the custody record lists five arrivals from LARYNX after nineteen days, and Rook is one of them. The sixth entry reads “escaped”.
- **Acceptance:** implement and verify the above plus all ten steps in section 5; confirm the 17-minute plan and checkpoint in section 6.0; preserve original scene identity; commit and stop.

### 17. VEIN VOYAGE

**Invocation:** `Redesign VEIN VOYAGE following the Campaign Redesign Master Document.`

**Target:** 17 minutes of gameplay, plus about 1 minute of cutscenes. | Supply network.

- **World redesign:** Barrels and sheltered edges; build distinct staging zones using local geometry.
- **Gameplay sequence:** Trace three shipment points, recover route ledger and exit; optional extra cargo record.

**17-minute plan**

| # | Stage | What the player does | Budget | Notes |
| --- | --- | --- | --- | --- |
| 1 | Enter | Reach the staging area | 1:00 |  |
| 2 | First shipment point | Octane’s missing launch | 3:00 |  |
| 3 | Second shipment point | Trace the next record | 3:00 |  |
| 4 | Third shipment point | Trace the last record | 3:00 |  |
| 5 | Route ledger | Recover it and hear the call from Switch | 3:00 | Saves here |
| 6 | Hunted | A search order goes out. Leave while the patrols close in | 4:00 | New |
|  | **Total** |  | **17:00** |  |

- **Cinematic and dialogue:** Tracking shot across staging area; repeated D-17 code. Kairo: “Follow the records, not the orders.” A recorded call from Switch indicates that the Commander offered safety for Switch’s remaining team in return for Ahmed’s whereabouts. Switch reluctantly gives up Ahmed’s location. Do not add an exposition encounter; reveal the betrayal at the route-ledger or debrief beat. **From 04:** the first shipment record is Octane's launch, reported missing from LARYNX. His recorded note says: “I should have opened the box.”
- **Replay requirements:** All shipment points; extra record; alternate route.
- **Narrative handoff:** Required route ledger ties Octane’s initial transfer to the final cache. Switch’s disclosure gives the Directorate Ahmed’s location; an immediate search order is issued. Ahmed enters Act V hunted rather than merely following another lead.
- **Acceptance:** implement and verify the above plus all ten steps in section 5; confirm the 17-minute plan and checkpoint in section 6.0; preserve original scene identity; commit and stop.

### 18. CRYPTIC AIRFLOW

**Invocation:** `Redesign CRYPTIC AIRFLOW following the Campaign Redesign Master Document.`

**Target:** 17 minutes of gameplay, plus about 1 minute of cutscenes. | Final intelligence cache.

- **World redesign:** Container doors and sheltered edges; separate archive cargo from decoy cargo.
- **Gameplay sequence:** Identify authentic cache using prior mandatory clue, recover it, extract during a scripted Directorate search. Intended extraction becomes unavailable due to Switch’s disclosure and Kenji’s failed plan; open an existing alternate route with clear objective update. Taji remains behind at the obstruction to buy Ahmed time; after player reaches the existing exit, confirm Taji’s death in a brief non-graphic scripted beat. Optional corroborating document stays optional. Use existing patrol/alert hooks; no compulsory player detection, boss or companion AI.

**17-minute plan**

| # | Stage | What the player does | Budget | Notes |
| --- | --- | --- | --- | --- |
| 1 | Enter | Cross the restricted yard | 2:00 |  |
| 2 | Find the real cache | Check the seals to separate archive cargo from decoys | 4:00 | New |
| 3 | Recover the cache | Take it as the search begins | 1:30 | Saves here |
| 4 | Reach the pickup | Get to Kenji’s extraction point. It is gone | 3:00 |  |
| 5 | The other way | Follow the updated objective to where Taji is waiting | 3:30 |  |
| 6 | Escape | Get out while Taji holds the way | 3:00 |  |
|  | **Total** |  | **17:00** |  |

- **Cinematic and dialogue:** Wide restricted yard; close-up authentic seal. Ahmed: “This is enough to name them.” Kenji (radio): “The pickup is gone. They knew.” Taji, visible near the blocked exit: “Go. Get it out.” Taji’s fixed sacrifice occurs after the player completes the escape trigger, not because of player failure. A short credited report confirms he was killed; no mandatory combat or gore. **From 04:** before the final obstruction, Taji confirms who he is in one line: “Six beds. I was the one who got out.” His existing line and sacrifice then follow unchanged.
- **Replay requirements:** Correct cache first; optional corroboration; escape the hunt without individual detection. Scripted general search is not a stealth failure.
- **Narrative handoff:** Cache identifies leadership meeting. Taji’s death and Kenji’s failed extraction turn the investigation personal; the Directorate knows Ahmed is carrying evidence.
- **Acceptance:** implement and verify the above plus all ten steps in section 5; confirm the 17-minute plan and checkpoint in section 6.0; preserve original scene identity; commit and stop.

### 19. BOARDROOM BREACH

**Invocation:** `Redesign BOARDROOM BREACH following the Campaign Redesign Master Document.`

**Target:** 17 minutes of gameplay, plus about 1 minute of cutscenes. | Directorate leadership.

- **World redesign:** Corner desks, shelves and storage boxes; stage meeting room using verified furniture.
- **Gameplay sequence:** Observe scripted leadership conversation while patrols actively search the area; retrieve leadership records from the existing objective, then exit before search closes the safe route. Optional meeting notes remain optional; avoid arbitrary instant-fail timers. The required record includes Rook’s current detention transfer.

**17-minute plan**

| # | Stage | What the player does | Budget | Notes |
| --- | --- | --- | --- | --- |
| 1 | Enter | Get into the building | 2:00 |  |
| 2 | Reach a listening place | Go round through the service rooms | 3:30 | New |
| 3 | Listen | Hear the leadership conversation | 2:30 |  |
| 4 | Leadership records | Recover them and find Rook’s transfer | 3:30 | Saves here |
| 5 | The way back closes | Go round through the offices | 3:00 | New |
| 6 | Exit | Leave before the search reaches you | 2:30 |  |
|  | **Total** |  | **17:00** |  |

- **Cinematic and dialogue:** Over-shoulder NPC conversation; official: “The operation never existed.” Player observes the denial then finds the recent detention transfer record and clear dated archival/current image of Rook alive. Ahmed recognizes that a rescue is possible. If verified lore contradicts survival, use concrete proof of fate instead. Do not force detection. **From 04:** the tower mark is visible beside Rook in the photograph, scratched into a different wall. He is still counting days.
- **Replay requirements:** Full conversation observed; notes; no detection.
- **Narrative handoff:** Leadership records prove the lie and identify defensive compound where Rook is held. The player chooses to act on that lead through the next fixed mission, not a new branch.
- **Acceptance:** implement and verify the above plus all ten steps in section 5; confirm the 17-minute plan and checkpoint in section 6.0; preserve original scene identity; commit and stop.

### 20. RIBCAGE REALM

**Invocation:** `Redesign RIBCAGE REALM following the Campaign Redesign Master Document.`

**Target:** 17 minutes of gameplay, plus about 1 minute of cutscenes. | Secure evidence chain.

- **World redesign:** Bushes, barrels and container doors; perimeter and interior routes with clear landmarks. **From 04:** a small tower scratched beside the holding-room door helps the player find it.
- **Gameplay sequence:** Recover original two evidence components. One existing interaction releases Rook from a scene-local holding room or unlocks existing door, with the second evidence component at that spot; Rook exits independently in a brief scripted sequence, not an escort mechanic. If canon forbids survival, recover definitive fate evidence and a personal artifact at the same spot. Combine components using existing interaction. Dial’s live guidance cuts out, and the route exposed by Switch closes; reach existing alternate extraction by navigating landmarks and patrols. Optional corroboration remains optional; no new objective count.

**17-minute plan**

| # | Stage | What the player does | Budget | Notes |
| --- | --- | --- | --- | --- |
| 1 | Cross the perimeter | Pick the outer or inner route | 2:30 |  |
| 2 | First component | Recover it | 3:30 |  |
| 3 | Find the holding room | Look for the tower mark | 3:30 |  |
| 4 | Release Rook | Open the door, take the second component and combine them | 2:00 | Saves here |
| 5 | No guidance | Dial is cut off and the route is shut. Navigate by landmarks | 4:00 |  |
| 6 | Exit | Reach the other extraction point | 1:30 |  |
|  | **Total** |  | **17:00** |  |

- **Cinematic and dialogue:** Wide compound; Kairo: “Keep both copies. They can erase one.” On opening the existing holding-room interaction, show Rook clearly in person, exhausted but alive (or definitive established fate if incompatible). Rook: “I thought they’d forgotten us.” Ahmed: “Not all of us.” Rook makes his own escape. Dial: “Ahmed, your route is—” Radio cuts out. Switch’s compromised route is shut. Ahmed must navigate without support. Keep the player’s ability to avoid detection. **From 04:** after his existing exchange with Rook, Ahmed returns the unit patch from LARYNX. Rook: “They moved the others last night.” Ahmed: “Then we give them their names back.”
- **Replay requirements:** Both required components and optional corroboration; alternate route; evade individual detection during scripted search.
- **Narrative handoff:** Rook is rescued and his fate is concretely resolved (or definitively established in lore-compatible fallback). Ahmed has the two recovered components; he and Kairo have separate copies, but live support is failing. Proceed to final transmission.
- **Acceptance:** implement and verify the above plus all ten steps in section 5; confirm the 17-minute plan and checkpoint in section 6.0; preserve original scene identity; commit and stop.

### 21. AORTIC ARSENAL

**Invocation:** `Redesign AORTIC ARSENAL following the Campaign Redesign Master Document.`

**Target:** 17 minutes of gameplay, plus about 1 minute of cutscenes. | Expose the Directorate.

- **World redesign:** Containers, barrels and boxes; three distinct zones for evidence, confrontation and extraction.
- **Gameplay sequence:** Secure final records, trigger noninteractive confrontation, transmit evidence via existing fictional terminal and reach extraction. After transmission begins, activate the existing scene’s general search or patrol change; player must get out without compromising the public upload. Kairo keeps the independent backup transmission available at personal risk, so Ahmed cannot rely on a rescue. No compulsory boss or new system; optional extra testimony stays optional. Mission success requires confirmed upload and extraction; never lose the mandatory copy due to a prior optional choice. **From 04:** the LARYNX transfer order is the first item in the transmission.

**17-minute plan**

| # | Stage | What the player does | Budget | Notes |
| --- | --- | --- | --- | --- |
| 1 | Evidence zone | Secure the final records | 4:00 |  |
| 2 | Complete the evidence | Put the chain together | 2:30 | Saves here |
| 3 | Confrontation zone | Reach the terminal through the inner compound | 3:30 |  |
| 4 | Transmit | Refuse the Commander and start the upload | 1:30 |  |
| 5 | Extraction zone | Get out under the general search | 5:30 |  |
|  | **Total** |  | **17:00** |  |

- **Cinematic and dialogue:** Wide compound; Commander over radio: “I kept this country from tearing itself apart. One officer’s name was a price I could live with. I thought I could protect you.” Ahmed: “You made me the price.” Commander: “You were following orders.” Ahmed: “That is exactly why this ends here.” Kairo: “I’ll keep the second copy live. Go.” Final insert confirms public transmission, then gameplay extraction under pressure. Keep within the original cinematic budget using existing shots and short subtitle beats.
- **Replay requirements:** Complete evidence chain; extra testimony; clean extraction.
- **Narrative handoff:** Show public transmission independently confirmed, Rook’s rescue/fate acknowledged and Taji’s sacrifice recognized. Ahmed refuses the Commander’s offered protection, accepts that his name is in the public record and extracts as an independent operative. The Directorate is exposed, not magically eradicated; the Commander’s loss of authority and Ahmed’s choice complete this campaign. Kairo’s whereabouts and Ahmed’s future may remain open, but do not hedge Rook’s established outcome. **From 04:** the public record names all six people from LARYNX. Rook is free and Taji is recognised. The other four are named, with a search under way; do not claim they have been found.
- **Acceptance:** implement and verify the above plus all ten steps in section 5; confirm the 17-minute plan and checkpoint in section 6.0; preserve original scene identity; commit and stop.

## 7. Completion report contract

Return: requested scene and GUID; branch and commit SHA; implemented world changes; cinematic duration and shot list; objectives and mastery; NavMesh and test results; preview paths; measured versus target gameplay duration; remaining blockers and human QA. State explicitly whether any other mission scene changed. For mission 04, report measured gameplay and cutscene time separately, and the combined total against the 15-minute cap. For mission 05, report gameplay with and without the optional backup, cutscene time separately, and the time left on the purge timer. For missions 06 to 21, report gameplay with and without optional objectives, cutscene time separately, the time of each stage against its 17-minute plan, and checkpoint test results. For missions 12, 14 and 18–21, also verify mandatory discovery/copy, skip-safe revelations, scripted route closure with a reachable alternate, loss/cameo consistency and non-detection mastery during a scripted general search. Never mark unexecuted tests passed. Do not proceed to another mission.

## 8. Source references

- https://github.com/h4sashi/lt_ahmed/blob/Solana/Backend/Commerce/deploy/pack-pricing-catalogue.sql — verified 11-character catalogue and specialties; not proof of character lore or model compatibility.

- https://github.com/h4sashi/lt_ahmed/blob/Solana/ProjectSettings/EditorBuildSettings.asset
- https://github.com/h4sashi/lt_ahmed/blob/a197c8d1538a494a5260782adc00194f3ace744b/Docs/CampaignBodyHiding-placements.json
- https://github.com/h4sashi/lt_ahmed/blob/a197c8d1538a494a5260782adc00194f3ace744b/Packages/manifest.json
- https://github.com/h4sashi/lt_ahmed/commit/a197c8d1538a494a5260782adc00194f3ace744b

This specification is a proposed creative direction, not a claim that the levels have been redesigned or runtime-tested. Full prefab availability, release roster and animation compatibility must be checked in the local Unity project.
