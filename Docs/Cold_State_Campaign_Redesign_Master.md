# COLD STATE — Campaign Redesign Master
Sleepy Sailor Interactive | Codex execution specification | 15 December 2026 | Dramatic campaign revision (20 December 2026) | LARYNX LABYRINTH story revision (22 December 2026) | MEMO MELTDOWN 15-minute revision (23 December 2026) | SINUS SECRETS level design (23 December 2026) | 17-minute standard for missions 06–21 (23 December 2026) | Voicebox Vale level design (23 December 2026) | VOCAL CORD VORTEX level design (24 December 2026) | SILENT WHIRLWIND level design (24 December 2026) | ARCANE BREEZE level design (24 December 2026) | ALVEOLI ABYSS level design (24 December 2026) | KEYBOARD KAMIKAZE 1 jungle crash design (25 December 2026) | VISIONS & VAPOUR level design (25 December 2026) | VEILED SURGE level design (25 December 2026) | VEIL OF MIST level design (25 December 2026) | PERFORMANCE REVIEW PANIC level design (25 December 2026) | VEIN VOYAGE level design (26 December 2026) | Nigerian setting rule, with 09, 13 and 14 reworked to match (26 December 2026)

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

**Setting rule (Hanzo, 26 December 2026): the game is Nigerian-inspired.** Every level must look like it could be in Nigeria.

- **Land:** red earth, palms, plantain, tall green hardwoods, mangrove and lagoon in the south; dry grass, bare rock and harmattan dust in the north.
- **Weather:** rain, heat haze, harmattan dust, dry season. No snow, no pine or fir trees, no autumn colours.
- **Buildings and props:** zinc roofs, block walls, containers, generators, jetties, ordinary trucks. Keep them plain and used.
- **Tone:** calm and believable. Tension comes from guards, waiting and what Ahmed learns, not from big set pieces.
- Section 17 still describes pines and mountains and is waiting to be reworked. Do not build it as written.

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
| TAJI / character:taji | Assault Operative | The sixth detainee, who escaped the 04 holding unit; prior victim-team member (10, 13); aids Ahmed during hunt (18), sacrifices her chance to escape and is confirmed killed in a non-graphic scripted beat. |
| YAAZ / character:yaaz | Support Specialist | Reluctant former Directorate support operative (15); risks exposing her own role by supplying personnel lead (16); owns the records thread with Papyrus. |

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

**Story in one paragraph:** The relay record was copied to a watch team at WHIRLWIND. Ahmed drives out to a thick forest at midnight, in the dry season, finds them there and does nothing but watch, through binoculars. In the first clearing, files marked D-17 are loaded onto a truck. In the second, six field packs are laid out in a line, and the sixth is empty. He follows the truck on foot to a third clearing, where soldiers are burning six folded beds. He knows those beds: they were on LARYNX. Kenji, a stranger who was watching from the same trees, tells him where the truck came from: an old storage site that is supposed to be closed.

- **World redesign:** A Nigerian forest at midnight in the dry season (look changed from autumn on 26 December 2026): palms, plantain and tall green hardwoods under a full moon, red earth roads and footpaths, and dark blue haze between the trunks. Three clearings work like three small stages, joined by one dirt road. The player stays in the trees around them, on narrow footpaths. It should feel quiet, open and exposed, not like another base.
- **Light:** cool moonlight everywhere, just bright enough that the footpaths, Ahmed and the guards can always be read on a phone in daylight. Warm light only where people are: camp lamps, a glow inside the tents, the truck's headlights and the fire. Warm light always means danger, so the player can plan a route from the light alone.
- **Light is a look, not a rule.** Guards see the same distance in light and in shadow, because the project has no light-based detection. Keep every hide and footpath out of the warm pools, so that what the player sees and how guards behave agree.
- **Leaf drifts at night:** keep them bright enough to notice. Add a faint moonlit edge to the drift material if they are hard to see.
- **Performance:** one shadow-casting moonlight. Use baked or shadowless lights for the camp lamps and the fire, and glowing materials for the headlights, with one real headlight cone on the moving truck. Ahmed's car needs its own only during cutscene 1.
- **Night levels nearby:** 04 and 05 are also set at night. This one is told apart by its palms and red earth, the moon and the fire.
- **Assets:** `Palmtree1` and `TropicalPalmPC` (Lowpoly Style), and from PolygonMilitary `SM_Env_Tree_Large_01` and `02` (palms), `SM_Env_Tree_Bush_01` and `SM_Env_Tree_01` (plantain), `SM_Generic_Tree_01`, `03` and `04`, bushes, ferns, stumps, tents, trucks, crates and camouflage nets. Do not use `SM_Generic_Tree_02`, which is a pine. Tint copies of the generic tree material to deep greens; do not change the shared material. Folded beds, field packs, logs, dry leaves and a few red termite mounds are simple low-poly shapes.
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

- **Binoculars** (decided 24 December 2026): Ahmed watches through binoculars. Use the project's own model, `SM_Item_Binoculars_01` in PolygonMilitary. They are ordinary binoculars, not night vision, so the moonlight and the colours of the forest stay.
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

- **Drifts of dry brown leaves** lie across the footpaths, as in any forest in dry season. Walking or running through one is loud. Crouching through it is quieter but still heard by a guard close by.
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
| 7. The old site | Reach the car | 10 s | Ahmed looks back through the blowing leaves | Kenji (radio): “That truck came from the old storage site. It's supposed to be closed.” |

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

**Target:** 17 minutes of gameplay for a normal first clear, plus 1:10 of cutscenes. One checkpoint (section 6.0). | Abandoned operation.

**Story in one paragraph:** Kenji named an old storage site that is supposed to be closed. Ahmed walks in through the dead side: dust, wrecks and open containers, with a working base in plain sight across a dry channel. An old photograph shows that a field unit was once stationed here. Three small signs lead him to a container already marked as searched. Inside are bedding, an empty meal tray and the roof-vent cover from the LARYNX holding unit. The sixth person got out and hid here. Ahmed takes an operation tag. Then a patrol comes to search the yard, and he has to use the same trick that hid the sixth person. The back of the tag names another store: Alveoli.

- **World redesign:** Two flat rises of land in a dried-out salt lake, at midday, under a pale sky with dust in the wind. **West, the deserted storage:** bone-coloured ground, dead white trees, rust, open containers, wrecks. **East, the occupied sector:** green grass, clean concrete, bright containers, lamps, a helicopter ready to fly. A dry channel 14 units wide runs between them, with a road bridge and an old pipe. The player should be able to see the living side from the dead side almost all the time.
- **Two helicopters:** a burnt-out one in the west and a working one in the east. They say what happened here without words.
- **How it differs from its neighbours:** 04 is an island at night, 06 a freight yard at sunset, 09 a forest at midnight. This one is white, dry and bright. The west has no sound but the wind; radio chatter and engines begin at the bridge.
- **Assets:** the project's Synty containers, dead trees, destroyed vehicles, destroyed tents, fallen guard tower, barracks, tents, transport helicopter, helipad and crates. Bleach copies of the dead tree material; do not change the shared one. The blue cloth, water can, meal tray, chalk crosses and vent cover are simple low-poly shapes. Use the same vent model as in 04.
- **What is in the scene now:** two islands joined by a bridge, 20 containers, dead trees, helicopters, 20 guards, two inactive objectives (“Force your way to the bridge”, “Go back to exfil”) and an old hostage briefing. The two islands and the bridge stay as the idea of the level. Replace the objectives and the briefing, and switch off the hostage. Keep the scene and its GUID.
- **Images:** overview, gameplay view, layout map, cutscene sheet and a sheet of the trail and the evidence (`Arcane_Breeze_01` to `05`). Copy them to `Docs/CampaignRedesign/Evidence/arcane-breeze/` before starting.

**17-minute plan**

| # | Stage | What the player does | Budget | Notes |
| --- | --- | --- | --- | --- |
| 1 | Approach | Enter the deserted storage area through the old west gate | 2:00 |  |
| 2 | Search the site (0/3) | Inspect the equipment shed, the stores and the duty board, in any order | 4:00 |  |
| 3 | Follow the trail | Three small signs lead to the hideout and the vent cover | 3:00 | New |
| 4 | Recover the tag | Look round the hideout and take the operation tag | 1:30 | Saves here |
| 5 | Slip the sweep | A patrol searches the deserted yard. Get past it to the channel | 3:30 | New |
| 6 | Extract | Cross the occupied sector to the east gate | 3:00 |  |
|  | **Gameplay total** |  | **17:00** |  |
|  | **With the optional load list** | In the burnt-out helicopter | **17:45** |  |
|  | **Seven cutscenes, counted separately** |  | **1:10** |  |

**The three places in stage 2**

| Place | What is there | What it tells the player |
| --- | --- | --- |
| Equipment shed | A dead radio and a dated photograph | A field unit was stationed here |
| Stores | Empty shelves, thick dust, and one clean square where a water can stood | Someone took water, and not long ago |
| Duty board | “SEARCH ORDER: ORANGE CROSS = SEARCHED. DO NOT OPEN AGAIN.” | How the searches work. This is the rule for stage 5 |

- The duty board is required, so every player knows the rule before the sweep.

**Following the trail**

| Sign | Where | What it looks like |
| --- | --- | --- |
| 1. The cloth | On the dead tree behind the north row | A strip of blue blanket, moving in the wind |
| 2. The water can | Under the old water tank | A blue can, wet ground, and footprints going west |
| 3. The cross | On the ground at the last container | An orange cross like the ones on the duty board, but drawn unevenly, by another hand |

- Each sign can be seen from the one before it. Blue is used for nothing else in the west.
- **The breeze:** the hideout has a hole in its roof, and the wind makes it hum. The hum gets louder as the player comes closer. It is a second help, never the only one.
- **In the hideout:** a sleeping bag, the rest of the blue blanket, a canteen, the empty meal tray and the vent cover. The tray is stamped “6”. Ahmed may note the six; he does not explain it.

**The sweep: what makes this level different**

- **Trigger:** control returns after cutscene 6. Ahmed is in the hideout, in the north-west corner. A truck has parked across the west gate, so he cannot leave the way he came. Use `MissionComplication` to replace “Leave by the west gate” with “Get past the search”.
- **Four searchers cross the yard from east to west,** one in each lane: back path, north lane, road, south lane. The north lane, the road and the south lane have three open containers each, nine in all. The searcher on the back path only looks between the rows.
- **At each open container** the searcher stops at the door, looks inside for 6 seconds, sprays an orange cross on the ground and moves on.
- **They never look twice.** Once a container has its cross, it is safe for the rest of the mission. An unmarked one is not: hiding in it when the searcher arrives means being seen.
- **So there are two ways through:** slip between the rows and cross behind a searcher, or wait beside a container and step in as soon as it is marked.
- **The hideout has its own cross,** so nobody opens it. The player may stay there as long as he likes. When the line has passed, the searchers turn round and patrol their lanes, so waiting is safe but the walk is harder.
- **If a searcher hears something** he goes to look, then carries on where he stopped. He never skips a container.
- **Being seen does not fail the mission** (decided 24 December 2026). Use the project's normal alert: the player can break away and hide again. Staying unseen is rewarded by the “ghost” mastery instead.
- **Timing:** about 20 seconds for each container and 1.5 units per second between them, so the line takes about two minutes. Tune by playing.
- **Code needed:** one small script that gives a guard an ordered list of containers to visit, with a wait and a cross at each, and one flag on each container that says it has been searched. Pause it while the guard investigates. Nothing in the shared guard AI changes.

**Across the channel**

| Way | Shorter | Quieter |
| --- | --- | --- |
| Over the channel | Road bridge, past the guard post (G1) | Old pipe in the north: narrow and loud when running, silent when crouched |
| Through the occupied sector | South path behind the barracks, past G4: about 100 units from the bridge | North path behind the helipad, past G6: about 95 units from the pipe |

- Both ways over can be combined with both paths. The east gate is the only way out.

**Cutscenes (1:10 in total)**

| # | Trigger | Length | Shots | Dialogue |
| --- | --- | --- | --- | --- |
| 1. The deserted yard | Mission start | 10 s | Wide over the old gate, dust blowing through the containers | None |
| 2. The other side | Follows 1 | 8 s | Across the channel: green, tidy, guarded | None |
| 3. The gate | Follows 2 | 8 s | Ahmed walks in; blend to gameplay | None |
| 4. The equipment | Inspect the shed | 10 s | Ahmed at the table; insert of the photograph | Ahmed: “Someone was here before us.” |
| 5. The hideout | Enter the hideout | 14 s | From the bed towards the door: tray, vent cover, the cross outside; close on the vent cover | Ahmed: “The vent cover from LARYNX. The sixth one got out.” |
| 6. The sweep | Take the tag | 10 s | A truck comes over the bridge; soldiers spread out | Guard (radio): “Check every container. Mark the ones you've done.” |
| 7. The tag | Reach the east gate | 10 s | Ahmed on the road, looking back; insert of the back of the tag | Ahmed: “Another store. Alveoli.” |

- **The photograph** shows Taji standing in this yard, with a date and the unit number. It is the archival image this brief asks for. Ahmed does not name the person.
- **The tag:** front, “FIELD UNIT 4 / OPERATIVE 06”. Back, scratched by hand: “ALVEOLI”. The unit number matches the photograph.
- **Do not go further.** Do not say who the sixth person is, whether that person is alive, or anything about Rook. All of that is for later missions.
- **Taji is a woman** (decided 24 December 2026), as in the project's model. Use “she” in every mission from here on. In this mission Ahmed does not know who hid here, so he says “the sixth one”, never “he” or “she”.
- **Live cutscenes:** play them with the character the player chose (section 5, step 6). If that is Taji, use a stand-in in the photograph.
- **Optional load list:** in the burnt-out helicopter. “FIELD UNIT 4. SIX OUT. NONE BACK.” It never blocks progress, and nothing later depends on it.
- **Interludes:** cutscenes 1 to 3 are the opening (26 s) and 7 is the ending. Cutscenes 4 to 6 are allowed in addition to section 5.
- **Skip and evidence:** the photograph, the search order, the vent cover and both sides of the tag must appear on readable evidence cards, so that skipping a cutscene hides nothing.
- **Voice:** timed subtitles with voice slots until recordings are supplied.

**Reference layout (local X, Z)**

Choose where the origin sits in the scene, then add it to every position below. X runs east and Z north. These come from an illustration, not from Unity: correct them against real colliders and the baked NavMesh.

| Area | Position | Purpose |
| --- | --- | --- |
| Deserted storage | X 0 to 90, Z 0 to 92 | Stages 1 to 5 |
| Dry channel | X 90 to 104 | 7 units deep; cannot be entered |
| Occupied sector | X 104 to 168, Z 0 to 92 | Stage 6 |
| South lane, road, north lane, back path | Z 18, 40, 60.4 and 80.6 | One searcher in each |

| Objective or prop | Position |
| --- | --- |
| Player start | (-6, 38.4), outside the west gate |
| Equipment shed | (37, 10.4), table at (38, 12.4) |
| Stores | (75.5, 12.6) |
| Duty board | (83.4, 66.4), read from the south |
| Sign 1, cloth | (58, 82.7) |
| Sign 2, water can | (45.8, 81.9) |
| Sign 3, cross | (24.9, 79.4) |
| Hideout | (15.5, 79.4), door to the east |
| Operation tag | (12.1, 78.5), on the box beside the bed |
| Burnt-out helicopter, load list | (60, 53.6) |
| Open containers, north lane | doors at (74, 62), (53, 62), (32, 62) |
| Open containers, road | doors at (71, 43), (49, 43), (27, 43) |
| Open containers, south lane | doors at (74, 21), (52, 21), (30, 21) |
| Road bridge | X 87 to 107, Z 40 |
| Pipe | X 86 to 108, Z 77.3 |
| East gate | (165, 40); exit on the road at (172, 40) |

