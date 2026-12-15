# COLD STATE — Campaign Redesign Master
Sleepy Sailor Interactive | Codex execution specification | 15 December 2026

## 1. Invocation contract

Place this file at `Docs/Cold_State_Campaign_Redesign_Master.md` in the redesign worktree. Each invocation authorizes exactly one named mission. Example:

> Redesign PAPER TRAIL PROTOCOL 1 according to Docs/Cold_State_Campaign_Redesign_Master.md. Execute the implementation in Unity, validate it, commit only this mission and necessary shared infrastructure, then stop.

Use the exact scene name, case-insensitive only if uniquely resolved. Never infer the next mission or batch multiple scenes. If a name is ambiguous, stop and report candidates. The first invocation may create reusable infrastructure; later invocations must reuse it. Do not merely return a plan: implement, test and report. A blocked run must report its blocker rather than claim completion.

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

Act I (01–04): assignment and first discrepancies. Act II (05–08): logistics network. Act III (09–12): missing operatives and contradictory records. Act IV (13–17): betrayal and independent investigation. Act V (18–21): evidence chain and exposure. Optional intel enriches the story but mandatory beats remain understandable without it. Preserve linear campaign progression; optional choices affect local dialogue/debrief, not future mission unlocks unless explicitly specified.

## 5. Mandatory per-mission execution sequence

1. Resolve exact scene and stable mission ID; inspect baseline gameplay, existing objective and camera wiring. Record baseline screenshots, scene hierarchy, asset inventory and known defects. If Unity cannot run, do not claim visual or runtime verification.
2. Read the named mission brief below and existing lore. Author a scene-specific shot list, dialogue/subtitles, objective graph and layout plan. Implement them in the same run.
3. Block out the level with existing modular assets. Give each area a purpose: insertion, observation, objective, optional intel and exit where applicable. Provide at least two meaningful routes where geometry permits; differentiate route cost, visibility and optional rewards. Avoid empty traversal and enemy-count padding. Preserve mobile camera readability and performance.
4. Implement narrative props and objectives with existing interaction interfaces. Add only missing reusable components, such as MissionNarrativeDefinition, MissionCinematicController, MissionObjectiveDirector, EnvironmentalIntel, NarrativeTrigger and MissionMasteryTracker; inspect existing equivalents first. Existing GameManager remains completion authority. Required objectives gate success; optional objectives never block it. Keep objective state idempotent and resettable.
5. Author actual Timeline/PlayableDirector assets, Cinemachine virtual cameras, animation tracks, subtitle cues and scene bindings. Use Unity Editor APIs, not blind YAML replacement. Opening: 20–40 seconds, generally 3–5 shots; ending: 5–15 seconds if useful. Use existing humanoid locomotion, gestures, turns and crouch clips; retarget verified Mixamo clips if available. If missing, use available compatible clips or procedural staging and report substitutions. Do not claim voice acting: use timed subtitles and existing licensed audio, with voice slots for later recordings. No synthetic voice cloning. Avoid static player-idle plus typing text as the main briefing.
6. Camera direction: establishing wide, character medium/over-shoulder, clue insert, reaction and gameplay blend as appropriate. Check framing at landscape mobile aspect ratios, clipping, occlusion, animation foot sliding and character scale. Keep dialogue concise, readable and speaker-labelled. No new cinematic package upgrades. Skip and retry paths must restore input, gameplay camera, HUD, AI and timing exactly once; do not allow damage during intro. Start gameplay timer after control returns. Preserve pause/failure behavior.
7. Bake target scene NavMesh using existing agent types and surfaces. Revalidate paths to every required objective, alternate route, extraction, patrol waypoint and body-hiding approach/storage/removal anchor. Check dynamic obstacles, links, colliders and FOV occlusion. Reuse existing body-hiding validator; do not run a scene-mutating all-campaign tool. Avoid changes to global navigation settings.
8. Implement mission mastery using existing XP/reward authority: ghost, nonlethal where feasible, optional intel, route challenge and time target. Record results without duplicate rewards; retries/replays cannot regrant first-clear rewards. No new economy schema or live service calls. Cinematics do not count toward time targets.
9. Run compile, available EditMode/PlayMode tests and target-scene smoke tests. Exercise normal clear, failure/retry, skip, optional objective ignored/completed, replay and progression save. Capture before/after screenshots, shot previews and actual gameplay timing if possible. Profile on available hardware; do not label desktop results as mobile validation. Fix regressions or mark blocked. Human artistic and device QA remain outstanding unless performed.
10. Save a per-mission record under `Docs/CampaignRedesign/<scene-slug>.md` with base SHA, actual scene GUID, asset paths, objective graph, shot list, dialogue, timing, tests, evidence paths, limitations and commit SHA (or report SHA after commit). Review git diff, ensure no unrelated scenes changed, commit `Redesign <EXACT SCENE NAME>: narrative and gameplay`, then STOP. Report next suggested mission only; never execute it.

