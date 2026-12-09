# Lt. Ahmed — Adaptive Tactical Stealth
## Mission Design & Level Standardization Implementation

**Status:** Codex implementation directive  
**Repository:** `h4sashi/lt_ahmed`  
**Audited reference:** `Solana`, commit `2776465532363bdb86b3c14c64dcdd47c021e683` (2026-12-02)  
**Unity:** `6000.2.6f2`  
**Destination:** `Docs/MissionDesign_Implementation.md`  
**Dependency:** `Docs/MissionProgression_Implementation.md` (core progression integration and validation)

---

## 1. Mandate

Turn Lt. Ahmed's existing 12-level campaign into a varied, coherent mobile stealth-action experience. Do not increase the number of release missions to compensate for repetitive objectives. Make the existing mechanics interact with level layouts and objective changes so that each mission asks a different question of the player.

**Design pillar: One mission. Multiple approaches. Changing circumstances. Meaningful consequences.**

The project already has joystick/camera controls, patrols, perception and hearing, stone distractions, paired takedowns, carrying and concealment, evidence discovery, coordinated guard searches, mission objectives, minimap and terminal UI. Use these systems as the gameplay vocabulary. A mission should feel different because its goals, constraints, opportunities and pacing differ, not because it has more guards.

Keep Lt. Ahmed a flat campaign of levels, with no chapters. Retain the current visual identity, mobile-first controls, Nigerian setting, character roster, authored narrative and existing progression/economy decisions. Treat Hitman-style player agency, Splinter Cell-style tension and Metal Gear Solid-style changing situations as design principles, not assets or mechanics to copy.

This document authorizes a scoped gameplay and level-authoring pass. It does not authorize a full AI rewrite, weapon system redesign, open world, multiplayer, new economy, new playable characters or replacement of established UI.

## 2. Before modifying anything

Read the latest checkout, repository instructions and existing implementation reports. The audited reference is historical; use the current branch as the source of truth. Do not assume that the progression spec has already been implemented. Locate `Docs/MissionProgression.md` and its validation report if present. If core progression is missing, first resolve the dependency or keep new mission experiments in an explicitly non-persistent test harness. Never introduce a second campaign authority.

Inspect these paths and their current successors:

| Existing path | Reuse / inspection requirement |
| --- | --- |
| `Assets/Scripts/MissionObjective.cs` | Preserve objective events, single-fire completion and terminal gating. |
| `Assets/Scripts/ObjectivePresentation.cs` | Preserve briefing reveal, completed feedback, timed dismissal and reduced motion. |
| `Assets/Scripts/GameManager.cs`, `GameManagerFailure.cs` | Use existing success/failure authority and terminal cleanup. |
| `Assets/Scripts/OfficeMissionFlow.cs` | Reference for gated extraction; remove or avoid duplicate progression writes in accordance with progression spec. |
| `Assets/Scripts/ScoreSystem.cs` | Reuse confirmed eliminations; do not make kill count the universal win condition. Inspect repeated callbacks. |
| `Assets/Scripts/NPCcontroller.cs`, `GuardAlertCoordinator.cs`, `GuardIncident.cs` | Preserve patrol, perception and search logic; expose narrowly scoped authored changes through compatible APIs. |
| `Assets/Scripts/BodyCarry.cs`, `BodyHidingSpot.cs`, `StoneThrow.cs`, `PairedTakedown.cs` | Existing player verbs; do not create parallel versions. |
| `Assets/Scripts/NpcFollow.cs`, `NPCCivilian.cs`, `DialogueManager.cs`, `DialogueTrigger.cs` | Inspect actual behavior and limitations before building rescue or narrative features. Presence of scripts does not establish production-ready escort support. |
| `Assets/Editor/CampusLevelBuilder.cs`, `CampusLevelValidation.cs`, `OfficeLevelTools.cs` | Reuse existing level tooling where applicable. Never blindly rebuild a custom-edited scene. |
| `Assets/Editor/MissionSnapshotSetup.cs`, `Assets/Resources/MissionSnapshots/` | Refresh existing captures only when geometry or approved presentation changes. |
| `Assets/LtAhmedMissionCompleteUI/`, `Assets/LtAhmedMissionFailedUI/` | Present actual results and failure reasons; do not replace these views. |
| `ProjectSettings/EditorBuildSettings.asset` | Confirm enabled scene paths; use the approved campaign catalog for runtime ordering. |