**Guards**

Thirteen. The scene has 20 guard objects; reuse thirteen and leave the rest inactive. Do not create a new enemy type.

| Guard | Start post | Patrol | When the sweep starts |
| --- | --- | --- | --- |
| G1 | (110.6, 41.6) | Bridge post; looks west, turns to look east every 12 seconds | No change |
| G2 | (126, 56.6) | Tents and helipad, west side | No change |
| G3 | (139, 41.4) | East road, X 120 to 156 | No change |
| G4 | (135.4, 16) | Between the barracks, down to the south path and back | No change |
| G5 | (152.6, 46.8) | Parked vehicles, up to the east tent | No change |
| G6 | (146.4, 77.4) | North path, X 120 to 152 | No change |
| G7 | (161.4, 40.4) | Inside the east gate; walks Z 34 to 46 | No change |
| G8 | (84, 40.4) | The only guard in the west: walks the road to the west gate and back | Becomes the searcher on the road |
| G9, G10, G11 | Arrive with the truck | None | Searchers in the south lane, north lane and back path |
| G12, G13 | Arrive with the truck | None | Hold the west gate at (6.6, 43.6) and (7.4, 36.4) |

- **The west is almost empty on purpose.** G8 is enough to keep the player careful in stages 1 to 4, and he shows the way to the bridge. Do not add more.
- **Arrival:** the truck and its five guards come over the bridge during cutscene 6. None may see the player for the first 10 seconds.
- **Slower loops:** each walking patrol pauses 6 to 10 seconds at each end and turns to look before moving on. Aim for a safe gap of at least 8 seconds on every required crossing.
- **Body hiding:** seven proposed spots, at (10, 20), (56, 24), (67, 65), (36, 44), (117.6, 66), (124, 14) and (150, 13). The existing plan already lists seven for this scene. Validate every one. If a body lies in a container, a searcher finds it, unless the container already has its cross.
- **Camera:** the containers are 5.5 units high and hide the player from the south. Put every open container, closed container and wreck in the existing `MissionOccluders`, and test the camera along each lane.
- **Readability:** the ground is pale and the light is strong. Give Ahmed a clear dark shape against it, and keep the crosses at least 2.5 units wide so they read on a phone.
- **Mobile performance:** one shadow-casting sun, no real-time lamps in the west, one pooled particle system for the dust.
- **Pacing check:** the required route is about 440 units, roughly 65 seconds at the player's speed of 7 units per second. The time must come from searching, following the signs and timing the sweep. If a normal first clear is under 16 minutes, slow the searchers first. If it passes 18 without the load list, shorten their route by one container each. Record measured times; the budgets above are estimates.
- **Replay requirements:** All clues, including the load list; pipe route; ghost (never detected); gameplay under 14:00.
- **Narrative handoff:** The tag names ALVEOLI and sends Ahmed to mission 11. It links Taji and Rook's former team to the hidden cache; it does not resolve Rook's fate. **From 04:** this is where the sixth person hid after escaping. Whether that person survived stays open until 18.
- **Acceptance:** implement and verify the above plus all ten steps in section 5; confirm the 17-minute plan and checkpoint in section 6.0; confirm that the three places work in any order, that each sign can be seen from the one before, that every open container gets its cross exactly once, that a marked container is never opened again, that hiding in an unmarked one is discovered, that the hideout is never opened, that a searcher continues where he stopped after a noise, that a retry from the checkpoint starts the sweep from the beginning with no crosses, that both ways over the channel and both paths work, that no guard cuts through a fence, that all seven cutscenes restore control and work with at least three characters, and that the measured time is reported; preserve original scene identity; commit and stop.

### 11. ALVEOLI ABYSS

**Invocation:** `Redesign ALVEOLI ABYSS following the Campaign Redesign Master Document.`

**Target:** 17 minutes of gameplay for a normal first clear, plus 1:12 of cutscenes. One checkpoint (section 6.0). | Hidden evidence cache.

**Story in one paragraph:** The tag leads Ahmed to Alveoli, an old quarry in a wet forest. Container doors are set into its rock walls, one after another, each with its own seal. A delivery book says that the belongings of Field Unit 4 were brought to the bottom. A seal slip tells him which door is the right one. Behind it is a box of papers. The unit seal on them is genuine, but two dates disagree: the official report says the team was dead at a time when someone on LARYNX was still signing for their meals. A recording by Switch says “Hold all six.” The order that was sent said the opposite. Then a horn sounds, the guards change over, and Ahmed has to get out through a pit full of new faces. The box also holds an encrypted index. To read it he needs a terminal.

- **World redesign:** A deep pit in a dark green forest, in steady rain near dusk. Three levels: the forest rim, a wide ledge 6.5 units down, and the floor 13 units down. Eleven container doors sit in the north walls: A to E on the ledge, 1 to 6 on the floor. In the middle of the floor is an open shaft with no visible bottom, under a yellow crane. The doors are the air sacs and the shaft is the abyss.
- **How it differs from its neighbours:** 09, 10 and 11 are a forest at night, a white salt lake at midday and a wet green pit at dusk. This is the first mission that goes down instead of across. From the rim the player can see the whole way in and the whole way out.
- **Light:** cool, wet daylight, with warm lamps over the doors and along both levels. The lit yellow number over each door must be readable from the ledge above.
- **Assets:** the project's Synty generic trees, rocks, containers, crates, pallets, barrels, truck, guard tower and fences. Rock walls, ramps, steps, crane, shaft rail and the three huts are simple low-poly shapes. The scene already has a rain effect; reuse it.
- **What is in the scene now:** a ruined town in the rain with burning cars, 23 guards, trees, containers with doors, and two inactive objectives (“Retrieve the packages in the warehouse”, “Go back to exfil”). Replace the town with the pit. Keep the rain, the trees and the container doors, and keep the scene and its GUID. The audit reports six missing components in this scene: find and fix them first.
- **Levels and height:** build ramps and steps at 30 degrees or less, with rails, and bake the NavMesh across them. No jumping and no climbing. The shaft is fenced off and cannot be entered; it is not a hazard.
- **Images:** overview, gameplay view, layout map, cutscene sheet and a sheet of the seal puzzle and the evidence (`Alveoli_Abyss_01` to `05`). Copy them to `Docs/CampaignRedesign/Evidence/alveoli-abyss/` before starting.

**17-minute plan**

| # | Stage | What the player does | Budget | Notes |
| --- | --- | --- | --- | --- |
| 1 | Quiet entry | Through the gap in the fence and down the metal steps to the ledge | 2:00 |  |
| 2 | Search the facility (0/2) | Read the delivery book in the office and find the seal slip in the seal hut | 4:00 |  |
| 3 | Match the seal | Go down to the floor and compare the seals on six doors | 3:00 | New |
| 4 | Recover the cache | Take the box and examine the two dates | 2:30 | Saves here |
| 5 | Shift change | Get off the floor while the guards change over | 3:30 | New |
| 6 | Exit | Leave by the main gate or the old rail tunnel | 2:00 |  |
|  | **Gameplay total** |  | **17:00** |  |
|  | **With the optional extra file** | In the pump house on the ledge | **17:45** |  |
|  | **Seven cutscenes, counted separately** |  | **1:12** |  |

**Stage 2: two things to find, in any order**

| Place | What is there | What it tells the player |
| --- | --- | --- |
| Office, north-west of the ledge | Delivery book: “FIELD UNIT 4, PERSONAL EFFECTS. STORED BELOW, DOORS 1 TO 6.” | Where: on the floor |
| Seal hut, east of the ledge | Seal slip with a number, a mark and three notches | Which: what the right seal looks like |

**Stage 3: matching the seal**

- Every door on the floor has a round lead seal beside it. Hold to look closer. The slip stays in the corner of the screen, so nobody has to remember it.
- Three things must match: the number, the mark in the middle and the count of notches on the edge. Every wrong door differs from the slip in at least one.

| Door | Number | Mark | Notches | Same as the slip? |
| --- | --- | --- | --- | --- |
| Slip | 6184 | Triangle | 3 | |
| 1 | 6148 | Triangle | 3 | Number is different |
| 2 | 6184 | Square | 3 | Mark is different |
| 3 | 6184 | Triangle | 2 | Notches are different |
| 4 | 6184 | Triangle | 3 | **Yes** |
| 5 | 6814 | Triangle | 3 | Number is different |
| 6 | 6184 | Circle | 4 | Mark and notches are different |

- **Breaking the wrong seal** makes a loud snap. The nearest guard comes to look, and the door stays shut. The player can try again. It does not fail the mission.
- Keep the answer the same on every play. The door number is never given in words.
- Do not rely on colour. Numbers and shapes must be readable at phone size.

**Shift change: what makes this level different**

- **Trigger:** control returns after cutscene 6. A horn sounds. Use `MissionComplication` to switch the first shift off its patrols and send in the second.
- **What the player sees:** all nine guards of the first shift stop their patrols and walk to the west ramps. Eight new guards walk down the same way and spread out to **different posts**.
- **The quiet window:** for about 40 seconds the east half of the pit is empty, and the west ramps are full of people. After that, the new shift is in place.
- **What it asks:** the routes the player learned on the way in no longer work. He must read the pit again. This is the reason for the whole stage.
- **Walking guards can still see him.** A guard on his way in or out reacts as usual.
- **Fairness:** the horn is also shown on the HUD (“Shift change”). New guards never appear from thin air: they come through the main gate. None may see the player for the first 10 seconds.
- **No timer.** A player who waits only has to deal with the second shift.
- **Leaving guards** are switched off at the gate, once they are out of sight. If one of them is chasing the player or investigating, he stays until he has finished.
- **Takedowns:** a guard who was taken out does not walk to the gate, and nobody goes to look for him. A body lying on the west ramps or beside a new post is found.
- **Code needed:** one small script that holds two lists of guards with their posts, and moves each guard to a post at a normal walk. Nothing in the shared guard AI changes.

**Ways out**

| Choice | Main gate | Rail tunnel |
| --- | --- | --- |
| Where | Up both west ramps: about 120 units from door 4 | East wall of the floor: about 55 units from door 4 |
| Condition | None | Its barred gate must be opened first, with the red switch in the pump house |
| Risk | Two of the new guards stand along it | Short and open, past the new guard at the steps |

- The pump house also holds the optional extra file, so exploring early pays off later. If the switch has not been used, the main gate is always open.

**Cutscenes (1:12 in total)**

| # | Trigger | Length | Shots | Dialogue |
| --- | --- | --- | --- | --- |
| 1. The pit | Mission start | 10 s | Quiet and wide from the rim: rain, lamps, the shaft | None |
| 2. The doors | Follows 1 | 8 s | Along the numbered doors on the floor | None |
| 3. The way down | Follows 2 | 8 s | Ahmed goes through the gap in the fence; blend to gameplay | None |
| 4. Two dates | Take the box | 16 s | Ahmed at the table inside door 4; insert of the two papers | Ahmed: “The seal matches, but the dates don't.” |
| 5. The recording | Follows 4 | 12 s | An old recording on a small screen | Switch (recording): “Hold all six. Nobody moves until I say so.” |
| 6. The horn | Follows 5, when the player leaves the store | 8 s | New guards come down the ramp in the rain | Guard (radio): “Shift change. New posts.” |
| 7. The index | Reach either way out | 10 s | Ahmed looks back; insert of the index | Ahmed: “It's locked. I need a terminal.” |

**What is in the box**

| Paper | Says | Meaning |
| --- | --- | --- |
| Unit seal | A genuine seal, with the names of six operatives blacked out | The papers are real. Someone hid the names |
| Official report | “FIELD UNIT 4. ALL SIX LOST IN ACTION. 3 OCT.” | The team was declared dead |
| Meal receipt, LARYNX | “SIX MEALS. 9 OCT. DAY 11 OF 19.” | Six days later, six people were still being fed |
| Recording | “Hold all six. Nobody moves until I say so.” | Marked “REC 0398, 21:04”, six minutes before the order in 08 went out under Switch's name. The two disagree |
| Seal reference | “AUTHENTIC SEAL. REFERENCE: KENJI.” | Needed again in 18 |
| Archive index | Encrypted. “OPEN AT RECORDS STATION KEYBOARD.” | Leads to mission 12 |

- **Do not name Dial.** The transmission that was changed is Dial's, but 08 keeps that name secret until 12. Show only that the recording and the sent order disagree. Ahmed does not say who changed it.
- **Do not go further.** Do not show whose signature approved the false order, and do not say which organisation the seal belongs to. Do not put names to the six.
- **Switch must sound calm and honest.** He is protecting them here.
- **Taji** is a woman; nothing in this mission refers to her by name.
- **Live cutscenes:** play them with the character the player chose (section 5, step 6). If that is Switch, keep the recording as sound only, with a dark screen. If it is Kenji, nothing changes: he is only a name on a card.
- **Optional extra file:** in the pump house. “FIELD UNIT 4, EFFECTS RECEIVED 1 OCT.” Their belongings were put into store two days before they were declared dead. It never blocks progress, and nothing later depends on it.
- **Interludes:** cutscenes 1 to 3 are the opening (26 s) and 7 is the ending. Cutscenes 4 to 6 are allowed in addition to section 5. Cutscenes 4 and 5 can be skipped separately.
- **Skip and evidence:** all six papers must appear on readable evidence cards, so that skipping a cutscene hides nothing.
- **Voice:** timed subtitles with voice slots until recordings are supplied.

**Reference layout (local X, Z, and height)**

Choose where the origin sits in the scene, then add it to every position below. X runs east and Z north. These come from an illustration, not from Unity: correct them against real colliders and the baked NavMesh.

| Area | Position | Height |
| --- | --- | --- |
| Forest rim | Outside X 4 to 156, Z -2 to 94 | 0 |
| Ledge | Between the rim and the floor | -6.5 |
| Floor | X 38 to 130, Z 17 to 71 | -13 |
| Shaft | Centre (86, 38), radius 8.5, rail at 9.4 | No bottom |

| Way between levels | From | To |
| --- | --- | --- |
| Metal steps (quiet entry) | (47, -3.5), rim | (47, 10.5), ledge |
| Main ramp | (4.5, 48), rim | (27, 48), ledge |
| Floor ramp | (37, 36), ledge | (60, 36), floor |
| East steps | (131.5, 53), ledge | (115, 53), floor |

| Objective or prop | Position |
| --- | --- |
| Player start | (-30, 12), on the forest path |
| Gap in the fence | (47, -7) |
| Delivery book | (22.6, 77.8), in the office |
| Seal slip | (139.8, 43.8), in the seal hut; door to the south |
| Pump house: extra file and red switch | (132.6, 81.7) and (137, 82.4) |
| Doors 1 to 6 | X 56, 66.6, 77.2, 87.8, 98.4 and 109, on the north wall of the floor |
| The box | (89, 77.2), inside door 4 |
| Main gate | (-3, 48) |
| Rail tunnel | (129, 35.3) |

**Guards**