## 6. Mission-specific requirements

Each brief supplies the minimum creative direction. Dialogue is proposed subtitle text; Codex may refine wording without changing the story beat. Durations are first-clear gameplay targets, not measured results. Optional route and mastery targets must be adjusted to the actual scene after testing.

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
- **Cinematic and dialogue:** Wide exchange area; cut to two NPCs gesturing; reaction and gameplay blend. Commander: “Identify the courier before you act.”
- **Replay requirements:** Correct identification without alert; alternate observation point.
- **Narrative handoff:** Manifest identifies logistics compound.
- **Acceptance:** implement and verify the above plus all ten steps in section 5; preserve original scene identity; commit and stop.

### 04. LARYNX LABYRINTH

**Invocation:** `Redesign LARYNX LABYRINTH following the Campaign Redesign Master Document.`

**Target:** 9–12 minutes | Missing supplies.

- **World redesign:** Container doors and dead trees; create distinct cargo lanes and perimeter route.
- **Gameplay sequence:** Match shipment markings to manifest, inspect correct cargo, exit; optional inventory ledger.
- **Cinematic and dialogue:** Tracking shot along containers; insert D-17 marking. Ahmed: “These shipments aren’t on the register.”
- **Replay requirements:** Correct cargo first; perimeter route; ledger.
- **Narrative handoff:** Ledger points to correspondence archive.
- **Acceptance:** implement and verify the above plus all ten steps in section 5; preserve original scene identity; commit and stop.

### 05. MEMO MELTDOWN

**Invocation:** `Redesign MEMO MELTDOWN following the Campaign Redesign Master Document.`

**Target:** 8–10 minutes | Evidence suppression.

- **World redesign:** Office boxes, desks and shelves; separate records room from administrative floor.
- **Gameplay sequence:** Recover correspondence before scripted evidence purge; optional backup copy. Timer begins after discovery, with generous readable warning.
- **Cinematic and dialogue:** Insert papers being removed; medium Ahmed approaching. Commander: “Get the correspondence before it disappears.”
- **Replay requirements:** Backup recovered; no alert; timely retrieval.
- **Narrative handoff:** Correspondence identifies D-17 shipment.
- **Acceptance:** implement and verify the above plus all ten steps in section 5; preserve original scene identity; commit and stop.

### 06. SINUS SECRETS

**Invocation:** `Redesign SINUS SECRETS following the Campaign Redesign Master Document.`

**Target:** 9–12 minutes | Cargo investigation.

- **World redesign:** Containers, barrels and cardboard boxes; organize cargo by fictional markings and create a second route.
- **Gameplay sequence:** Inspect shipment labels, recover manifest from correct container, extract; optional duplicate manifest.
- **Cinematic and dialogue:** Wide cargo yard; close-up mismatched label; Ahmed: “Same shipment. Different destination.”
- **Replay requirements:** No wrong cargo interactions; alternate lane; duplicate manifest.
- **Narrative handoff:** Manifest names informant location.
- **Acceptance:** implement and verify the above plus all ten steps in section 5; preserve original scene identity; commit and stop.

### 07. Voicebox Vale

**Invocation:** `Redesign Voicebox Vale following the Campaign Redesign Master Document.`

**Target:** 10–12 minutes | Informant extraction.