Read `Docs/KeyboardCampus.md`, `Docs/GameplayUiRollout.md`, `Docs/ObjectivePresentation.md`, `Docs/GuardCoordination.md`, `Docs/BodyDiscovery.md`, `Docs/EvidenceAndConcealment.md`, `Docs/StoneThrow.md`, `Docs/PlayerControls.md`, and `Docs/MissionFailedUI.txt`. Use the latest master project handoff and narrative documents if present. Do not invent plot facts, character allegiance or connections to other IPs.

### Required initial survey

Create `Docs/MissionDesign_Audit.md` before scene edits. For each enabled mission record: stable ID and exact scene path, current narrative/briefing, required and optional objectives, actual success/failure UnityEvents (including inactive objects), player entry and extraction, guard roles/routes, accessible alternate routes, navigation and collider problems, available hiding spots, existing dialogue/triggers, HUD and tutorial behavior, current duration if measured, and known validation evidence. Note uncertainty explicitly. Inspect actual scenes in Unity, not only filenames or screenshots. Record baseline captures and relevant scene GUIDs. Identify authoring conflicts and preserve unrelated user changes.

## 3. Scope and rollout gates

| Gate | Deliverable | Exit condition |
| --- | --- | --- |
| P0A | Audit and shared mission objective/complication adapters | Existing missions still run; core progression contract verified; reusable components tested. |
| P0B | Pilot three contrasting levels: Paper Trail Protocol 1, Voicebox Vale, Keyboard Kamikaze 1 | Retrieval, authored complication and existing clearance/extraction demonstrated end-to-end. |
| P1 | Complete the remaining campaign authoring, including a rescue pilot where feasible | All 12 release levels pass their required objective and terminal tests; variety matrix implemented or deviations documented. |
| P2 | Performance feedback and replay distinctions | Real statistics connected to existing result model; optional ratings behind an approved policy. |
| Release gate | Mobile profiling and external playtesting | Actual device evidence, no blocking regressions and approved balancing. |

The pilot choices are proposed based on the approved design direction, not proof that current scene layouts already support those roles. If an intended role conflicts with the handoff or existing objectives, document the conflict and implement a compatible variation or leave that item pending for review. Do not silently rewrite story canon. P0B is a design/technical review checkpoint: complete the pilot, save validation evidence and identify rollout risks before bulk conversion. Continue with non-conflicting approved work; do not represent untested missions as complete.

## 4. Shared mission design framework (P0A)

### 4.1 Architecture

Keep campaign identity, unlocks and reward persistence in the progression layer. Keep `GameManager` as the scene-local terminal authority. A scene-local objective runtime may track requirements and emit events, but must never load the next level or write PlayerPrefs/PlayFab directly. Reuse any equivalent implementation found in the current checkout.

Suggested organization (names may be adapted):

```text
Assets/Scripts/Missions/
  MissionPlan.cs                    # Authored scene plan / stage definitions
  MissionFlowController.cs          # Scene-local objective sequencing and outcome requests
  MissionObjectiveCondition.cs      # Small reusable condition contract
  Conditions/
    ReachZoneCondition.cs
    InteractionCondition.cs
    TargetEliminatedCondition.cs
    GroupEliminatedCondition.cs
    EscortExtractionCondition.cs    # Only after follower behavior is validated
    DetectionConstraintCondition.cs
  MissionInteractable.cs            # Reusable player interaction adapter, if needed
  MissionComplication.cs            # One-shot authored event with explicit conditions
  MissionExtractionGate.cs          # Common extraction checks, if compatible
Assets/Editor/
  MissionDesignValidation.cs
  MissionDesignSetup.cs              # Non-destructive audit/setup utilities
```