Nine in the first shift and eight in the second, never more than seventeen in the scene. It has 23 guard objects; reuse seventeen and leave the rest inactive. Do not create a new enemy type.

| First shift | Start post | Patrol |
| --- | --- | --- |
| A1 | (29, 49) | Ledge, west side, Z 26 to 64 |
| A2 | (40, 74) | Ledge, north-west, X 38 to 64 |
| A3 | (74, 74.4) | Ledge, north, X 68 to 98 |
| A4 | (127, 72) | Ledge, north-east, X 108 to 128 |
| A5 | (133, 33) | Ledge, east side, Z 22 to 50. Passes the seal hut |
| A6 | (66, 14.4) | Ledge, south side, X 52 to 104 |
| A7 | (54, 55) | Floor, west, Z 46 to 62 |
| A8 | (92, 55) | Floor, in front of doors 3 to 5 |
| A9 | (118, 42) | Floor, between the east steps and the tunnel |

| Second shift | New post | Patrol |
| --- | --- | --- |
| B1 | (31, 44) | Stands at the foot of the main ramp; turns every 8 seconds |
| B2 | (58, 78) | Ledge, north, X 46 to 84 |
| B3 | (110, 80) | Ledge, north-east, Z 72 to 84 |
| B4 | (136, 62) | Ledge, top of the east steps |
| B5 | (100, 9) | Ledge, south side |
| B6 | (63, 42) | Foot of the floor ramp, Z 30 to 50 |
| B7 | (78, 62) | Floor, in front of doors 1 to 4 |
| B8 | (108, 50) | Foot of the east steps, towards the tunnel |

- **Slower loops:** each walking patrol pauses 6 to 10 seconds at each end and turns to look before moving on. Aim for a safe gap of at least 8 seconds on every required crossing, in both shifts.
- **Seeing down:** `FieldOfView` checks a sphere and a straight line in 3D, so a guard near the edge of the ledge can see a player on the floor below. The cone drawn on the ground does not show that, which would feel unfair. Put an invisible collider on the obstacle layer along the edge of the ledge and the rim, so that a guard sees only his own level, plus the ramp or steps he stands on. Leave the ramps open. Do not change `FieldOfView`.
- **Hearing** works across levels as it does now. Loud sounds on the floor can bring a guard from the ledge.
- **Body hiding:** eight proposed spots, at (33, 87), (14, 33), (60, 11), (126, 14), (147, 57), (102, 81), (62, 65) and (113, 25). The existing plan already lists eight for this scene. Validate every one.
- **Camera:** all doors face south, towards the camera, and there are none in the south walls. When the player stands close to a south wall, the wall comes between him and the camera: add those walls to `MissionOccluders`, and test every ramp in both directions.
- **Mobile performance:** many small lamps are expensive. Use glowing panels for the door lamps and bake their light. One shadow-casting light for the sky. Rain only near the camera, using the existing effect.
- **Pacing check:** the required route is about 520 units, roughly 75 seconds at the player's speed of 7 units per second. The rest must come from patrols, comparing the seals and reading the new shift. If a normal first clear is under 16 minutes, lengthen patrol loops and guard pauses first. If it passes 18 without the extra file, move the seal hut closer to the east steps first. Record measured times; the budgets above are estimates.
- **Replay requirements:** Extra file; no alert; alternate exit (rail tunnel); right door at the first try; gameplay under 14:00.
- **Narrative handoff:** The mandatory box holds Kenji's authentic seal reference, used in 18, and the encrypted archive index, which sends Ahmed to the records station in 12. No optional item is needed.
- **Acceptance:** implement and verify the above plus all ten steps in section 5; confirm the 17-minute plan and checkpoint in section 6.0; confirm that the book and the slip can be found in either order, that only door 4 opens, that a wrong seal is recoverable, that the seals are readable on a phone, that every guard of the first shift leaves and every guard of the second reaches his post without cutting through a wall or rail, that a retry from the checkpoint starts before the horn with the first shift in place, that both ways out work and the tunnel stays shut until its switch is used, that nobody can fall into the shaft, that all seven cutscenes restore control and work with at least three characters, including Switch, and that the measured time is reported; preserve original scene identity; commit and stop.

### 12. KEYBOARD KAMIKAZE 1

**Invocation:** `Redesign KEYBOARD KAMIKAZE 1 following the Campaign Redesign Master Document.`

**Target:** 17 minutes of gameplay for a normal first clear, plus 1:06 of cutscenes. One checkpoint (section 6.0). | Encrypted records.

**Story in one paragraph:** The locked index points to a records station called KEYBOARD. It turns out to be a cargo plane that carried records from every site, and it is lying in the jungle in four pieces. The body has come down across a river. Guards have set up desks on the far bank and are sorting what is left. The terminal inside the plane still works, but it has no power. Ahmed crosses the river, starts the generator and gets back to the plane while the guards look for whoever did it. At the terminal, Kairo tells him on the radio to read the archive before he hands it over, and then to keep a copy. The Commander had said no copies. “That's why,” says Kairo. The archive names Dial and an operation called VISIONS that somebody erased. Ahmed sends the report as ordered, and leaves with a copy that the Commander does not know about.

- **This replaces the signals campus version** of 25 December 2026. Hanzo chose this design.
- **Protect the campus first.** The current scene was rebuilt recently (`Docs/KeyboardCampus.md`, `Assets/Editor/CampusLevelBuilder.cs`). Save a copy of it as `KEYBOARD KAMIKAZE 1 (Campus)`, outside the build list, before changing anything. The mission keeps its name, its place in the campaign, its unlocks and its player and manager objects.
- **World redesign:** Thick jungle, late in the day, with low golden light through the palms. Cliffs and a waterfall close the north. A river runs from the waterfall to the south and cuts the map in two. The plane came down from west to east and left a long scar of snapped trees.
- **Required props from the brief:** crates, barrel stacks, desks and palms are all used, and the desks are staged as a temporary records station.
- **How it differs from its neighbours:** 11 is a wet pit with levels. 13 is an indoor investigation. This one is warm, open jungle on flat ground, split by water.
- **Size:** about 200 by 110 units.
- **New in this design, not in the original brief:** the crash, the river, the waterfall and the loose papers.
- **Do not explain the crash.** Nobody says why the plane came down or who was on it. There are no bodies.
- **Images:** overview, gameplay view, layout map, cutscene sheet and a sheet of the power and the archive (`Keyboard_Kamikaze_1_01` to `05`). Copy them to `Docs/CampaignRedesign/Evidence/keyboard-kamikaze-1/` before starting. The older campus images with the same names are out of date.

**The places, from west to east**

| Place | Centre (X, Z) | What it is |
| --- | --- | --- |
| Start | (2, 24) | A path through the trees |
| Broken tail | (37, 62) | Tail section and a small fire, on the scar |
| Engine | (71, 34) | A torn-off engine, burning, with smoke that can be seen from most of the map |
| River | X 95 to 112 | About 17 units wide. Cannot be swum |
| Plane | (103, 57) | The body, about 42 units long, open at both ends. The terminal is inside |
| Records camp | (142, 36) | Five desks, nets, crates and lamps |
| Generator | (158, 30) | South-east edge of the camp |
| North glade | (126, 78) | One desk with the second dataset |
| Cockpit | (161, 51) | Nose of the plane, at the end of the scar |
| Truck | (176, 69) | A parked truck, near the road out |

**17-minute plan**

| # | Stage | What the player does | Budget | Notes |
| --- | --- | --- | --- | --- |
| 1 | Reach the station | From the trees, past the tail, to the back ramp of the plane | 2:00 |  |
| 2 | Restore the power | Cross the river, go round the camp and start the generator, then get away before guards arrive | 3:30 | New |
| 3 | Reach the terminal | Cross between the desks and enter the plane from the east | 3:00 |  |
| 4 | Archive and copy | Open the archive, make the private copy, send the report | 2:00 | Saves here |
| 5 | Wait out the inspection | A guard walks through the plane. Stay hidden close by until he leaves | 2:30 | New |
| 6 | Exit | Leave by the far side, past the cockpit and the truck, to the road | 4:00 |  |
|  | **Gameplay total** |  | **17:00** |  |
|  | **With the optional second dataset** | On the desk in the north glade | **17:45** |  |
|  | **Seven cutscenes, counted separately** |  | **1:06** |  |

- **Teach it early:** at the back ramp the player sees the dead terminal through the plane, and the objective says “The terminal has no power. Find the generator.” An orange cable runs from the plane through the camp to the generator, so the player can follow it.

**The river: what makes this level different**

There are three ways over it, and the player uses the river twice or more.

| Crossing | Where | Risk |
| --- | --- | --- |
| South stones | Z 31, under the wing | Quiet. Comes out beside the camp. The normal way in stage 2 |
| Through the plane | Z 57 | Shortest, but G5 watches the far door until the power is back |
| North stones | Z 83, below the waterfall | Longest. Comes out at the north glade and the second dataset |

- **The river is a break.** Guards see 9 units here and the river is about 17 wide, so nobody can see across it. Each bank can be planned separately.
- **Guards use the same three crossings.** Build the NavMesh so that nothing else joins the banks. A guard who is chasing can follow the player over.
- **Block the water** with invisible walls that stop walking but not sight. Do not add swimming, drowning or a slippery-stone rule.
- **Stones** are at least 2 units wide with no gaps a player can fall through.
- **Fire, smoke and papers are only looks.** Fire has a small collider and does no damage. Smoke and papers hide nobody.

**The generator**

- **Start it:** hold for 3 seconds. It coughs for 8 seconds, then catches. The power comes on in three steps: camp lamps, camp screens, then the plane.
- **Who comes:** G5, G6 and G7 walk to it, search for about 25 seconds and go back. G7 stays beside it for the rest of the mission.
- **What it gives the player:** the east door of the plane and most of the camp are empty while they are away.
- **Two ways to use it:** go straight between the desks as they arrive, or wait behind the crates at (152, 30) until they have passed.
- **It cannot be switched off,** by the player or by the guards.
- **The terminal needs 20 seconds to start** after the power is back. That is shown on its screen, so arriving early is not a mistake.
- **Code needed:** the noise uses the existing `Sounds.MakeSound`. One small script switches a list of lights and glowing materials in three steps. Nothing in the guard AI changes.

**At the terminal**

| Button | When it can be used | What happens |
| --- | --- | --- |
| Open archive | When the terminal has started | Shows the archive, page by page. Cutscene 5 plays before it |
| Keep a copy | After the last page | Hold for 4 seconds. Cutscene 6 plays, then the copy is made |
| Send to the Commander | After the copy | Sends the report and finishes the stage |

- **The copy is required.** It is part of the same use of the terminal, not a new objective. If the player presses “Send” first, Kairo says “Keep one for yourself.” and the copy button lights up. Nothing is lost.
- **Save the copy as a story fact** that later missions can read (14 and 21), not as a collectable or a reward.
- **While the screen is open** the game is not paused. Guards keep walking and can see the player. Closing the screen keeps the page.

**What the archive says**

| Page | Text | Meaning |
| --- | --- | --- |
| 1 | “RECORD 0417. WRITTEN 21:04, SWITCH: HOLD ALL SIX. SENT 21:10: MOVE FIVE FROM LARYNX.” | The order was changed on its way out |
| 2 | “CHANGED AT DESK: DIAL. WARNING SENT LATER, SAME DESK.” | The unknown voice in 08 was Dial |
| 3 | “APPROVED BY: NAME WITHHELD.” | Someone approved the change |
| 4 | “OPERATION VISIONS. FIELD UNIT 4. STATUS: ERASED.” | An earlier operation was removed from the records. Leads to 13 |

- **Dial may be named from here on.** Credit the voice from 08 as DIAL in the evidence list once page 2 has been read.
- **Do not accuse Dial.** The record says which desk, not whose hand.
- **Do not reveal the withheld name.** It is Ahmed's own, and it stays hidden until 14. Do not hint at it.
- **Do not make Kairo look like a villain or a saint.** Kairo gives a reason, not an explanation.

**The inspection**

- **Trigger:** the report is sent. G11 comes along the scar to see why the terminal is on.
- **What he does:** he enters by the east door, reads the screen for 12 seconds with his back to the boxes on the north wall, looks round for 10, then walks out by the back ramp and stays on the west bank. Allow about 75 seconds.
- **Warning:** his footsteps and radio are heard at least 6 seconds before he enters.
- **What the player does:** hides within 20 units of the terminal until he has gone. The objective reads “Stay out of sight until he leaves.”
- **Three places to hide:** behind the boxes across from the terminal, (110, 60.6); behind the boxes near the ramp on the south side, (96, 53.6), moving round them as he passes; behind the boxes near the ramp on the north side, (97, 59.6).
- **He leaves to the west, so the way out to the east is open.** This is why the exit starts here.
- **Leaving early is allowed.** If the player gets away without being seen, the stage completes. Nobody is forced to wait.

**Two ways out**

| | By the scar | By the north glade |
| --- | --- | --- |
| Way | East door, scar, past the cockpit, truck, road | East door, north glade, forest path, road |
| Risk | G8 at the cockpit | G9 in the glade and a longer walk |
| Gives | Shortest | The second dataset |

Both meet G10 at the truck.

**Cutscenes (1:06 in total)**

| # | Trigger | Length | Shots | Dialogue |
| --- | --- | --- | --- | --- |
| 1. The crash site | Mission start | 10 s | Over the palms: the smoke, the plane across the river, the waterfall | None |
| 2. Through the trees | Follows 1 | 8 s | Ahmed runs low between the palms; blend to gameplay | None |
| 3. No power | Reach the back ramp | 8 s | From behind Ahmed, through the dark plane to the light at the other end; the dead screen | None |
| 4. The lights | The generator catches | 8 s | The camp lamps and screens come on; two guards turn towards the generator | Guard (radio): “Who started the generator?” |
| 5. Read it first | Use the terminal | 8 s | Ahmed at the terminal; insert of the screen | Kairo (radio): “Read the archive before you hand it over.” |
| 6. No copies | Press “Keep a copy” | 14 s | Ahmed's face in the light of the screen; Kairo in a small picture | Kairo: “Keep one for yourself.” Ahmed: “He told me no copies.” Kairo: “That's why.” |
| 7. The road out | Reach the road | 10 s | Ahmed by the truck, the wreck behind him; insert of the last page | Ahmed: “Visions. Somebody erased it.” |

- **The pause** in cutscene 6, before Ahmed answers, matters more than the lines. Hold it for 2 seconds.
- **Kairo's picture** is Kairo's appearance in this mission. Use the project's own model with the existing phone animation.
- **All seven play live in the game, not as video,** with the character the player chose (section 5, step 6). If that is Kairo, the voice becomes a stand-in with the name `SOURCE`, and the small picture is left out.
- **Optional second dataset:** on the desk in the north glade, (133, 80). “VISIONS, SITE PICTURES: 4 FILES. DELETED.” It never blocks progress, and nothing later depends on it. It needs the power, so it opens after stage 2.
- **Interludes:** cutscenes 1 and 2 are the opening (18 s) and 7 is the ending. Cutscenes 3 to 6 are allowed in addition to section 5.
- **Skip and evidence:** all four pages must appear on readable evidence cards, and Kairo's last answer must appear in the mission log, so that skipping a cutscene hides nothing.
- **Voice:** timed subtitles with voice slots until recordings are supplied.

**Positions (X, Z)**