- **World redesign:** Containers, barrels and boxes; create sheltered meeting point and clear escort path.
- **Gameplay sequence:** Locate informant, confirm identity, escort to exit; optional recover informant note. Use simple follow/wait if escort system absent.
- **Cinematic and dialogue:** Wide meeting point; informant emerges; over-shoulder dialogue. Informant: “They know I talked.” Ahmed: “Stay close.”
- **Replay requirements:** Informant unharmed; optional note; alternate exit if feasible.
- **Narrative handoff:** Informant reveals communications relay.
- **Acceptance:** implement and verify the above plus all ten steps in section 5; preserve original scene identity; commit and stop.

### 08. VOCAL CORD VORTEX

**Invocation:** `Redesign VOCAL CORD VORTEX following the Campaign Redesign Master Document.`

**Target:** 10–13 minutes | Communications disruption.

- **World redesign:** Containers, barrels and small crates; distinguish fictional relay station with signage and existing props.
- **Gameplay sequence:** Interact with relay, then escape changed alert state using existing AI hooks; optional copy relay log first.
- **Cinematic and dialogue:** Wide relay yard; insert indicator; Commander: “Take the relay offline.” Ahmed: “I’ll copy its records first.”
- **Replay requirements:** Log recovered; no detection before disruption; escape.
- **Narrative handoff:** Relay log points to surveillance operation.
- **Acceptance:** implement and verify the above plus all ten steps in section 5; preserve original scene identity; commit and stop.

### 09. SILENT WHIRLWIND

**Invocation:** `Redesign SILENT WHIRLWIND following the Campaign Redesign Master Document.`

**Target:** 8–10 minutes | Reconnaissance.

- **World redesign:** Trees and sheltered edges; observation pockets and readable sightlines.
- **Gameplay sequence:** Observe three marked events without compulsory combat; optional additional observation.
- **Cinematic and dialogue:** Wide quiet perimeter; slow pan toward activity. Ahmed: “No contact. I need to see what they’re doing.”
- **Replay requirements:** No eliminations; all observations; unseen clear.
- **Narrative handoff:** Activity points to abandoned compound.
- **Acceptance:** implement and verify the above plus all ten steps in section 5; preserve original scene identity; commit and stop.

### 10. ARCANE BREEZE

**Invocation:** `Redesign ARCANE BREEZE following the Campaign Redesign Master Document.`

**Target:** 10–12 minutes | Abandoned operation.

- **World redesign:** Dead trees and containers; contrast deserted storage with occupied sector.
- **Gameplay sequence:** Investigate abandoned site, recover operation tag, extract; optional evidence of previous team.
- **Cinematic and dialogue:** Wide deserted yard; insert abandoned equipment. Ahmed: “Someone was here before us.”
- **Replay requirements:** All clues; alternate approach; ghost.
- **Narrative handoff:** Tag identifies hidden storage facility.
- **Acceptance:** implement and verify the above plus all ten steps in section 5; preserve original scene identity; commit and stop.

### 11. ALVEOLI ABYSS

**Invocation:** `Redesign ALVEOLI ABYSS following the Campaign Redesign Master Document.`

**Target:** 12–15 minutes | Hidden evidence cache.

- **World redesign:** Trees and container doors; create quiet entry and concealed cargo zone.
- **Gameplay sequence:** Search facility, discover evidence implicating prior orders, recover cache and exit; optional extra file.
- **Cinematic and dialogue:** Quiet establishing shot; clue insert; mid-mission reaction. Ahmed: “These orders carry our authorization.”
- **Replay requirements:** Extra file; no alert; alternate exit.
- **Narrative handoff:** Cache contains encrypted records reference.
- **Acceptance:** implement and verify the above plus all ten steps in section 5; preserve original scene identity; commit and stop.

### 12. KEYBOARD KAMIKAZE 1

**Invocation:** `Redesign KEYBOARD KAMIKAZE 1 following the Campaign Redesign Master Document.`

**Target:** 10–12 minutes | Encrypted records.

- **World redesign:** Crates, barrel stacks, desk and palm assets; stage a temporary records station.
- **Gameplay sequence:** Retrieve encrypted archive through existing interaction; optional second dataset with additional exposure.
- **Cinematic and dialogue:** Medium Ahmed approaching terminal; insert screen. Kairo (radio): “Read the archive before you hand it over.”
- **Replay requirements:** Both datasets; ghost; alternate approach.
- **Narrative handoff:** Archive reveals earlier incident.
- **Acceptance:** implement and verify the above plus all ten steps in section 5; preserve original scene identity; commit and stop.