This is a suggested structure, not a mandatory duplicate hierarchy. Prefer thin integrations with the existing components. Do not create a general-purpose visual scripting engine. Store immutable plan metadata separately from runtime progress; never mutate shared ScriptableObject assets during a play session. Use scene-local serialized bindings for scene objects. If plans use assets, reference scene entities by validated IDs rather than storing scene object references in project assets.

### 4.2 Objective contract

Each authored stage has a stable objective ID within its mission, concise player-facing briefing, required/optional flag, completion condition, prerequisite stage or state, and optional failure constraint. Reuse existing UnityEvents and `MissionObjective.TaskComplete()` where practical. The runtime must support an ordered sequence plus a small group of simultaneous objectives (ALL required; optional objectives do not gate success). Explicitly author alternate completion conditions only where intended. An objective can be inactive, active, satisfied, failed or superseded by an authorized plan change. Terminal stage satisfaction is necessary but not automatically sufficient when extraction is required.

- **Reach zone:** correct living player, correct scene/attempt, active stage, authored trigger or proximity. Reject incidental NPC/prop overlaps.
- **Retrieve item / interact:** single interaction from the existing player input/UI path, correct target, active objective, valid distance and unobstructed access where appropriate. Do not invent a full inventory system; a mission-scoped flag can represent recovered intelligence.
- **Disable fictional equipment:** reuse the interaction adapter, authored presentation and one-shot state change. No generalized combat or destructible-world overhaul.
- **Eliminate designated target:** use a confirmed unique actor death, not arbitrary tag-based kill counts; other deaths count only if the objective explicitly requires them.
- **Clear designated group:** track authored required actor identities; preserve existing guard gates and kill HUD where relevant.
- **Escort / extraction:** ensure the intended civilian and player reach the authored safe area, both remain valid and the objective is active. Use existing NPC follow behavior only after verification; handle blocked paths, pause, death and retry. Do not introduce a complex squad system.
- **Stealth constraint:** use a documented confirmed detection event, not suspicion, hearing or evidence discovery alone. Default detection creates pressure, not mission failure. A hard fail or optional clean-run condition must be explicitly authored and communicated before the relevant stage.

If a new interaction button is necessary, extend the existing HUD minimally: show one context-sensitive action only near a valid active interactable, honor safe area and customizable controls, prevent touches from driving camera/joystick, and disable on pause, takedown, death or terminal result. No permanent extra control clutter. Use the project's existing UI typography and style. Keep interaction available through both touch and editor pointer input.

### 4.3 Outcome and extraction rules

`MissionFlowController` requests success through the established `GameManager`/progression contract only when all currently required objectives and the authored extraction gate have passed. It requests failure through `FailMission`/`TryFailMission` for real authored failure conditions. Preserve the existing failure camera, retry, navigation and mutual-exclusion semantics. Extraction is disabled until prerequisites are met. For a level with no extraction, the actual final objective may authorize success. Do not force an extraction into every mission if that conflicts with existing design.

One terminal result per attempt. Failure, abandonment and replay must obey existing persistence/reward rules. Late trigger, duplicate callback, scene unload and objective-completion races must not grant extra progress. Reuse terminal cleanup on success and failure; no player input or AI state updates after terminal lock where the existing contract forbids them.

## 5. Authored mission complications (P0A/P0B)

Introduce a small authored event system, not a random mission generator. A complication is a one-shot state transition keyed to a specific mission stage or confirmed gameplay event. It must have explicit prerequisites, a deterministic trigger, defined effects, revised briefing text, valid fallback and completion route. Reset it on a new attempt. It cannot trigger during pause, after terminal state or from an unrelated scene.

| Complication | Intended game effect | Implementation constraint |
| --- | --- | --- |
| Intelligence relocation | Original objective is superseded by a reachable alternate item/location. | Clearly update the briefing and marker; never require both locations accidentally. |
| Target movement | A designated fictional NPC switches to an authored patrol destination. | Use existing state-machine-compatible route APIs; preserve valid NavMesh paths. |
| Equipment shutdown | A scripted change to light, sound or guard assignments changes the encounter. | No global render/audio settings mutation; do not disable essential pathing or interaction. |
| Evidence discovered | Existing incident notice and coordinated searches create pressure. | Reuse current incident system; do not broadcast arbitrary knowledge or teleport enemies. |
| Extraction reassignment | Original exit closes and a reachable alternate exit becomes active. | Validate alternate route before the trigger; update UI/minimap, disable old gate. |
| Additional civilian / objective | Introduce a clearly signalled secondary task. | Optional by default; required additions need a narrative justification and solvability tests. |