| Objective or prop | Position |
| --- | --- |
| Player start | (2, 24), facing east |
| Edge of the station | (81, 56), the foot of the back ramp |
| South stones | from (97, 31) to (119, 31) |
| North stones | from (85, 84) to (105, 82) |
| Generator | (158, 30.4), used from (154.6, 30) |
| East door of the plane | (125, 57) |
| Records terminal | (108.7, 54.7), used from (108.5, 56.4) |
| Second dataset | (133, 80), used from (131.6, 77.6) |
| End of the mission | (206, 80) |

**Guards**

Eleven: the seven from the scene and four more of the same type, because the map is larger. Do not create a new enemy type.

| Guard | Patrol | In this mission |
| --- | --- | --- |
| G1 | (46, 47.4), (60, 50), (72, 53.4) | Scar by the tail. First guard the player meets |
| G2 | (30.6, 27), (36, 33), (38, 44) | Path from the start |
| G3 | (64, 82), (70, 88), (80, 83) | North-west glade |
| G4 | (78, 48), (88, 46), (86, 38) | West bank, below the ramp |
| G5 | (129.4, 58), (131, 53), (136, 50) | East door. Goes to the generator and back |
| G6 | (128, 37.6), (137, 38), (145, 38) | Between the desks. Goes to the generator and back |
| G7 | (146, 34), (152, 35.4), (154, 39) | East side of the camp. Goes to the generator and stays there |
| G8 | (152, 44), (152, 53), (150, 58) | Cockpit |
| G9 | (122, 76), (130, 76.6), (140, 79.6) | North glade |
| G10 | (172, 80.6), (184, 80.6), (189, 75) | Truck |
| G11 | (134, 52), (142, 54), (148, 52) | Scar, then the inspection, then the west bank |

- **Fairness at the start:** no guard may see the player for the first 10 seconds. Keep G2 at (38, 44), facing east, for the first 15 seconds.
- **Numbers in this scene differ from the others:** the player walks at 5.2 units per second here, not 7, and guards see 9 units at 80 degrees. Keep these values.
- **Slower loops:** each guard pauses 6 to 10 seconds at each end and turns to look before moving on. Aim for a safe gap of at least 8 seconds on every required crossing. G6 needs the longest gap, because he crosses the aisle between the desks.
- **Body hiding:** five proposed spots, at (24, 36), (90, 43), (136, 24.6), (116, 72) and (164, 41.6). Validate every one. A body left inside the plane is found by G11.
- **Camera:** keep the scene's own settings (distance 18.5, pitch 55, field of view 58). Three things can hide the player from it: palm crowns, the wing and the roof of the plane. Fade all three with `MissionOccluders`. Inside the plane, hide the roof completely.
- **Keep paths clear of trunks:** palms stay at least 4 units from every route on the map.
- **Mobile performance:** use one or two palm meshes with instancing, no collider on palms away from the paths, and far palms without shadows. Keep to one smoke effect and three small fires. Use glowing materials for screens and lamps and at most four real lights in view.
- **Pacing check:** the required route is about 355 units, roughly 68 seconds at 5.2 units per second. The rest comes from watching patrols, the generator and the inspection. If a normal first clear is under 16 minutes, lengthen guard pauses first. If it passes 18 without the second dataset, shorten the inspection first. Do not add guards. Record measured times; the budgets above are estimates.
- **Replay requirements:** Both datasets; ghost; alternate approach (over the north stones); gameplay under 14:00.
- **Narrative handoff:** The copied archive identifies Dial and names the erased operation VISIONS, which sends Ahmed to mission 13. The copy itself is used in 14 and 21.
- **Acceptance:** implement and verify the above plus all ten steps in section 5; confirm the 17-minute plan and checkpoint in section 6.0; confirm that the campus copy opens and is unchanged, that the mission can be finished without a takedown, that all three crossings work for the player and for guards and that nothing else joins the banks, that the generator can only be started once and its three light steps work, that G5, G6 and G7 return or stay as listed, that “Send” can never happen before the copy, that the copy is stored and survives leaving the mission, that the inspection completes both by waiting and by slipping away, that a retry from the checkpoint restores the power, the sent report and the copy, that the player is never hidden by palms, wing or roof, that all seven cutscenes restore control and work with at least three characters, including Kairo, that the frame rate holds on a mid-range phone, and that the measured time is reported; preserve original scene identity; commit and stop.


### 13. VISIONS & VAPOUR

**Invocation:** `Redesign VISIONS & VAPOUR following the Campaign Redesign Master Document.`

**Target:** 17 minutes of gameplay for a normal first clear, plus 1:04 of cutscenes. One checkpoint (section 6.0). | Reconstruct earlier incident.

**Story in one paragraph:** The archive from KEYBOARD names an operation that somebody erased: VISIONS. Its last known site is a fuel plant, closed for years, in palm bush. Ahmed gets there at night, in the rain, and he is late. A team is already clearing the place. Six beds are still made in the hangar. The records are burning in the yard. In the control building he finds a photograph of the people who worked here, with a tower on their patch. He has seen that tower before, scratched into a wall on LARYNX. He puts the three pieces in order and sees what the official report did: it left out an entire team. The last page names the next site to be cleared, and the Commander's name is on the order. Ahmed gets out before they finish.

- **World redesign:** An abandoned fuel plant at night, in steady rain. Wet concrete, a few hard lamps, deep shadow, steam from leaking pipes. Dark palms and thick green bush outside the fence, on red earth. It is rainy season (pines removed 26 December 2026).
- **Tone:** grounded and tense, like a modern stealth thriller. No bright colours, no strange landscape, nothing magical. “Visions” is only the name of the operation.
- **Required props from the brief:** barrels and trees are both used. The burning barrels hold the second clue.
- **Assets:** the refinery pieces are already in the project (Synty POLYGON Military: storage tanks, pipelines, smokestacks, open hangar). No new purchase is needed.
- **How it differs from its neighbours:** 12 is warm, open jungle in low sun. 14 is a cargo perimeter. This one is about light and shadow.
- **Size:** about 200 by 110 units.
- **New in this design, not in the original brief:** the fuel plant; the clearing team is on site from the start, not only at the exit; steam that blocks sight; darkness that shortens how far guards see. Hanzo approved the look and the darkness.
- **Protect the current scene:** save a copy as `VISIONS & VAPOUR (Original)`, outside the build list, before changing anything. The mission keeps its name, its place in the campaign, its unlocks and its player and manager objects.
- **Images:** overview, gameplay view, layout map, cutscene sheet, evidence sheet and a sheet of light and dark (`Visions_And_Vapour_01` to `06`). Copy them to `Docs/CampaignRedesign/Evidence/visions-and-vapour/` before starting.

**The places**

| Place | Centre (X, Z) | What it is |
| --- | --- | --- |
| Start | (5, 8) | A gap in the fence, south-west corner. Dark |
| Tanks | (48, 48) and (61, 88) | Two small storage tanks and two large ones |
| Pipes | Z 66, X 18 to 198 | Overhead pipes across the whole site. The player can walk under them |
| Sleeping quarters | (158, 88) | An open hangar with six beds. First clue |
| Burn yard | (160, 27) | Barrels, a truck with its headlights on, papers. Second clue |
| Control building | (104, 37) | Two rooms, three doors. Third clue and the board |
| East gate | (204, 57) | The way out |

**17-minute plan**

| # | Stage | What the player does | Budget | Notes |
| --- | --- | --- | --- | --- |
| 1 | Enter the site | From the fence, along the south side, to the pipes | 1:30 | Teaches the dark |
| 2 | First clue | Follow the pipes to the hangar and find the duty sheet | 3:30 |  |
| 3 | Second clue | Get into the burn yard and take the half-burned order | 3:30 |  |
| 4 | Third clue | Reach the control building and find the photograph | 3:30 | Saves here |
| 5 | Rebuild the incident | Put the three clues in the right order on the board | 2:00 | New |
| 6 | Exit | Leave past the clearing team by the east gate | 3:00 | New |
|  | **Gameplay total** |  | **17:00** |  |
|  | **With the optional torn patch** | On the small tanks | **18:00** |  |
|  | **Seven cutscenes, counted separately** |  | **1:04** |  |

- **Any order.** The three clues can be found in any order. The game saves when the third one is found, whichever it is, and the objective then sends the player to the board. The order above is the normal one.
- **Objective text:** “Find out what happened here (0 of 3)”, then “Put it in order”, then “Get out by the east gate”.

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

**Steam**

- **Three leaking pipes,** at (98, 62), (134, 62) and (150, 62). Each hisses for 1 second, blows for 5 and rests for 11. The three are not in step.
- **What it does:** a box on the obstacle layer turns on while the steam blows, so the existing sight check is blocked. The player and guards walk through it freely. Put it on a layer that does not collide with either.
- **It does no damage.** Steam rising from the stacks is only a look.
- **Never required,** like the switches.

**The clues**

| Clue | Where | What it shows |
| --- | --- | --- |
| Duty sheet | (156, 91), beside the beds | “FIELD UNIT 4.” Six beds, six names blacked out. Last entry 14 SEPT, 21:00 |
| Burned order | (159.4, 30.4), used from (161, 33.4) | “CLEARANCE ORDER, 15 SEPT. MOVE ALL SIX. BURN THE RECORDS. REPORT AS: NO TEAM PRESENT. MOVE TO: LAR…” The rest is burned |
| Photograph | On the board, (112, 27.4), used from (112, 31) | “FIELD UNIT 4, 2 SEPT.” Six people in front of the hangar, with the patch |
| Torn patch (optional) | (46.6, 67), caught on the tank's ladder | The same tower patch |

- **The photograph** is the dated archival picture the brief asks for. Rook and Taji can be recognised. The other four faces are burned away, so no new characters are created. Use the existing models of Rook and Taji in simple standing poses.
- **Do not name Rook or Taji** on screen or in dialogue. Ahmed recognises the tower, and says “he” about the person who scratched it.
- **Do not go further.** Do not say whether anyone in the picture is alive. Taji's fate stays open until 18 and Rook's until 19.
- **The dates fit 10:** the photograph in the ARCANE yard is dated 12 SEPT, between the arrival and the clearance.
- **Safe inspection:** guards keep moving while a clue is open. Each one takes a 2 second hold, then the clue insert plays.

**Rebuild the incident**

- **Where:** the board in the control building, (112, 31), after all three clues.
- **How:** the three clues lie under three empty places. Drag or tap each one into place: “1 They arrive”, “2 They live here”, “3 They are taken”.
- **Right order:** photograph, duty sheet, burned order. All three carry a date, so the answer can always be read.
- **Wrong order:** the wrong cards slide back and the player tries again. Nothing is lost, and there is no noise and no timer. The number of tries is saved for the mastery record.
- **The game is not paused.** G11 passes the south windows, so the board can be closed and opened again, and it keeps its cards.
- **The finished report** adds the last line of the order: “NEXT SITE TO CLEAR: VEILED SURGE. ORDERED BY: THE COMMANDER.”
- **Do not explain it.** Ahmed does not accuse the Commander here. That is for 14.

**The exit**

- **What changes:** the clearing team moves to the control building, which is next on their list. G6, G7 and G8 leave the burn yard and walk to it by the south road, then search it. G9 comes out of the hangar and stands at (150, 60).
- **Warning:** the truck's horn sounds twice and a guard says on the radio: “Yard's done. Control building next.” They arrive about 25 seconds later.
- **Fairness:** never move a guard into the building while the player can be seen there in the first 10 seconds. After a retry from the checkpoint, the board is ready to use and the team has not started to move.
- Use `MissionComplication` for the change of posts and of the objective.

| | South side | North door |
| --- | --- | --- |
| Way | West door, south wall, along the fence, past the water tank | North door, under the pipes, past the hangar |
| Light | Dark most of the way | Lamps and steam |
| Risk | Meets the team if the player waits too long | G5, then G9 with his torch |
| Length | Longer | Shorter |

Both meet G10 at the gate.

**Cutscenes (1:04 in total)**

| # | Trigger | Length | Shots | Dialogue |
| --- | --- | --- | --- | --- |
| 1. The fuel plant | Mission start | 10 s | Wide, from above the trees: the tanks, the stacks, the lamps in the rain | None |
| 2. Through the fence | Follows 1 | 7 s | Ahmed low inside the fence, in the dark; blend to gameplay | None |
| 3. Six beds | Find the duty sheet | 8 s | Ahmed at the beds; insert of the sheet | None |
| 4. The burned order | Take the order | 8 s | Ahmed at the barrel in the firelight; insert of the order | None |
| 5. The photograph | Find the photograph | 13 s | Ahmed at the board; insert of the photograph; push in on the patch | Ahmed: “The tower. He was on the island.” |
| 6. The missing team | The order is right | 10 s | Ahmed's face; insert of the finished report | Ahmed: “The report left out an entire team.” |
| 7. Out of the gate | Reach the exit | 8 s | Ahmed walks away from the gate; the plant and its lights behind him | None |

- **All seven play live in the game, not as video,** with the character the player chose (section 5, step 6). If that is Rook or Taji, use a stand-in for that person in the photograph.
- **Clue inserts in any order:** cutscenes 3, 4 and 5 play when their own clue is found.
- **Interludes:** 1 and 2 are the opening (17 s) and 7 is the ending. 3, 4 and 5 are the three short clue inserts from the brief. 6 is allowed in addition to section 5.
- **Skip and evidence:** the four documents must appear on readable evidence cards, and both of Ahmed's lines in the mission log, so that skipping a cutscene hides nothing.
- **Voice:** timed subtitles with voice slots until recordings are supplied.

**Guards**

Eleven, of the types already used in the game. Move and reuse the ones in the scene first, and add only what is missing. Do not create a new enemy type.

| Guard | Patrol | In this mission |
| --- | --- | --- |
| G1 | (24, 24), (40, 25), (56, 24) | Road. First guard the player meets |
| G2 | (50, 62), (40, 63.4), (30, 63) | Tanks, near the optional patch |
| G3 | (72, 61.6), (84, 62), (92, 60) | Under the pipes. Torch |
| G4 | (98, 53), (109, 52.6), (120, 51.6) | North side of the control building |
| G5 | (124, 61), (134, 63.4), (146, 64) | Under the pipes, east |
| G6 | (138.4, 56), (138.4, 43), (138.4, 33) | Between the pipes and the yard. Moves at the exit |
| G7 | (153.6, 30), (153.6, 23.4), (160, 20.6) | Burn yard, west. Moves at the exit |
| G8 | (166, 24.6), (171, 23.6), (178, 26) | Burn yard, east. Moves at the exit |
| G9 | (150, 75.6), (158, 79), (165, 77) | Hangar. Torch. Moves at the exit |
| G10 | (186, 60), (192, 58), (192, 46) | East gate |
| G11 | (112, 21), (126, 20.6), (139, 24) | South of the control building |