### 13. VISIONS & VAPOUR

**Invocation:** `Redesign VISIONS & VAPOUR following the Campaign Redesign Master Document.`

**Target:** 10–12 minutes | Reconstruct earlier incident.

- **World redesign:** Barrels and trees; arrange three evidence locations into a readable environmental sequence.
- **Gameplay sequence:** Inspect three clues, assemble incident report, exit; optional fourth clue.
- **Cinematic and dialogue:** Wide aftermath; three short clue inserts during gameplay. Ahmed: “The report left out an entire team.”
- **Replay requirements:** All evidence; no eliminations; alternate clue order.
- **Narrative handoff:** Report connects Commander to next operation.
- **Acceptance:** implement and verify the above plus all ten steps in section 5; preserve original scene identity; commit and stop.

### 14. VEILED SURGE

**Invocation:** `Redesign VEILED SURGE following the Campaign Redesign Master Document.`

**Target:** 10–14 minutes | Conflicting orders.

- **World redesign:** Trees, bushes and container doors; create two routes from evidence area to exit.
- **Gameplay sequence:** Recover mission history; Commander orders destruction; optional preserve a copy before completing extraction. Do not branch campaign unlocks.
- **Cinematic and dialogue:** Wide cargo perimeter; mid-mission document insert and reaction. Commander: “Destroy that file.” Ahmed: “Why is my name on it?”
- **Replay requirements:** Preserve copy; unseen exit; alternate route.
- **Narrative handoff:** Ahmed begins independent investigation.
- **Acceptance:** implement and verify the above plus all ten steps in section 5; preserve original scene identity; commit and stop.

### 15. VEIL OF MIST

**Invocation:** `Redesign VEIL OF MIST following the Campaign Redesign Master Document.`

**Target:** 9–12 minutes | Loss of guidance.

- **World redesign:** Audit existing geometry; use modest fog only if mobile profiling permits; landmarks and readable routes.
- **Gameplay sequence:** Locate three navigation landmarks, recover independent contact coordinates, exit; optional signal log.
- **Cinematic and dialogue:** Wide obscured landscape; radio fades. Ahmed: “Commander? ... I’ll find my own way.”
- **Replay requirements:** All landmarks; optional log; ghost.
- **Narrative handoff:** Coordinates point to personnel records.
- **Acceptance:** implement and verify the above plus all ten steps in section 5; preserve original scene identity; commit and stop.

### 16. PERFORMANCE REVIEW PANIC

**Invocation:** `Redesign PERFORMANCE REVIEW PANIC following the Campaign Redesign Master Document.`

**Target:** 10–12 minutes | Falsified personnel reports.

- **World redesign:** Shelves, corner desks and storage boxes; distinguish administrative and restricted records rooms.
- **Gameplay sequence:** Compare two personnel records and recover signed authorization; optional unaltered roster.
- **Cinematic and dialogue:** Office establishing shot; insert conflicting reports. Ahmed: “They rewrote the casualty report.”
- **Replay requirements:** Both records; roster; no unnecessary eliminations.
- **Narrative handoff:** Authorization identifies remaining supply route.
- **Acceptance:** implement and verify the above plus all ten steps in section 5; preserve original scene identity; commit and stop.

### 17. VEIN VOYAGE

**Invocation:** `Redesign VEIN VOYAGE following the Campaign Redesign Master Document.`

**Target:** 12–15 minutes | Supply network.

- **World redesign:** Barrels and sheltered edges; build distinct staging zones using local geometry.
- **Gameplay sequence:** Trace three shipment checkpoints, recover route ledger and exit; optional extra cargo record.
- **Cinematic and dialogue:** Tracking shot across staging area; insert repeated D-17 code. Kairo: “Follow the records, not the orders.”
- **Replay requirements:** All checkpoints; extra record; alternate route.
- **Narrative handoff:** Ledger identifies final intelligence cache.
- **Acceptance:** implement and verify the above plus all ten steps in section 5; preserve original scene identity; commit and stop.

### 18. CRYPTIC AIRFLOW

**Invocation:** `Redesign CRYPTIC AIRFLOW following the Campaign Redesign Master Document.`