Implement only the complication types actually used by the approved pilots first. Avoid building six speculative systems before validating the first one. Prefer scripted scene changes using existing assets and authored routes rather than spawning unbounded guards, blocking every route or forcing combat. One principal complication per level is normally enough. A calm mission may deliberately have no scripted twist; existing guard discovery can provide systemic variation.

## 6. Campaign flavour matrix (P0B/P1)

The following is the proposed target design, not a description of current mission content. Use the stable IDs from the progression spec if implemented; do not create new IDs for scene variants. Verify all titles and objectives against the current handoff before authoring. Keep the 12-level sequence and preserve existing approved narrative wherever possible.

| ID / exact baseline scene | Primary flavour and win condition | Alternate approach / complication | Pacing |
| --- | --- | --- | --- |
| `LTA_001` `PAPER TRAIL PROTOCOL 1` | Intelligence retrieval. Introduce movement, awareness and interaction; recover the required item and reach the authored conclusion. | Avoid patrols or selectively distract/remove obstacles. No required full clearance unless narrative explicitly demands it. Keep the first run simple; no forced twist. | Low / onboarding |
| `LTA_002` `GENESIS OF BREATH` | Outdoor infiltration. Reach a designated restricted area or existing mission target. | Exposed central route vs covered perimeter route; discovery may initiate existing search. | Low–medium |
| `LTA_003` `WINDPIPE SURREAL` | Distraction and evasion. Reach the existing target via a patrol-controlled area. | Stone distraction vs timing a natural patrol gap. Avoid a forced consumable use that can soft-lock the player. | Medium |
| `LTA_004` `LARYNX LABYRINTH` | Close-quarters stealth. Complete the existing objective through compact interior spaces. | Alternate corridors, selective takedowns and body concealment; discovered bodies create search pressure. | Medium |
| `LTA_005` `MEMO MELTDOWN` | Evidence retrieval under pressure. Obtain the designated evidence and complete the existing conclusion. | Authored relocation only if the layout supports two reachable destinations; use briefing handoff. No hardcoded end of campaign. | High |
| `LTA_006` `SINUS SECRETS` | Civilian rescue/escort where narrative supports it. Reach the civilian and bring them to safety. | Choose between safer longer passage and shorter exposed route. If follower mechanics cannot safely support this, implement a locate-and-secure variant and report escort as pending. | Recovery / medium |
| `LTA_007` `Voicebox Vale` | Communications sabotage. Interact with designated fictional equipment and leave/reach final objective. | One authored equipment-state change or patrol reassignment; non-elimination route remains possible where compatible. Explicitly audit this mixed-case scene: the uppercase HUD rollout excluded it. | Medium |
| `LTA_008` `VOCAL CORD VORTEX` | Designated operative elimination. Confirm the required target rather than every enemy. | Target route change using existing NPC state transitions; other guards optional. | High |
| `LTA_009` `SILENT WHIRLWIND` | Stealth-focused infiltration. Reach objective; reward clean performance if approved. | Avoidance and distraction both viable; hard undetected requirement only if clearly briefed and approved. | Recovery / medium |
| `LTA_010` `ARCANE BREEZE` | Compromised operation. Reach initial objective and respond to an authored change in exit. | Alternate extraction gate, clear revised briefing and two valid escape routes where feasible. | High |
| `LTA_011` `KEYBOARD KAMIKAZE 1` | Multi-zone clearance and extraction. Preserve validated campus, seven required guards and helipad extraction. | Courtyard, west garden and east cargo-yard choices; use existing evidence and guard response. Do not arbitrarily remove the clearance identity or rebuild the campus. | Medium–high |
| `LTA_012` `ALVEOLI ABYSS` | Capstone multi-stage operation combining previously taught verbs. | Two or more viable approaches; one meaningful complication; final conclusion handled by the campaign catalog. | High / finale |