- **Fairness at the start:** no guard may see the player for the first 10 seconds.
- **Slower loops:** each guard pauses 6 to 10 seconds at each end and turns to look before moving on. Aim for a safe gap of at least 8 seconds on every required crossing, measured with all lamps on.
- **Leave G9 a blind side.** He searches the beds one by one and turns his back on the east row for at least 10 seconds.
- **Body hiding:** five proposed spots, at (48, 12), (90, 78), (142, 10), (176, 88) and (186, 26). Validate every one. A body found in the dark still raises the alarm.
- **Camera:** the pipes, the hangar roof and the roof of the control building can hide the player. Fade all three with `MissionOccluders`. Inside the hangar and the building, hide the roof completely.
- **Dark must stay readable.** Keep a faint cool light on the player and an outline on guards at all times. Test on a phone at half brightness, in daylight.
- **Mobile performance:** at most four real lights in view. Use baked light, glowing lamp heads and simple light-cone meshes for the rest. Rain is one particle system that follows the camera. Do not use real fog volumes.
- **Pacing check:** the required route is about 480 units. The rest comes from watching patrols, reading clues and the board. If a normal first clear is under 16 minutes, lengthen guard pauses first. If it passes 18 without the patch, shorten the walk of the clearing team first. Do not add guards. Record measured times; the budgets above are estimates.
- **Replay requirements:** All evidence, including the torn patch; no eliminations; alternate clue order (control building first).
- **Narrative handoff:** The finished report connects the Commander to the next operation, VEILED SURGE, which sends Ahmed to mission 14.
- **Acceptance:** implement and verify the above plus all ten steps in section 5; confirm the 17-minute plan and checkpoint in section 6.0; confirm that the copy of the original scene opens and is unchanged, that the mission can be finished in all six clue orders, without a takedown, without a switch and without steam, that every drawn cone matches what the guard can really see in light and in dark, that torch guards ignore the dark, that stepping into the dark does not end a chase, that two other missions behave exactly as before with the changed `FieldOfView`, that a wrong order on the board can always be tried again, that a retry from the checkpoint keeps the clues and the state of the lamps, that both ways out stay open after the team moves, that all seven cutscenes restore control and work with at least three characters, including Rook and Taji, that the frame rate holds on a mid-range phone, and that the measured time is reported; preserve original scene identity; commit and stop.

### 14. VEILED SURGE

**Invocation:** `Redesign VEILED SURGE following the Campaign Redesign Master Document.`

**Target:** 17 minutes of gameplay for a normal first clear, plus 1:07 of cutscenes. One checkpoint (section 6.0). | Conflicting orders.

**Story in one paragraph:** The report from the fuel plant named the next site to be cleared, a military airfield that ships cargo. Ahmed gets there at dusk, in thick harmattan dust, before the clearing team. Two signs lead him to one cooled container among eighteen. Inside is an archive: every order from every mission. He opens the record for LARYNX and finds three pages. Switch ordered that all six people stay. Six minutes later somebody sent a different order, to move five, and it carries Ahmed's own name. The third page explains it. He was sent to collect the proof, and then to take the blame. The Commander comes on the radio and tells him to destroy the file. Ahmed refuses. The light on the control tower turns towards the containers, three guards come to look for him, and the man who trained him is no longer on his side.

- **World redesign:** A military airfield in the north, at dusk, in harmattan (changed from snow on 26 December 2026). A cargo yard with two rows of numbered containers, a runway with a transport plane, hangars, a control tower, and thick dry-season bush inside the fence. Red-brown ground, dry grass, scattered savanna trees, bare granite hills far off, and dust in the light of the floodlights.
- **Tone:** grounded and tense, like 13. Dusty and quiet outside. The archive is the only room the player enters.
- **Required props from the brief:** trees, bushes and container doors are all used.
- **Assets:** `SM_Generic_Tree_01` and `04` tinted dry green, `SM_Env_Tree_Round_01`, `SM_Generic_TreeDead_01`, `SM_Env_Bush_Large_01` and `SM_Env_Grass_01`. No pines and no snow. The granite hills are simple shapes outside the fence, with no colliders.
- **Two routes** lead from the evidence to the exit, as the brief asks.
- **How it differs from its neighbours:** 13 is a dark industrial site in rain. 15 is open country in mist. The freight yard in 06 is a daytime puzzle of labels; this one is a single lane under floodlights, followed by an escape.
- **Size:** about 205 by 105 units.
- **New in this design, not in the original brief:** the airfield, the tower light, and the use of the dark from 13. Hanzo approved the airfield and the dark on 25 December 2026, and the harmattan setting with the tower light instead of a helicopter on 26 December 2026.
- **Protect the current scene:** save a copy as `VEILED SURGE (Original)`, outside the build list, before changing anything. The mission keeps its name, its place in the campaign, its unlocks and its player and manager objects.
- **Order of work:** build 13 first. This mission reuses its `PlayerVisibility`, `LightZone` and `EffectiveRadius`.
- **Images:** overview, gameplay view, layout map, cutscene sheet, evidence sheet and tower light sheet (`Veiled_Surge_01` to `06`). Copy them to `Docs/CampaignRedesign/Evidence/veiled-surge/` before starting.

**The places**

| Place | Centre (X, Z) | What it is |
| --- | --- | --- |
| Start | (6, 9) | Inside the fence, south-west corner |
| Lane | X 46 to 154, Z 34 to 48 | Dusty tarmac between the two rows of doors. Floodlit |
| North row | Z 60 | Containers 11 to 19, from west to east |
| South row | Z 22 | Containers 21 to 29, from west to east |
| Archive | Container 16, (110, 60) | The evidence |
| Bush | X 158 to 204, Z 6 to 32 | Trees and thick bushes. Dark |
| Control tower | (16, 64) | The light stands on its balcony, at (20.5, 61), 33.5 units up |
| Fence path | Z 11, X 50 to 165 | A narrow way behind the south row. Dark |
| Warehouse and hangars | (178, 56), (188, 98) | Cover on the north-east side |
| Runway | Z 84 to 108 | Wide and lit at the edges |
| Exit | (30, 113) | The trees north-west of the runway |

**17-minute plan**

| # | Stage | What the player does | Budget | Notes |
| --- | --- | --- | --- | --- |
| 1 | Enter | Cross the cargo perimeter, past the barracks, to the lane | 2:00 |  |
| 2 | Find the evidence door | Read two signs and pick the right container door | 3:30 | New |
| 3 | Recover and read | Open the archive, read the record, refuse the order | 3:00 | Saves here |
| 4 | Lose the search team | Leave the lane under the tower light and reach its east end | 3:30 | New |
| 5 | Exit | Take one of the two routes round to the north-west trees | 5:00 |  |
|  | **Gameplay total** |  | **17:00** |  |
|  | **With the optional second copy** | At the scanner by the warehouse | **17:45** |  |
|  | **Seven cutscenes, counted separately** |  | **1:07** |  |

- **Objective text:** “Find the container with the records”, “Read the record”, “Get away from the team”, “Reach the trees north of the runway”.

**Find the evidence door**

| Sign | Position | What it says | Leaves |
| --- | --- | --- | --- |
| A. Loading list | (48.8, 36.8), west end of the lane | “RECORDS: NORTH ROW, EVEN NUMBER” | 12, 14, 16, 18 |
| B. Power board | (149, 38), east end of the lane | “COOLED UNITS: 13, 16, 17, 24” | 13, 16, 17, 24 |

- **Only 16 fits both signs.** One sign alone always leaves four doors.
- **Why cooled:** the list adds a small line, “Keep cool and dry.” Old paper does not last in heat and dust. That is the link between the two signs.
- **Either order.** The signs can be read in any order. Both stay in the mission log as pictures.
- **Power cables** run along the lane from the board to all four cooled containers. A player who follows them sees the same answer in the world.
- **Doors:** hold for 3 seconds. A wrong door shows ordinary cargo and bangs shut (`Sounds.MakeSound`, range 12), so guards nearby come to look. Nothing is lost and it can be tried again.
- **Door 16 works at any time.** A returning player may go straight to it.

**The archive**

- **Inside:** shelves of files, one lamp, a desk. No guard can see in unless the player stands in the doorway.
- **Reading:** the mission history opens on the desk as a list of mission names the player has already finished. Only LARYNX LABYRINTH can be opened. It shows three pages, one at a time.

| Page | Text | Meaning |
| --- | --- | --- |
| 1. The real order | “SENT 21:04. LARYNX. HOLD ALL SIX. FROM: SWITCH” | Switch did not order the transfer |
| 2. The false order | “SENT 21:10. LARYNX. MOVE FIVE. APPROVED BY: AHMED” | Somebody used Ahmed's name |
| 3. Internal | “OFFICER: AHMED. STEP 1: Collect every record. STEP 2: Destroy the records. STEP 3: Takes the blame. Alone. SIGNED: THE COMMANDER” | The plan from the start |

- **The times match 12.** The archive in KEYBOARD KAMIKAZE 1 already gave 21:04, 21:10 and “NAME WITHHELD”. This is the withheld name.
- **Show the pages before any dialogue,** as the brief asks. The player must understand it before Ahmed does.
- **The name on pages 2 and 3 is the name of the character being played,** and the wording never uses “he” or “she”. If that is Switch, page 1 reads “FROM: SIGNALS”.
- **The refusal is fixed.** There is no choice on screen and nothing to press. The file goes into Ahmed's bag.
- **Checkpoint:** saves when cutscene 6 ends, with the player at the archive door and the team not yet in the lane.
- **Do not go further.** Do not say who typed the false order, or whether the five are alive.

**The search team and the tower light**

- **Who comes:** three guards of the type already used (T1 to T3). They walk in from the west gate and head east. Use `MissionComplication`. No helicopter and no vehicles.
- **Before the refusal** the tower light is off.
- **Warning:** cutscene 6 shows the light coming on. After it, the player has 10 seconds before the light moves and 25 before the team reaches the archive.
- **The light** is a round patch 9.4 units wide on the ground. It follows one fixed loop: (100, 42), (130, 42), (150, 40), (166, 37), (158, 75), (128, 78), (76, 79). One loop takes about 45 seconds, with a pause of 3 seconds at each point.
- **It comes from one fixed place,** so every container, building and thick tree throws a real shadow. All seven points were checked against the layout and can be reached from the tower. The gaps between containers, the fence path and the inside of the bush are never lit.
- **If it touches the player** for 0.6 seconds, the patch turns red and stays on that place for 6 seconds. The two nearest guards walk to it. This is not yet “seen”; the player can still slip away.
- **What blocks it:** a ray from the lamp to the player decides it.
- **Stage 4 ends** when the player reaches the east end of the lane, (160, 39), or passes Z 70 behind the north row, and has not been seen for 5 seconds.
- **The light keeps moving** until the exit. The tower cannot be entered and the light cannot be switched off or broken.
- **Code needed:** one small component, `SearchlightSweep`, with a list of points. It reuses `Sounds.MakeSound` to call guards. On a phone, draw the beam as a simple cone mesh, and the patch as a round decal with one real spot light. Do not rely on the true beam shape: from this far it would stretch into a long oval.

**Light and dark**

- The dark works exactly as in 13: guards see 5 units instead of 10 while the player is in the dark, and every cone shrinks to match.
- **Light zones:** six floodlights, the runway lights, the archive door and the moving patch of light.
- **Dark places:** the bush, the fence path, the gaps between containers and the apron under the wing.
- **There are no switches here.** The floodlights stay on.
- **G2 and T1 carry torches** and ignore the dark.
- **Dust is only a look.** It does not shorten sight here. Only the dark does.

**Two routes out**

| | Through the bush | By the hangars |
| --- | --- | --- |
| Way | Bush, fence path behind the south row, barracks, tower, west end of the runway | Behind the north row, hangars, across the runway, along the north trees |
| Length | About 260 units | About 210 units |
| Light | Dark, and the tower light never reaches it | Bright, with two open crossings, and three stops of the tower light |
| Risk | G8 in the bush, T2, then G1 near the barracks | G6, G7, T3, and the runway |
| Gives | Safer | Shorter, and passes the scanner |

- Both end at the same place. Neither route closes, and the player may change route.
- **Replay “alternate route”** is recorded the first time the player finishes by the other one.

**The optional second copy**

- The scanner is at (165, 70), beside the warehouse, used from (163, 70.4). Hold for 5 seconds.
- It makes a second preserved copy. This counts for mastery only. The file itself is always kept, and no later mission depends on the second copy.

**Cutscenes (1:07 in total)**

| # | Trigger | Length | Shots | Dialogue |
| --- | --- | --- | --- | --- |
| 1. The airfield | Mission start | 9 s | Wide cargo perimeter in the dust: tower, lane, floodlights, the hills behind | None |
| 2. Inside the fence | Follows 1 | 6 s | Ahmed low in the dry grass; blend to gameplay | None |
| 3. Door 16 | Open the right door | 7 s | The doors swing out; warm light falls on the ground and on Ahmed | None |
| 4. The file | Open the record | 10 s | Ahmed at the desk; the three pages, one after another | None |
| 5. The refusal | Follows 4 | 20 s | Ahmed's face in the lamplight. He does not move. At the end he switches off the radio | See below |
| 6. They come for him | Follows 5 | 7 s | Outside: the light on the tower comes on, turns, and stops on the lane | None |
| 7. On his own | Reach the trees | 8 s | Ahmed looks back across the runway; the light still searching; insert of page 2 | None |

- **Cutscene 5 dialogue:** Commander (radio): “Destroy that file.” Ahmed: “Why is my name on it?” Commander: “I can still protect you. Do as I say.” Ahmed: “Every page. No copies. You already knew what I'd find.” The Commander does not answer. Hold the silence for 3 seconds, then Ahmed switches off the radio.
- **The Commander is only a voice here.** Do not show him.
- **He is not a cartoon villain.** Read both lines quietly. He believes he is helping.
- **From here the Commander gives no more radio help.** The objective text no longer uses his voice. This prepares 15.
- **All seven play live in the game, not as video,** with the character the player chose (section 5, step 6).
- **Interludes:** 1 and 2 are the opening (15 s) and 7 is the ending. Cutscenes 3 to 6 are allowed in addition to section 5.
- **Skip and evidence:** all three pages must appear on readable evidence cards, and the full exchange from 5 in the mission log, so that skipping a cutscene hides nothing.
- **Voice:** timed subtitles with voice slots until recordings are supplied.

**Guards**

Eleven, of the types already in the scene: eight on patrol, and three who come after the refusal. The scene has more than enough. Move and reuse them, and leave the rest out.

| Guard | Patrol | In this mission |
| --- | --- | --- |
| G1 | (33, 31), (33, 41), (33, 52) | West gate and barracks |
| G2 | (60, 41), (72, 44), (84, 40) | Lane, west. Torch |
| G3 | (92, 40), (104, 44.6), (114, 40) | Lane, middle. Passes the archive |
| G4 | (124, 41), (136, 44), (146, 41) | Lane, east |
| G5 | (54, 79), (70, 79.6), (84, 79) | Apron, west |
| G6 | (112, 79), (128, 80), (146, 78) | Apron, east |
| G7 | (153.4, 68), (152.6, 56), (154, 48) | East side, by the truck |
| G8 | (182, 22), (190, 16), (178, 11) | Bush |
| T1 | (104, 37.6), (126, 46), (144, 37) | Search team, lane. Torch |
| T2 | (160, 36), (166, 33), (161, 30) | Search team, edge of the bush |
| T3 | (154, 78), (164, 79), (172, 79) | Search team, hangar side |