**Target:** 12–15 minutes | Final intelligence cache.

- **World redesign:** Container doors and sheltered edges; separate archive cargo from decoy cargo.
- **Gameplay sequence:** Identify authentic cache using prior mandatory clue, recover it, extract; optional corroborating document.
- **Cinematic and dialogue:** Wide restricted yard; close-up authentic seal. Ahmed: “This is enough to name them.”
- **Replay requirements:** Correct cache first; corroboration; ghost.
- **Narrative handoff:** Cache identifies leadership meeting.
- **Acceptance:** implement and verify the above plus all ten steps in section 5; preserve original scene identity; commit and stop.

### 19. BOARDROOM BREACH

**Invocation:** `Redesign BOARDROOM BREACH following the Campaign Redesign Master Document.`

**Target:** 12–15 minutes | Directorate leadership.

- **World redesign:** Corner desks, shelves and storage boxes; stage meeting room using verified furniture.
- **Gameplay sequence:** Observe scripted conversation, retrieve leadership records, exit; optional meeting notes.
- **Cinematic and dialogue:** Over-shoulder NPC conversation; insert records; Ahmed reaction. Directorate official: “The operation never existed.”
- **Replay requirements:** Full conversation observed; notes; no detection.
- **Narrative handoff:** Records identify defensive compound.
- **Acceptance:** implement and verify the above plus all ten steps in section 5; preserve original scene identity; commit and stop.

### 20. RIBCAGE REALM

**Invocation:** `Redesign RIBCAGE REALM following the Campaign Redesign Master Document.`

**Target:** 14–18 minutes | Secure evidence chain.

- **World redesign:** Bushes, barrels and container doors; perimeter and interior routes with clear checkpoints.
- **Gameplay sequence:** Recover two evidence components, combine via existing interaction, reach extraction; optional independent corroboration.
- **Cinematic and dialogue:** Wide compound; medium Ahmed checking evidence. Kairo: “Keep both copies. They can erase one.”
- **Replay requirements:** Both optional and required evidence; alternate route; ghost.
- **Narrative handoff:** Evidence establishes final confrontation.
- **Acceptance:** implement and verify the above plus all ten steps in section 5; preserve original scene identity; commit and stop.

### 21. AORTIC ARSENAL

**Invocation:** `Redesign AORTIC ARSENAL following the Campaign Redesign Master Document.`

**Target:** 18–22 minutes | Expose the Directorate.

- **World redesign:** Containers, barrels and boxes; three distinct zones for evidence, confrontation and extraction.
- **Gameplay sequence:** Secure final records, trigger noninteractive confrontation, transmit evidence via fictional terminal and extract. No compulsory boss system; optional preserve extra testimony.
- **Cinematic and dialogue:** Wide compound; mid-mission confrontation with Commander via radio; final insert transmission confirmed. Commander: “You were following orders.” Ahmed: “That is exactly why this ends here.”
- **Replay requirements:** Complete evidence chain; extra testimony; clean extraction.
- **Narrative handoff:** Closing beat: evidence is public, Ahmed’s future uncertain.
- **Acceptance:** implement and verify the above plus all ten steps in section 5; preserve original scene identity; commit and stop.

## 7. Completion report contract

Return: requested scene and GUID; branch and commit SHA; implemented world changes; cinematic duration and shot list; objectives and mastery; NavMesh and test results; preview paths; measured versus target gameplay duration; remaining blockers and human QA. State explicitly whether any other mission scene changed. Never mark unexecuted tests passed. Do not proceed to another mission.

## 8. Source references

- https://github.com/h4sashi/lt_ahmed/blob/Solana/ProjectSettings/EditorBuildSettings.asset
- https://github.com/h4sashi/lt_ahmed/blob/a197c8d1538a494a5260782adc00194f3ace744b/Docs/CampaignBodyHiding-placements.json
- https://github.com/h4sashi/lt_ahmed/blob/a197c8d1538a494a5260782adc00194f3ace744b/Packages/manifest.json
- https://github.com/h4sashi/lt_ahmed/commit/a197c8d1538a494a5260782adc00194f3ace744b

This specification is a proposed creative direction, not a claim that the levels have been redesigned or runtime-tested. Full prefab availability, release roster and animation compatibility must be checked in the local Unity project.