**Variety target:** among the 12 missions, provide several non-clearance primary objectives; avoid consecutive levels with identical win conditions and route decisions wherever the narrative allows. Include deliberate low-tension recovery levels. Do not make every mission require perfect stealth. Preserve a small number of authored clearance missions as contrast. Document the final actual matrix and explain changes from this proposal.

## 7. Level-authoring standards (P0B/P1)

Use the documented `KEYBOARD KAMIKAZE 1` signals campus as a reference for local patrol routes, bounded playable space, readable environmental landmarks, alternate approaches, collision, real joystick navigation and extraction. Its committed report records 67 native checks and 44 navigation paths; this is existing evidence, not a new test run. Do not copy its geometry into every level.

Every revised mission should have a recognizable spatial identity, a readable goal and a minimum of two meaningful tactical approaches where the layout permits. Distinct approaches may share some geography but must differ in timing, exposure or use of player verbs. Do not count two adjacent doors into the same impossible corridor as meaningful variety. Onboarding or deliberately constrained narrative sequences may have one route; record the rationale.

Author using existing licensed project asset packs, not new downloads by default. Reuse Nigerian-inspired visual context (regional architecture, tropical landscapes, fictional administrative buildings and facilities) where supported by the narrative. Keep all missions fictional and avoid unsupported real-world claims. Use briefing text, existing signage and environmental details rather than expensive new cutscenes or voice-over dependencies.

### Per-scene checklist

- Start position, camera, joystick, HUD and first briefing are valid and immediately understandable. Retain legacy intro timelines unless an approved change is necessary.
- Objective markers and landmarks are readable with actual camera angles. Reuse minimap assets and objective presentation; do not add a permanent competing overlay.
- Guard patrols are local and intentional; all active guards and required player/escort paths are on the baked NavMesh. No guard walks through walls or impossible gaps.
- Cover provides actual occlusion; visual collision matches geometry; doors, boundaries, triggers and extraction routes are correctly authored. Keep decorative geometry out of walkable space.
- Check that all primary routes remain solvable after every complication, discovery state and allowed takedown/distraction use. Never require a particular purchased character or move to finish a level.
- Use existing body hiding spots and pickup economy only where meaningful; do not create excessive health/currency farming or change reward values.
- Verify actual scene save/reopen and all serialized references. Preserve `.meta` GUIDs, custom scenes and unrelated assets; do not reimport or mass-reserialize the entire project.
- Refresh mission snapshots with the existing capture tool only for changed geometry. Preserve exact scene-key lookup and mobile texture settings.

## 8. Pacing, difficulty and onboarding

Increase difficulty through observation and decisions, not just enemy count. Tune scene-local patrol spacing, cover, existing perception/search settings and route exposure with serialized values. Do not globally alter NPC sensitivity or introduce invisible difficulty scaling. Keep the existing guard state machine and its knowledge boundaries intact.

Teach concepts in context: movement and camera in Level 1; outdoor visibility and route choice in Level 2; distraction in Level 3; concealment in Level 4. Later levels combine learned mechanics. Tutorials should be short contextual hints using existing objective/UI styles, never mandatory popups during an active chase. Respect pause and reduced motion. If a mechanic is unavailable in a particular scene, do not instruct the player to use it. The target duration and quantitative difficulty are tuning decisions to be set after observed playtests; do not hardcode speculative timings as acceptance thresholds.

## 9. Operational feedback and replay (P2)

Use the progression spec's actual attempt result/statistics contract. Do not create an additional score ledger or grant XP from mission scripts. Record confirmed unique eliminations, confirmed detection episodes, confirmed body discovery incidents, active gameplay time and optional objective results where those signals are available. Separate suspicion, detection and discovery. Count episodes once rather than every perception callback or frame. An unmeasured stat is unknown, not zero.