- **When the team arrives,** G3 and G4 leave the lane and search the south row, so the lane never holds more than three guards.
- **Fairness at the start:** no guard may see the player for the first 10 seconds.
- **Slower loops:** each guard pauses 6 to 10 seconds at each end and turns to look before moving on. Aim for a safe gap of at least 8 seconds on every required crossing, measured without the dark helping.
- **Body hiding:** five proposed spots, at (34, 8.6), (100, 72), (149, 24), (186, 19) and (168, 74). The scene has eight `BodyHidingSpot` objects to move and reuse. Validate every one.
- **Camera:** container roofs, tree crowns, the wing and the archive roof can hide the player. Fade them with `MissionOccluders`. Inside the archive, hide the roof completely.
- **Mobile performance:** dust is one light particle system that follows the camera, plus simple distance fog. Use baked light for the floodlights and at most four real lights in view, counting the searchlight. Use two or three tree meshes with instancing.
- **Pacing check:** the required route is about 535 units through the bush and 490 by the hangars. The rest comes from watching patrols, the two signs, the pages and the tower light. If a normal first clear is under 16 minutes, lengthen guard pauses first. If it passes 18 without the second copy, shorten the tower light's loop first. Do not add guards. Record measured times; the budgets above are estimates.
- **Replay requirements:** Preserve copy; unseen exit; alternate route.
- **Narrative handoff:** Ahmed has tangible proof he was chosen to recover incriminating evidence and take the fall. The Commander revokes his trust; the independent investigation begins. Retain personal ownership of the evidence regardless of optional copy.
- **Acceptance:** implement and verify the above plus all ten steps in section 5; confirm the 17-minute plan and checkpoint in section 6.0; confirm that the copy of the original scene opens and is unchanged, that the signs work in either order, that a wrong door never blocks progress, that the pages show the name of the character being played with at least three characters, including Switch, that the file is always kept, that the tower light follows its path, is blocked by containers and thick trees, and is off before the refusal, that being touched by it alone never fails the mission, that both routes can be finished without a takedown and without being seen, that a retry from the checkpoint restores the read file and the refusal, that all seven cutscenes restore control, that the frame rate holds on a mid-range phone, and that the measured time is reported; preserve original scene identity; commit and stop.

### 15. VEIL OF MIST

**Invocation:** `Redesign VEIL OF MIST following the Campaign Redesign Master Document.`

**Target:** 17 minutes of gameplay for a normal first clear, plus 1:01 of cutscenes. One checkpoint (section 6.0). | Loss of guidance.

**Story in one paragraph:** Ahmed has refused the Commander and kept the file. He turns the radio back on once, and nobody answers. For the first time nobody tells him where to go. He is in a town that was evacuated long ago, at dawn, in heavy fog. Three lights still work, so he walks from one to the next: the red lamp on the water tower, the amber lamps on the broken bridge, the green sign of a petrol station. Under the green sign waits Yaaz, who used to work for the same people. Yaaz signed for five people who came from LARYNX. The official file says none arrived. Yaaz gives Ahmed the place where the personnel records are kept, and is gone.

- **World redesign:** An evacuated town at dawn, in fog. Low houses, ruined shops, parked cars, dead street lamps, and a raised road that has collapsed over the main street.
- **Tone:** grounded and tense, like 13 and 14. Grey and quiet, so that three coloured lights carry the whole level.
- **Audit result:** the current scene has a long road bridge (36 pieces), 40 power poles with lines, and Unity fog already switched on. All three are kept as ideas and reused in the new layout.
- **How it differs from its neighbours:** 14 is a floodlit airfield in harmattan dust and 16 is an office interior. This is the campaign's first town.
- **Size:** about 210 by 120 units.
- **New in this design, not in the original brief:** the town, the three coloured lights, the armoured car on the road, and fog that shortens how far guards see. Hanzo approved these on 25 December 2026.
- **Protect the current scene:** save a copy as `VEIL OF MIST (Original)`, outside the build list, before changing anything. The mission keeps its name, its place in the campaign, its unlocks and its player and manager objects.
- **Order of work:** build 13 first. This mission reuses its `PlayerVisibility`, `LightZone` and `EffectiveRadius`.
- **Images:** overview, gameplay view, layout map, cutscene sheet, evidence sheet and a sheet of fog and headlights (`Veil_Of_Mist_01` to `06`). Copy them to `Docs/CampaignRedesign/Evidence/veil-of-mist/` before starting.

**The places**

| Place | Position (X, Z) | What it is |
| --- | --- | --- |
| Start | (-14, 23.5) | West end of the south street |
| Red light | (56, 13) | Water tower. First landmark |
| Amber light | (110, 45) | Broken end of the raised road. Second landmark |
| Main road | Z 50 to 62 | The patrolled road. Runs across the whole map |
| Green light | (152, 71) | Petrol station. Third landmark, and Yaaz |
| Signal log | (145.6, 32.4) | A radio on a desk by a ruin, 3rd Street. Optional |
| Way out | (30, 112) | North end of 1st Street |

Four streets run north to south at X 30, 80, 140 and 190, and are named 1st to 4th Street. Two more run west to east at Z 23.5 and Z 87.5.

**17-minute plan**

| # | Stage | What the player does | Budget | Notes |
| --- | --- | --- | --- | --- |
| 1 | Enter | The radio is dead. Set off without guidance | 1:30 |  |
| 2 | First landmark | Find the red light | 3:00 |  |
| 3 | Second landmark | Find the amber light | 3:30 | Saves here |
| 4 | Cross the road | Get over the main road past the armoured car, with no radio warnings | 2:30 | New |
| 5 | Third landmark | Find the green light and get the coordinates from Yaaz | 3:30 |  |
| 6 | Exit | Follow the coordinates out | 3:00 |  |
|  | **Gameplay total** |  | **17:00** |  |
|  | **With the optional signal log** |  | **18:00** |  |
|  | **Seven cutscenes, counted separately** |  | **1:01** |  |

**Finding the way without help**

- **No arrow, no distance and no marker on the map** in this mission. The objective text says only what Ahmed can see: “Find the red light”, “Find the amber light”, “Cross the road”, “Find the green light”, “1st Street, north end”.
- **The lights do the work.** Each one glows above the roofs and can be seen from at least 60 units away. From each landmark the next light can be seen, and cutscenes 3 and 4 turn the camera to show it.
- **Sound helps too.** The water tower drips and creaks, the bridge lamps click, and the petrol station sign buzzes. Each can be heard from about 30 units, louder on the correct side. Never rely on sound alone.
- **For players who cannot tell the colours apart:** the red lamp blinks slowly, the amber lamps blink in pairs, and the green sign stays on and reads FUEL.
- **Street signs** stand at the corners. The player needs them only for the way out.
- **If the player is lost for 90 seconds,** the camera turns gently towards the next light once. No text appears.
- **Every guard and vehicle warning by radio is off,** as the brief asks.

**Fog**

- **The rule:** guards see 7 units instead of 10 everywhere in this mission, and every drawn cone shrinks to match. The angle does not change.
- **How:** in `MissionLightRules`, set the dark factor to 0.7 and treat the whole map as unlit. No other new code is needed for sight.
- **What cancels it:** the armoured car's headlights, and torches. In either, guards see the full 10 units.
- **G1 and G11 carry torches.**
- **The coloured lights do not cancel the fog.** They are safe places to stand, so the player is never punished for following them.
- **Fog on a phone:** use Unity's built-in distance fog, a little thicker than the scene has now, and a few flat, soft sheets of mist low in the streets. No real fog volumes. Profile this first. If a mid-range phone drops below 30 frames per second, remove the sheets and keep the distance fog.
- **The next street corner must always be readable.** Fog may hide the far end of a street, never the ground near the player.

**The patrolled road**

- **The armoured car** drives between X -10 and X 200 on the main road, at 6 units per second, and turns round at each end. One full trip takes about 70 seconds.
- **It gives its own warning:** its headlights glow in the fog from about 60 units, and its engine is heard from about 50.
- **In the headlights:** a zone 24 units long in front of the car. If the player is inside it for 0.8 seconds with nothing in between, the car stops and calls the two nearest guards to that spot. Getting out of the light before then has no effect. The car does not shoot and cannot be attacked.
- **Cover on the road:** parked cars, the fallen bridge slabs and the barriers all block the light.
- **Safe gap:** at least 12 seconds each time the car has passed the crossing.
- **Keep it on the road.** It never enters the side streets.
- **Code needed:** one small component that moves the car between two points, and one `LightZone` fixed to its front. The slabs at X 104 to 116 leave a clear lane at least 6 units wide down the middle of the road. Move them if they do not.

**Meeting Yaaz**

- Yaaz stands under the petrol station roof, at (155, 68.8). Three empty streets meet there and no guard patrols nearer than 8 units.
- The meeting is one cutscene. After it, Yaaz walks behind the station and is gone. No escort, no extra objective and no fight, as the brief says.
- **Yaaz gives two things:** the arrivals sheet and the coordinates.

| Paper | Text | Meaning |
| --- | --- | --- |
| Arrivals | “FROM: LARYNX. PEOPLE: 5. SIGNED BY: YAAZ” | Five people came in alive |
| Personnel file | “FROM: LARYNX. PEOPLE: 0. NOTE: NONE ARRIVED” | The official file is false |
| Coordinates | “PERSONNEL RECORDS OFFICE. GRID 16-04. WAY OUT: 1st Street, north end” | Where to go next, and how to leave |

- **Do not name Rook or anyone else** among the five. That belongs to 16.
- **Yaaz is a woman.** Use “she” and “her” in all text, subtitles and voice casting (confirmed by Hanzo, 25 December 2026).

**The optional signal log**

- On a radio at (145.6, 32.4), used from (143.4, 31). “SIGNAL LOG. TO: ALL STATIONS. ORDER: DO NOT ANSWER AHMED. FROM: THE COMMANDER.”
- It explains the silence. It never blocks progress, and nothing later depends on it.
- The name is the name of the character being played.

**Two ways at each step**

| Step | Quiet way | Short way |
| --- | --- | --- |
| To the red light | Down 1st Street and along the back lane, past G2 | Straight along the south street, past G1 and his torch |
| To the green light | Behind the houses, along the north street | Along the main road, with the armoured car |
| Way out | North street | Main road, then 1st Street |

**Cutscenes (1:01 in total)**

| # | Trigger | Length | Shots | Dialogue |
| --- | --- | --- | --- | --- |
| 1. The town | Mission start | 8 s | Wide: roofs in the fog, the three lights far apart | Radio static, fading out |
| 2. No answer | Follows 1 | 9 s | Ahmed in the empty street, hand at his radio; blend to gameplay | Ahmed: “Commander? ... I'll find my own way.” |
| 3. The red light | Reach the water tower | 5 s | Up the tower to the lamp; then the amber glow in the distance | None |
| 4. The amber light | Reach the bridge | 6 s | The broken road above Ahmed; then the green glow beyond the road | None |
| 5. The armoured car | Follows 4 | 6 s | Headlights come out of the fog on the main road | None |
| 6. Yaaz | Reach the green light | 20 s | Two people under the green light; insert of the arrivals sheet; Yaaz walks away | See below |
| 7. His own way | Reach the way out | 7 s | Ahmed walks past the 1st Street sign and into the fog | None |

- **Cutscene 6 dialogue:** Yaaz: “I signed for five from the island. The file says none arrived.” Yaaz: “The records don't match what happened.” Ahmed does not answer. Yaaz hands over the papers.
- **The pause** in cutscene 2, after “Commander?”, is 3 seconds of static. It is the point of the mission.
- **The Commander's voice is not heard** anywhere in this mission.
- **All seven play live in the game, not as video,** with the character the player chose (section 5, step 6). If that is Yaaz, the contact becomes a stand-in with the name `SOURCE`, and the arrivals sheet reads “SIGNED BY: SOURCE”.
- **Interludes:** 1 and 2 are the opening (17 s) and 7 is the ending. Cutscenes 3 to 6 are allowed in addition to section 5.
- **Checkpoint:** saves when cutscene 5 ends, with the player under the bridge and the armoured car driving away.
- **Skip and evidence:** the three papers must appear on readable evidence cards, and all lines in the mission log, so that skipping a cutscene hides nothing.
- **Voice:** timed subtitles with voice slots until recordings are supplied.

**Guards**

Eleven on foot, of the types already in the scene. The scene has more than enough. Move and reuse them, and leave the rest out. The armoured car is extra and has no crew outside it.

| Guard | Patrol | In this mission |
| --- | --- | --- |
| G1 | (36, 24.4), (46, 23.6), (54, 20.6) | South street. Torch |
| G2 | (68, -6.6), (56, -7.4), (40, -6.4) | Back lane |
| G3 | (81, 14), (83.4, 27), (83.4, 43) | 2nd Street |
| G4 | (71, 26), (76.6, 12), (76.6, 0) | Between the tower and 2nd Street |
| G5 | (103, 21.4), (118, 22.6), (134, 21) | South street, east. Guards the way to the log |
| G6 | (101, 28), (100.6, 34), (101, 41) | Under the raised road, by the amber light |
| G7 | (70, 61), (82, 61), (95, 61) | North side of the main road |
| G8 | (114, 90.8), (128, 90), (138, 87) | North street, east |
| G9 | (140, 68), (140.4, 78), (147, 85) | 3rd Street, near the station |
| G10 | (74, 88), (62, 91.6), (46, 87) | North street, west |
| G11 | (29, 82), (30.6, 92), (29, 104) | 1st Street, by the way out. Torch |

- **During the meeting,** G9 waits at (147, 85) with his back to the station.
- **Fairness at the start:** no guard may see the player for the first 10 seconds.
- **Slower loops:** each guard pauses 6 to 10 seconds at each end and turns to look before moving on. Aim for a safe gap of at least 8 seconds on every required crossing.
- **Body hiding:** five proposed spots, at (34, -9), (74, -9), (120, 17), (106, 95) and (54, 95). The scene has `BodyHidingSpot` objects to move and reuse. Validate every one.
- **Camera:** houses, the raised road and the station roof can hide the player. Fade them with `MissionOccluders`. Keep buildings of more than one floor at least 6 units from the south side of every required route.
- **No walk-in houses.** Doors and windows are closed. This keeps the level readable and saves work.
- **Mobile performance:** at most four real lights in view, counting the headlights. The three coloured lights are glowing shapes with a soft sprite around them. Use a small set of house meshes with instancing.
- **Pacing check:** the required route is about 430 units. The rest comes from watching patrols, looking for the lights and waiting for the car. If a normal first clear is under 16 minutes, lengthen guard pauses first. If it passes 18 without the log, make the lights brighter first. Do not add guards. Record measured times; the budgets above are estimates.
- **Replay requirements:** All landmarks; optional log; ghost.
- **Narrative handoff:** Coordinates point to personnel records, which sends Ahmed to mission 16.
- **Acceptance:** implement and verify the above plus all ten steps in section 5; confirm the 17-minute plan and checkpoint in section 6.0; confirm that the copy of the original scene opens and is unchanged, that three people who have not seen the level find all three lights without an arrow, that each light can be recognised without its colour, that guards see 7 units in the fog and 10 in the headlights and that the drawn cones match, that the armoured car always leaves the safe gap and never blocks the crossing, that the mission can be finished without a takedown and without being seen, that a retry from the checkpoint restores the first two landmarks, that all seven cutscenes restore control and work with at least three characters, including Yaaz, that the fog passes the phone test above, and that the measured time is reported; preserve original scene identity; commit and stop.

### 16. PERFORMANCE REVIEW PANIC

**Invocation:** `Redesign PERFORMANCE REVIEW PANIC following the Campaign Redesign Master Document.`

**Target:** 17 minutes of gameplay for a normal first clear, plus 1:00 of cutscenes. One checkpoint (section 6.0). | Falsified personnel reports.