Potential player-facing distinctions: **Ghost** (measured no detection and no eliminations), **Predator** (measured selective elimination), **Professional** (measured objective-focused performance), **Survivor** (successful recovery from pressure). These are design proposals, not final mutually exclusive formulas. Do not assign grades, thresholds, rank order, payout values or bonuses without explicit balancing approval. Make labels mission-aware: a mandatory elimination mission cannot require zero eliminations for its best result. A failed replay must not remove earlier records. When ratings are approved, add them unobtrusively to the existing Mission Complete UI; do not replace the established design or add an overloaded bottom panel to Mission Select. No rating or XP threshold may gate normal campaign progress.

## 10. Performance and implementation hygiene

Use the existing Unity/URP configuration, scene lifecycle and pooling conventions. Event-driven stage/incident updates are preferred to repeated per-frame scene-wide searches or allocations. Register/unregister listeners on appropriate lifecycle callbacks. Never retain destroyed objects across retries. Keep any trigger polling scoped and necessary. Reuse existing camera and UI resources; do not add persistent RenderTextures or new cameras without a demonstrated need. Verify frame timing and memory using physical devices and report conditions, quality settings and device models. Editor checks are not mobile performance proof.

Implement setup utilities with dry-run/audit first, explicit scene selection, idempotent re-run behavior and no destructive overwrite of hand-authored objects. Do not automatically edit disabled scenes or vendor scenes. Use version control to preserve original work; do not run destructive Git commands, commit/push or overwrite user changes without authorization. Report every changed scene, prefab, runtime script, editor tool and test file.

## 11. Acceptance tests

Record each test as PASS, FAIL, BLOCKED or NOT RUN with evidence. Run actual Unity native Edit/Play-mode checks plus manual playthroughs where input/visual experience cannot be proven automatically. Tests should use isolated profiles or controlled fixtures, not the user's saved campaign or live wallet. Do not count structural validation as a full playthrough.

| ID | Test | Expected result |
| --- | --- | --- |
| MD-01 | Audit all enabled missions | Exactly one verified plan per enabled release mission; no chapter layer or accidental variant registration. |
| MD-02 | Fresh mission attempt | Correct first objective, player and controls initialized; no premature success. |
| MD-03 | Out-of-order trigger | Inactive objective cannot complete or grant progress. |
| MD-04 | Duplicate interaction / callback | Objective and complication fire once. |
| MD-05 | Retrieval without full clearance | Success possible with surviving unrelated guards when clearance is not required. |
| MD-06 | Target objective | Unrelated guard death cannot satisfy designated target requirement. |
| MD-07 | Clearance objective | All actual required guards must be confirmed eliminated; duplicate deaths do not count twice. |
| MD-08 | Early extraction | Exit cannot complete while required objectives remain unsatisfied. |
| MD-09 | Valid extraction | Correct living player reaches active gate; one success is committed. |
| MD-10 | Optional objective skipped | Primary success remains available. |
| MD-11 | Complication trigger | Old objective is correctly superseded; revised objective and marker are shown once. |
| MD-12 | Alternate extraction | Old gate stays inactive; new gate remains reachable and correctly gated. |
| MD-13 | Route reassignment | NPC remains on valid NavMesh and respects existing perception/search state. |
| MD-14 | Ordinary suspicion/hearing | Does not count as confirmed detection or cause unapproved failure. |
| MD-15 | Existing body discovery | Existing evidence and search feedback remains functional. |
| MD-16 | Authored clean-run constraint | Only the explicitly communicated confirmed event triggers the authored penalty/failure. |
| MD-17 | Escort (if implemented) | Correct NPC follows, handles navigation obstruction and reaches safety; neither dead/absent NPC nor wrong actor grants success. |
| MD-18 | Pause during stage/complication | No unintended progression, movement or stale touch action; resume restores the expected stage. |
| MD-19 | Death / victory race | Exactly one terminal outcome; failure cannot unlock the next mission. |
| MD-20 | Retry after complication | Fresh attempt, original objective, original authored scene state and no stale listeners. |
| MD-21 | Return to menu mid-mission | Abandonment does not grant completion or duplicate rewards. |
| MD-22 | Two valid approaches | Pilot can be completed using two materially distinct choices where specified. |
| MD-23 | Navigation after complication | Every required stage/extraction remains reachable; no one-way soft lock. |
| MD-24 | Scene save/reopen | All authored references, guards, NavMesh and objectives survive. |
| MD-25 | HUD and input regression | Joystick, camera, radial wheel, stone, pause, controls layout and safe area still function. |
| MD-26 | Mixed-case Voicebox Vale | Actual HUD, objective, input and success/failure routes explicitly validated. |
| MD-27 | Keyboard campus regression | Existing seven-guard and helipad sequence, route checks and completion still pass. |
| MD-28 | Campaign navigation | Completing/replaying revised missions preserves stable IDs, unlocks and Continue behavior. |
| MD-29 | Final mission | Final success routes to campaign completion without invalid scene loads. |
| MD-30 | Statistics / ratings (if implemented) | Genuine measurements, unknown state handled, no invented reward amounts or duplicated XP. |
| MD-31 | Mobile build and play | Real touch input and notch handling verified; profile frame timing, memory and thermal behavior. |
| MD-32 | Full campaign regression | All 12 enabled missions playable from fresh start to final result; no blocker or false completion. |

For MD-22, document each actual route/approach and observed outcome; for MD-31/32, if devices or full playthrough are unavailable, mark those tests NOT RUN or BLOCKED. Do not report release readiness without these gates.

## 12. Required deliverables

```text
Docs/
  MissionDesign_Implementation.md       # This directive
  MissionDesign_Audit.md                 # Before-change survey, narrative and scene constraints
  MissionDesign.md                       # Actual runtime architecture and authoring guide
  MissionDesign_MissionMatrix.md         # Final authored goals, alternatives, complications, pacing
  MissionDesign-validation.txt           # Test IDs, evidence, environment, failures / limitations
```

Supply actual integrated runtime code, editor utilities/tests, authored pilot scenes and subsequent verified campaign scene updates. Provide a concise guide explaining how a designer authors an objective, a complication and extraction, then validates a mission without writing bespoke progression code. Update the README documentation index. Document any changed UnityEvents and backward-compatibility wrappers. Include before/after captures for materially changed levels and links/paths to logs. Use real test outputs, never fabricated PASS counts.

## 13. Execution directive for Codex

1. Read this document and the progression implementation specification completely. Inspect the latest branch and verify dependencies. Record the baseline survey before modifying scenes.
2. Build or adapt the smallest reusable mission objective/complication framework required for the three pilots. Preserve existing gameplay and terminal routes. Test it with actual scene components.
3. Implement Paper Trail Protocol 1 as the retrieval/onboarding pilot, Voicebox Vale as the fictional equipment/complication pilot where compatible with the handoff, and Keyboard Kamikaze 1 as the existing clearance/extraction regression benchmark. Do not rebuild Keyboard Campus merely to demonstrate the framework.
4. Run the P0A/P0B acceptance checks, inspect the actual gameplay experience and document discrepancies. Fix blockers before bulk changes. If a pilot's role is incompatible with established narrative or cannot be supported without excessive new mechanics, record the issue and implement only compatible approved changes.
5. Author the remaining levels using the final compatible flavour matrix and per-level checklist. Run each level's tests after each edit. Do not claim the 12-level rollout is complete if only the pilots are integrated.
6. Integrate measured performance data through the existing progression/result contract when available. Keep unapproved ratings and reward policy separate. Do not modify live PlayFab data or grant test rewards to real accounts.
7. Run the final regression suite and document completed work, files changed, exact Unity version, test results, remaining blockers and unverified release gates. Leave the project in a compiling, reproducible state or report any compile blockers precisely.

**Definition of done:** Mission variety exists in the actual playable Unity scenes, not only in Markdown, standalone C# classes or sample scenes. The player can encounter distinct mission goals, make meaningful approach decisions, respond to authored changes and complete the campaign through the existing progression system. The project retains its established identity and no unapproved feature expansion or narrative rewrite is introduced.