**Story in one paragraph:** Yaaz told Ahmed where the personnel records are kept. She did not say that they are on the top floor of a government tower. He goes up at night in the elevator, past the cleaners' hours, while a small guard shift walks the floor. The public file, which anyone in the building can read, says that Rook is dead and that no body was found. In the restricted room he finds a second record. It says that five people came from LARYNX after nineteen days, and that Rook was one of them, alive. The sixth had escaped. Somebody rewrote the first file to hide the second. Then the elevator bell rings, two more guards step out, and the elevators go dark. The order that allowed all this is waiting in the print room to be shredded. Ahmed takes it, and leaves down the outside of the building.

- **World redesign:** the top floor of a government tower at night, in rain. An open office, a glass bridge over a deep atrium, a supervisor's office, a restricted records room, and a city of lit windows on every side.
- **Two kinds of records room, as the brief asks.** The administrative shelves are warm brown, in an open office anyone can enter. The restricted shelves are grey steel, behind a red light and a pass.
- **Tone:** grounded and tense, like 13 to 15. A clean, expensive place that is hiding something.
- **How it differs from its neighbours:** 15 is a town in fog and 17 is a rail yard and a moving train. This is the campaign's first tower.
- **Size:** about 150 by 90 units, one floor.
- **New in this design, not in the original brief:** the tower, the elevator, the glass bridge, the light switches, the two extra guards, the signed authorization being in the print room, and leaving by the window cleaners' cradle. Hanzo approved the elevator and the light switches on 25 December 2026.
- **Protect the current scene:** save a copy as `PERFORMANCE REVIEW PANIC (Original)`, outside the build list, before changing anything. The mission keeps its name, its place in the campaign, its unlocks and its player and manager objects.
- **Order of work:** build 13 first. This mission reuses its `PlayerVisibility`, `LightZone` and `EffectiveRadius`.
- **Images:** overview, gameplay view, layout map, cutscene sheet, evidence sheet and a sheet of the light switches (`Performance_Review_Panic_05` to `10`). Copy them to `Docs/CampaignRedesign/Evidence/performance-review-panic/` before starting.

**The places**

| Place | Position (X, Z) | What it is |
| --- | --- | --- |
| Start | (3, 49) | The elevator doors, in the lobby |
| Public record | (64.6, 22.8) | Brown shelves at the east end of the open office |
| Glass bridge | X 63 to 69, Z 38 to 56 | Crosses the atrium. The short way to the north side |
| Pass | (77.4, 76.4) | On the supervisor's corner desk |
| Custody record | (112, 60.5) | Grey shelves in the restricted room |
| Reading tables | (138, 67) | Where the two records are compared |
| Signed authorization | (96, 28) | Out tray of a copier in the print room |
| Old roster | (17, 71.6) | A desk in the old files room. Optional |
| Way out | (153, 18.5) | Window cleaners' cradle, outside the plant room |

**17-minute plan**

| # | Stage | What the player does | Budget | Notes |
| --- | --- | --- | --- | --- |
| 1 | Enter the office | Leave the elevator and get past reception | 2:00 |  |
| 2 | Public record | Find Rook's entry on the administrative shelves | 3:30 |  |
| 3 | Get the pass | Take the restricted-room pass from the supervisor's desk | 3:00 | New |
| 4 | Custody record | Enter the restricted room, take the second record, compare the two | 3:30 | Saves here |
| 5 | Signed authorization | Get to the print room and take it, with two more guards on the floor | 2:00 |  |
| 6 | Exit | Through the plant room to the cradle | 3:00 |  |
|  | **Gameplay total** |  | **17:00** |  |
|  | **With the optional roster** |  | **18:00** |  |
|  | **Seven cutscenes, counted separately** |  | **1:00** |  |

- **Objective text:** “Find Rook's file”, “Get a pass for the restricted room”, “Find the custody record”, “Compare the two records”, “Find who signed it: print room”, “Find another way down”.

**The elevator**

- **It is only for arriving.** The player starts inside the opening cutscene and gets control in front of the open doors. The elevator is never a button the player can use.
- **It comes back.** When the player has compared the two records, the bell rings and two guards step out into the lobby.
- **Then it goes dark.** The buttons turn off and stay off. If the player walks up to the doors, a short line reads “No power. Find another way down.”
- **What it needs:** two sliding door panels, a small cab with one light, a floor number, and a bell sound. The project has no elevator, so build it from simple shapes. No moving floor and no other storey to load.
- **The second elevator,** at (0, 41), stays closed. It is only scenery.

**Light switches**

- **The rule is the one from 13:** in the dark, guards see 5 units instead of 10. The angle stays at 90 degrees.
- **What is different here:** a switch turns off a whole room, and a guard can turn it back on.

| Switch | Position | Room it controls |
| --- | --- | --- |
| S1 | (29.4, 31) | Open office and the public shelves |
| S2 | (95.6, 46.6) | Restricted records |
| S3 | (90.4, 62.6) | Supervisor's office |
| S4 | (91.6, 32.4) | Print room |

- **Using a switch:** hold for 1 second. The click makes a small noise (`Sounds.MakeSound`, range 8).
- **A guard comes to look.** The nearest guard whose patrol crosses that room walks to the switch, looks round for 3 seconds, and turns the lights back on. This takes about 20 seconds from the click. The player can use it to pull a guard away from a door.
- **Always lit:** the lobby, the corridors and the bridge. They have no switch.
- **Always dark:** the staff room, the old files room and the meeting room. Guards there see 5 units.
- **Guards with torches ignore the dark.** G2 and G8 carry torches.
- **Never required.** Every route can be finished with all four rooms lit.
- **Code needed:** one `LightZone` for each room, covering its whole floor, and a small `RoomLightSwitch` that turns the zone and the room's glowing panels off and on and sends the guard. Nothing else in the light system changes.

**Glass**

- **Glass walls stop people, not eyes.** The lobby, the open office, the meeting room and the supervisor's office have glass fronts, so guards can see through them and so can the player.
- **How:** put glass on a layer that blocks movement and shots but is not in the obstacle mask of `FieldOfView`.
- **Doors stand open.** The only locked one is the west door of the restricted room, at (94, 50). It opens with the pass. The south door, at (140, 40), opens from inside without it.
- **The atrium cannot be fallen into.** The rail is solid on every side, with openings only at the two ends of the bridge.

**The papers**

| Paper | Text | Meaning |
| --- | --- | --- |
| Public file | “NAME: ROOK. STATUS: DEAD. BODY: NOT FOUND” | The version anyone can read |
| Custody record | “FROM: LARYNX, AFTER 19 DAYS. ARRIVED: 5, FILED AS EQUIPMENT. ROOK: ALIVE. SIXTH PERSON: ESCAPED. HELD NOW AT:” and a black bar | The true version. The words match Papyrus's letters from 05 and what Yaaz signed in 15 |
| Signed authorization | “MOVE: 5, AS SUPPLIES. ROUTE: VEIN. SIGNED FOR: THE DIRECTORATE” | The supply route that is still open. Leads to 17 |
| Old roster (optional) | “FIELD UNIT 4. PEOPLE: 6. ROOK: ON DUTY” | The list before anyone changed it |

- **Comparing:** at the tables the two papers lie side by side, and the player taps the line that does not match, “DEAD” and “ALIVE”. A wrong tap does nothing. There is no time limit and nothing can be lost.
- **Rook was alive when he arrived.** Do not say where he is now or that he is alive today. The black bar keeps that for 19.
- **Do not name the sixth person.** Taji's part stays open until 18.
- **Do not name a person as the signer.** The people at the top belong to 19.

**The optional roster**

- In the old files room, on a dark side of the floor. The way through this room also leads to the supervisor's office, so looking for it is not a detour for a careful player.
- It never blocks progress, and nothing later depends on it.

**Two ways at each step**

| Step | Quiet way | Short way |
| --- | --- | --- |
| To the public record | Through the dark staff room and along the south desks | Along the corridor and in by the glass door |
| To the pass, from the record | Through the print room and round the east corridor | Over the glass bridge, in full light |
| To the pass, from the lobby | Old files room, then the meeting room | North corridor |
| To the print room | Out by the restricted room's south door and along the service corridor | Back out by the west door and down the east corridor |

**Cutscenes (1:00 in total)**

| # | Trigger | Length | Shots | Dialogue |
| --- | --- | --- | --- | --- |
| 1. The elevator | Mission start | 8 s | Ahmed alone in the cab; the floor number climbs from 38 to 44 | None |
| 2. The top floor | Follows 1 | 9 s | The doors open; the lobby, the glass, the city beyond; blend to gameplay | None |
| 3. The public file | Take the public record | 5 s | Ahmed between the brown shelves; insert of the file | None |
| 4. Two records | Finish comparing | 15 s | Ahmed between the tables, the city behind him; insert of both papers | Ahmed: “They rewrote the casualty report.” |
| 5. The bell | Follows 4 | 8 s | The lobby; the bell; two guards step out; the buttons go dark | None |
| 6. The signature | Take the authorization | 6 s | Ahmed at the copier; insert of the paper | None |
| 7. Another way down | Reach the cradle | 9 s | The cradle goes down the wet face of the tower, with the city below | None |

- **One line in the whole mission.** It is the line from the original brief. After 15, Ahmed has nobody to talk to on the radio, and the silence should be felt.
- **All seven play live in the game, not as video,** with the character the player chose (section 5, step 6). If that is Rook, the name on the papers becomes `OPERATIVE 02`, so that nobody reads their own death.
- **Interludes:** 1 and 2 are the opening (17 s) and 7 is the ending. Cutscenes 3 to 6 are allowed in addition to section 5.
- **Checkpoint:** saves when cutscene 5 ends, with the player at the reading tables, both records in hand and the two new guards in the lobby. A retry keeps the pass, both records and the roster if it was found. All rooms are lit again.
- **Skip and evidence:** the three required papers must appear on readable evidence cards, and the line in the mission log, so that skipping a cutscene hides nothing.
- **Voice:** timed subtitles with voice slots until recordings are supplied.

**Guards**

Nine on the floor at the start and two from the elevator, eleven in all. The scene has 28. Move and reuse them, and leave the rest out.

| Guard | Patrol | In this mission |
| --- | --- | --- |
| G1 | (24.4, 36.4), (12, 36.4), (5, 38.4) | Lobby, south side |
| G2 | (37, 31.2), (54, 31.2), (56.2, 23) | Open office. Torch |
| G3 | (56.6, 9.6), (74, 9.6), (74.4, 20) | Public shelves |
| G4 | (32.4, 56.8), (31.6, 40), (44, 36.2) | West and south corridor |
| G5 | (47, 57.6), (62, 57.6), (76, 57.6) | North corridor, past the bridge |
| G6 | (90.4, 55), (90.4, 36.6), (79, 36.2) | East corridor, by the restricted door |
| G7 | (73, 69.6), (64.6, 72.4), (74, 85.4) | Supervisor's office |
| G8 | (98.6, 80), (98.6, 67.4), (126.6, 67.4), (128, 80), (144, 78) | Restricted records. Torch |
| G9 | (121, 12), (140, 12), (143, 24) | Plant room |
| G10 | (92, 38.4), (108, 38.4), (128, 38) | From the elevator. Service corridor |
| G11 | (81, 28), (82, 20), (104, 21.4) | From the elevator. Print room |

- **G10 and G11 are switched off until cutscene 5.** They then start in the lobby and walk to their patrols, so the player has at least 20 seconds before either is near.
- **G1 looks away** from the elevator when the player gets control. No guard may see the player for the first 10 seconds.
- **Slower loops:** each guard pauses 6 to 10 seconds at each end and turns to look before moving on. Aim for a safe gap of at least 8 seconds on every required crossing, measured with all rooms lit and counting what guards see through the glass.
- **The bridge** needs its own check: G4, G5 and G6 must leave a gap of at least 8 seconds in which none of them faces it.
- **Body hiding:** five proposed spots, at (24.6, 4), (25.6, 64), (75.6, 3.4), (147, 43.4) and (146.6, 32.6). The scene already has 10 `BodyHidingSpot` objects and 10 `BodyHideOfficeCabinet` objects to move and reuse. Validate every one.
- **Camera:** no ceiling in gameplay. Walls on the camera's side of the player fade with `MissionOccluders`. Cutscenes 2 to 6 may show a ceiling, switched on for that shot only.
- **The city is scenery.** Use a few flat blocks with a window texture and one flat sky, with no colliders and no shadows. No real reflections on the glass.
- **Mobile performance:** at most four real lights in view. The ceiling panels, the corridor strips and the windows are glowing shapes, not lights. Rain falls only outside and at the cradle.
- **Pacing check:** the required route is about 449 units. The rest comes from watching patrols, searching the shelves and comparing the papers. If a normal first clear is under 16 minutes, lengthen guard pauses first. If it passes 18 without the roster, shorten them. Do not add guards. Record measured times; the budgets above are estimates.
- **Replay requirements:** Both records; roster; no unnecessary eliminations.
- **Narrative handoff:** Rook is dead in the public file and alive in the custody record, which connects Papyrus's letters with Yaaz's account. The signed authorization names the supply route that is still open, VEIN, and sends Ahmed to mission 17.
- **Acceptance:** implement and verify the above plus all ten steps in section 5; confirm the 17-minute plan and checkpoint in section 6.0; confirm that the copy of the original scene opens and is unchanged, that the elevator can never be used as an exit, that guards see through glass but cannot walk or shoot through it, that each switch darkens only its own room and that a guard always turns it back on, that every drawn cone matches what the guard can really see, that torch guards ignore the dark, that the restricted door opens only with the pass and the south door never traps the player, that the two late guards appear once and also after a retry, that the mission can be finished without a takedown, without a switch and without being seen, that a retry from the checkpoint restores the pass and both records, that all seven cutscenes restore control and work with at least three characters, including Rook, and that the measured time is reported; preserve original scene identity; commit and stop.

### 17. VEIN VOYAGE

**Invocation:** `Redesign VEIN VOYAGE following the Campaign Redesign Master Document.`

**Target:** 17 minutes of gameplay for a normal first clear, plus 1:00 of cutscenes. One checkpoint (section 6.0). | Supply network.

**Story in one paragraph:** The signed authorization named one route that is still open: VEIN. It is a railway line. Ahmed reaches a rail yard in the mountains at night, where a long freight train is about to leave. On the last wagon, under a cover, is Octane's launch, the boat reported missing from LARYNX. His record and a second one in the goods shed show the same D-17 cargo going from the boat to the train. Ahmed climbs on as it pulls out. In a wagon marked D-17 he finds food and beds for five. In the office carriage he finds the ledger that joins the whole route together, and a recorded call. The Commander has offered to spare what is left of Switch's team in return for Ahmed. Switch gives him up. Every guard on the train is now looking for him, and there is nowhere to go but back along the wagons. He uncouples the last one, and the train leaves without him.

- **World redesign:** two areas. A rail yard in the mountains at night, and then the train itself, moving through pine forest and over a high bridge.
- **Tone:** grounded and tense, like 13 to 16. Cold moonlight, a few warm lamps, and a train that never stops.
- **How it differs from its neighbours:** 16 is one floor of a tower and 18 is a restricted yard. This is the only mission that moves.
- **Size:** the yard is about 230 by 100 units. The train is ten vehicles, about 220 units long.
- **New in this design, not in the original brief:** the rail yard, the train, the bridge, the goods shed, the three ways past each wagon, uncoupling the last wagon, two extra guards for the hunt, and the exact words of the call. Hanzo chose the train on 26 December 2026.
- **Kept from the brief:** three shipment points, the route ledger, the extra cargo record, the tracking shot, the repeated D-17 code, both given lines, and the betrayal at the ledger.
- **Protect the current scene:** save a copy as `VEIN VOYAGE (Original)`, outside the build list, before changing anything. The mission keeps its name, its place in the campaign, its unlocks and its player and manager objects.
- **Train models:** made for this mission, because the project had none. Import the `Cold_State_Train_Kit` folder (see The train kit below).
- **Images:** overview, gameplay view, layout map, cutscene sheet, evidence sheet, the three ways past a wagon and the train models (`Vein_Voyage_05` to `11`). Copy them to `Docs/CampaignRedesign/Evidence/vein-voyage/` before starting. The earlier port pictures (`Vein_Voyage_Concept_01` to `04`) are not used.

**The places**

Area 1, the yard. X runs along the tracks. The four tracks are at Z 38, 52, 66 and 80. The train stands on the one at Z 52.

| Place | Position (X, Z) | What it is |
| --- | --- | --- |
| Start | (-22, 16) | The yard gate, south-west |
| First record | (15, 45.6) | Beside the last wagon, which carries Octane's launch |
| Second record | (84, 99.4) | A desk in the goods shed. Its platform is 1.9 units high, with a ramp at the west end |
| Extra cargo record | (150, 27) | A box beside the door of the signal box. Optional |
| Climb on | (27.4, 58.4) | North side, behind the launch wagon |

Area 2, the train. The floor of every wagon is 2.2 units above the ground. Wagon centres are 22 units apart, the first at X 16.

| # | Wagon | Centre X | In this mission |
| --- | --- | --- | --- |
| 1 | Flat wagon with the launch | 16 | The player starts here, and ends here |
| 2 | Container | 38 |  |
| 3 | Boxcar, side doors open | 60 | Hiding spot |
| 4 | Tank | 82 |  |
| 5 | Boxcar marked D-17 | 104 | Third record, at (106.4, 52). Hiding spot |
| 6 | Container | 126 |  |
| 7 | Office carriage | 148 | Ledger and recorded call, at (150.2, 52) |
| 8 | Flat wagon with crates | 170 | Closed until the hunt |
| 9 | Boxcar | 192 | The two hunters wait inside |
| 10 | Engine | 216 | Scenery |

**17-minute plan**

| # | Stage | What the player does | Budget | Notes |
| --- | --- | --- | --- | --- |
| 1 | Enter | Reach the tracks from the gate | 1:00 |  |
| 2 | First shipment point | Find Octane's missing launch and its record | 3:00 |  |
| 3 | Second shipment point | Cross the tracks to the goods shed, take the record, get back and climb on | 3:00 |  |
| 4 | Third shipment point | Move up the train to wagon D-17 | 3:00 |  |
| 5 | Route ledger | Reach the office carriage, take the ledger, hear the call | 3:00 | Saves here |
| 6 | Hunted | Get back to the last wagon while the train is searched, and uncouple it | 4:00 | New |
|  | **Gameplay total** |  | **17:00** |  |
|  | **With the extra cargo record** |  | **18:30** |  |
|  | **Seven cutscenes, counted separately** |  | **1:00** |  |

- **Objective text:** “Find the first shipment”, “Find the second shipment”, “Get on the train”, “Find the third shipment”, “Find the route ledger”, “Uncouple the last wagon”.

**How the train moves**

- **The train stands still and the world moves.** Wagons, guards, colliders and navigation never move. The track, ground, trees and rock slide past from east to west, in pieces that jump back to the front when they are out of sight. Nothing else in the game code needs to know that this is a train.
- **Speed:** about 18 units per second. Lower it if it makes players feel sick, and test that on a real phone.
- **Two sets of scenery:** forest during stages 4 and 5, and the bridge during stage 6. Change from one to the other during cutscene 5, when nobody can see outside.
- **Small signs of movement:** a slight camera sway of no more than 0.05 units, a hanging lamp that swings, and wheel sounds. Give the sway an off switch in the settings.
- **Sound covers noise.** On the train, the player's footsteps carry half as far as normal. Taps on metal ladders do not.
- **Nobody can fall off.** Invisible walls follow the edges of every roof, step and platform. They must not block shots or guard sight.

**Three ways past a wagon**

| Way | Where | Good for | Bad for |
| --- | --- | --- | --- |
| Inside | Through the end doors | Out of sight of the other wagons | A guard may be in there, with no room to pass |
| Outside step | 1.6 units wide, along both sides, with a rail | Fast | Anyone on the same side sees along the whole wagon |
| Over the roof | Ladder at each end | Hidden from guards below | Climbing takes 2 seconds, and roof guards search here in stage 6 |

- **Which wagons have which:** boxcars and the office have all three. Containers and the tank have the step and the roof. Flat wagons are open.
- **Tightest spot:** beside an open boxcar door the outside step narrows to about 1.1 units. Keep the player's collider under 0.45 in radius there, and test it first.
- **Between wagons** there is a yellow plate at floor height, so the player only walks. There is no jumping.
- **The ladders need a climb action.** I found no ladder script in the project. If it is not ready in time, leave the roofs to the guards: every route in the mission can be finished with the inside and the steps alone.

**The end: uncoupling the wagon**

- At (28.6, 52), on the end of the first container wagon, hold for 2 seconds to pull the pin. It cannot be done while a guard sees the player.
- Cutscene 7 then takes over. The launch wagon slows and stops just past the bridge. The train goes on into the dark with every guard still on it.
- **Why it works for the story:** Ahmed leaves with the boat that started the trail, and nobody has to believe in a jump from a high bridge.

**The papers**

| Paper | Text | Meaning |
| --- | --- | --- |
| Shipment 1, launch | “CARGO: D-17. FROM: LARYNX. STATUS: REPORTED MISSING”, with a note by hand: “I should have opened the box.” | Octane's transfer in 03 and 04 was the first step |
| Shipment 2, goods shed | “CARGO: D-17. MOVED: LAUNCH TO TRAIN. COUNT: 5” | The same five as in 04, 15 and 16 |
| Shipment 3, wagon | “CARGO: D-17. CONTENTS: FOOD AND BEDS FOR 5. TO: END OF THE LINE” | The cargo is people, and they are still being fed |
| Route ledger | “1 LARYNX. 2 LAUNCH. 3 VEIN. 4 THE CACHE” | Joins the route together and points to 18 |
| Extra cargo record (optional) | “BEDS SENT: 6. SENT BACK: 1. REASON: NOT NEEDED” | The sixth person got away |

- **Do not say where Rook is.** “End of the line” is all Ahmed learns. The place belongs to 19.
- **Do not name the sixth person.** Taji's part stays open until 18.
- **The three records must be taken in order.** The markers appear one at a time. The extra record can be taken at any time in the yard, and not after climbing on.

**The call**

- It is a recording on the office radio, not a meeting. It plays when the player takes the ledger.
- Switch: “You said my people go home.” Commander: “When I have Ahmed.” Switch: “He follows the records. The next one is VEIN.”
- **Switch is not a traitor for money.** The pause before the last line should be the longest in the scene.
- These three lines are new, written to fit the brief. Change them freely, but keep the offer and the answer.

**Two ways at each step**

| Step | Quiet way | Short way |
| --- | --- | --- |
| To the goods shed | West, round the end of the standing container at X 8, away from the lamps | Through the gap in the standing wagons at X 36 |
| Past the open boxcar | South step | Through the wagon, past its guard |
| Into wagon D-17 | North step and the far end door | The near end door |
| Past the office, when leaving | South step, under the lit windows | The west door |
| Back along the train | Swap sides at each plate as the hunters pass | Straight through the boxcars |

**Cutscenes (1:00 in total)**

| # | Trigger | Length | Shots | Dialogue |
| --- | --- | --- | --- | --- |
| 1. The yard | Mission start | 9 s | Tracking shot along the train, past the D-17 marks, ending on Ahmed at the gate; blend to gameplay | Kairo (recorded): “Follow the records, not the orders.” |
| 2. Octane's launch | Take the first record | 9 s | Ahmed beside the wagon; the boat under its cover; insert of the record and the note | Octane (recorded): “I should have opened the box.” |
| 3. The train leaves | Climb on | 8 s | The wagons jerk and roll; the yard lamps slide away behind Ahmed | None |
| 4. Wagon D-17 | Open the third record | 5 s | Inside the wagon, trees going past the open door; insert of the label | None |
| 5. The call | Take the ledger | 15 s | Ahmed at the desk; the red light on the radio; his face as he hears his own name | The call, three lines |
| 6. Hunted | Follows 5 | 5 s | Outside, on the bridge; two torches come on along the roofs | Guard (radio): “He's on the train. Search every wagon.” |
| 7. Left behind | Uncouple the wagon | 9 s | Ahmed on the last wagon beside the boat; the red tail lights shrink and go | None |

- **Kairo's line is a saved message,** because Ahmed has had no radio help since 14.
- **All seven play live in the game, not as video,** with the character the player chose (section 5, step 6). If that is Switch, Octane or Kairo, the recorded voice becomes a stand-in with the name `SOURCE`. The Commander still says “Ahmed”, because that is who he is hunting.
- **Interludes:** 1 is the opening (9 s) and 7 is the ending. Cutscenes 2 to 6 are allowed in addition to section 5.
- **Checkpoint:** saves when cutscene 6 ends, with the player in the office carriage, all three records and the ledger in hand, and the hunt running. A retry starts from the same place, with the extra record if it was found.
- **Skip and evidence:** the three records and the ledger must appear on readable evidence cards, and the three lines of the call in the mission log, so that skipping a cutscene hides nothing.
- **Voice:** timed subtitles with voice slots until recordings are supplied.

**Guards**

Six in the yard, five on the train and two more for the hunt, thirteen in all. That is the number already in the scene. Move and reuse them.

| Guard | Patrol | In this mission |
| --- | --- | --- |
| G1 | (8, 31), (28, 29.6), (44, 31) | Open ground south of the tracks |
| G2 | (28, 45.4), (74, 45.4) | South side of the train |
| G3 | (54, 60), (20, 60) | North side of the train |
| G4 | (32, 73), (76, 73) | Between the standing wagons |
| G5 | (98, 96), (56, 96) | Goods shed platform |
| G6 | (138, 28), (166, 28) | Signal box |
| G7 | (30, 56), (46, 56) | Container, north step |
| G8 | (54, 52), (66, 52) | Inside the open boxcar |
| G9 | Round the tank: (73, 48), (91, 48), (91, 56), (73, 56) | Tank, both steps |
| G10 | (133, 48), (119, 48) | Container, south step |
| G11 | (157, 48.6), (157, 55.4) | East end of the office |
| G12 | From (190, 52) west through the crates and the office | Hunt only |
| G13 | From (182, 52) west, then the north step of the office | Hunt only |

- **Two areas, two groups.** G7 to G13 are switched off until the player climbs on, and G1 to G6 are switched off after that.
- **How the hunt works:** G12 and G13 search one wagon at a time, moving west. Each looks into a wagon for 6 seconds before going on. G7 to G10 turn and search towards the east. The player slips between the two groups, and changes sides or goes inside as they pass.
- **It is a search, not an alarm.** Nobody knows where the player is. Being hunted does not count as being seen, and the mission can still be finished as a ghost.
- **Hunters never camp.** No guard may stand still within 12 units of the uncoupling point for more than 8 seconds.
- **Safe gaps:** aim for at least 8 seconds on every required crossing in the yard, and at least 6 seconds at every plate on the train.
- **Head start:** after cutscene 6, no guard enters the office for 12 seconds.
- **Light:** normal sight, 10 units and 90 degrees, in both areas. This mission does not use the dark rule from 13, so that the hunt is easy to read.
- **Body hiding:** five proposed spots, at (20, 20), (98, 103) and (118, 30) in the yard, and (54.6, 50.2) and (100.2, 50.2) on the train. Validate every one.
- **Camera:** use `MissionOccluders`. The roofs of the boxcars and the office are separate objects, so list them first. Standing wagons in the yard are up to 8 units high and hide the player from the south: add them all.
- **Pacing check:** the required route is about 617 units, roughly 90 seconds at the player's speed of 7 units per second. The rest comes from watching patrols, reading and waiting for gaps. If a normal first clear is under 16 minutes, lengthen guard pauses first. If it passes 18 without the extra record, shorten them. Do not add guards. Record measured times; the budgets above are estimates.

**The train kit**

| File | Triangles | Notes |
| --- | --- | --- |
| `Train_Engine` | 9,088 | 26 units long |
| `Train_Boxcar` | 7,564 | Roof and two sliding doors are separate. A door opens by moving 6.15 units along the wagon |
| `Train_Office_Carriage` | 9,020 | Roof is separate. Furnish it with project props |
| `Train_Tank_Wagon` | 4,984 |  |
| `Train_Container_Wagon` | 3,792 | Holds the project's own container at scale 1.0 |
| `Train_Flat_Wagon` | 4,872 |  |
| `Train_Gangway` | 140 | The plate between two wagons |
| `Train_Track_8m` | 476 | Repeats every 8 units |
| `Train_Bridge_36m` | 3,492 | Repeats every 36 units |
| `Train_Signal` | 512 |  |

- **One texture for everything:** `Train_Palette.png`. Two materials, `Train_Palette` and `Train_Glow`. Windows and headlights use the second.
- **Size:** built to the scale of this project's characters, about 3 units tall. Import with scale factor 1. The pivot is the centre of the wagon, at ground level.
- **Whole train:** about 64,000 triangles without the containers and props. Mark nothing as static in the scrolling scenery.
- **Colliders are not included.** Use simple boxes for the floor, the four walls and the rails. Do not use mesh colliders.
- **Mobile performance:** at most four real lights in view. Windows and lamps are glowing shapes. Hide wagons more than 60 units from the player. Trees in the scenery need no shadows.

- **Replay requirements:** All shipment points; extra record; alternate route.
- **Narrative handoff:** The route ledger ties Octane's first transfer to the final cache, and sends Ahmed to mission 18. Switch's answer gives the Directorate his trail, and a search order goes out. He enters Act V hunted, not following another lead.
- **Acceptance:** implement and verify the above plus all ten steps in section 5; confirm the 17-minute plan and checkpoint in section 6.0; confirm that the copy of the original scene opens and is unchanged, that the scenery loops with no visible jump, that no guard, collider or navigation surface moves with it, that the player cannot leave the train or get stuck between wagons, that every wagon can be passed in at least two ways without the ladders, that the two hunters appear once and also after a retry, that the pin cannot be pulled while the player is seen, that the mission can be finished without a takedown and without being seen, that a retry from the checkpoint restores all records and the ledger, that all seven cutscenes restore control and work with at least three characters, including Switch, and that the measured time is reported; preserve original scene identity; commit and stop.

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

- **Cinematic and dialogue:** Wide restricted yard; close-up authentic seal. Ahmed: “This is enough to name them.” Kenji (radio): “The pickup is gone. They knew.” Taji, visible near the blocked exit: “Go. Get it out.” Taji’s fixed sacrifice occurs after the player completes the escape trigger, not because of player failure. A short credited report confirms she was killed; no mandatory combat or gore. **From 04:** before the final obstruction, Taji confirms who she is in one line: “Six beds. I was the one who got out.” Her existing line and sacrifice then follow unchanged.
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
