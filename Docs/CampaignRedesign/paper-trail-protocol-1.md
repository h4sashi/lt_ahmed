> Historical record: this layout-preserving implementation is superseded by [the complete architectural reconstruction](paper-trail-reconstruction.md). Its screenshots and test totals describe the earlier scene.

# PAPER TRAIL PROTOCOL 1 — Cold State redesign

Execution date: 15 December 2026. Branch: `codex/cold-state-campaign-redesign`.
Base: `b4a0362b738a1068c769016ed59b0b4fa6514eb0` (Solana, Body hide level placement).
The branch was first created at the master's reference `a197c8d1538a494a5260782adc00194f3ace744b`, then fast-forwarded to the newly committed local baseline before implementation. Existing user work was retained. Worktree: `/private/tmp/lt-ahmed-cold-state`.

Scene: `Assets/Scenes/PAPER TRAIL PROTOCOL 1.unity`.
Unchanged GUID: `2568688846f0e47fc9c9e8776e5aad33`. Stable identity: `LTA_001`, campaign order 1.
Commit: reported in the completion message after committing this record.

## Scope and baseline

The actual catalog has twelve stable mission identities, with `LTA_011` (KEYBOARD KAMIKAZE 1) unavailable. Build Settings additionally enable KEYBOARD KAMIKAZE and PERFORMANCE REVIEW PANIC outside that catalog. The master's proposed 21-mission roster is not the current release catalog. No ordering, identity or build enablement was changed. The only catalog edit is LTA_001's description.

Baseline: eight guards, a required `clear-island` elimination stage, optional field notes, extraction at the far end of the office, seven physical body concealers, one office NavMeshSurface, and a legacy subtitle/camera-trigger briefing. Existing furniture is authored at approximately three times its prefab scale; gameplay bodies use the established 2.97-unit standing height. The inherited insertion is in a tiled side room. Baseline screenshots and a complete hierarchy, render bounds, prefab/animation inventory and catalog audit are in `Evidence/paper-trail-protocol-1/`.

## Implemented world and objective graph

Reception → main office floor **or** archive service route → restricted Records → return to reception extraction.

- Converted both recreation rooms to archive storage by disabling their table-tennis, arcade and decorative flag props. Existing office walls, doors and main circulation are retained.
- Staged reception counter, Records desk, shelf lanes, storage cartons, dossier props and repeated amber/ink wayfinding. No downloaded assets.
- Moved insertion into the reception floor; replaced the oversized legacy extraction graphic with a small amber perimeter.
- Retained all eight guards, their AI and patrol assignments, and all seven physical concealers. Removed the retired elimination counter from this mission HUD.
- Required: `classified-file` (Interact) → extraction gate → existing `GameManager.CompleteAuthoredMission` → existing campaign receipt and reward authority.
- Optional, independently active: `d17-memo` (Interact) and `service-route` (Reach). Neither can prevent extraction. Legacy score callbacks cannot complete managed objectives.
- File readout: **CLASSIFIED / GENESIS — Operative missing. Last contact: Genesis station. Ahmed: He was still reporting after the clearance order.** This mandatory handoff remains available without the memo.
- Memo: **D-17 / INTERNAL MEMO — Transfer the archive before the inspection. Retain the original clearance stamp. — Records Office.**

Mastery records ghost, no eliminations, D-17 memo, service route and under-eight-minute results in the existing persisted attempt debrief, together with actual detection, elimination and gameplay-time metrics. No economy schema, XP amount, reward endpoint or server settings changed. Existing first-win/replay reward deduplication remains authoritative; mastery adds no payouts.

## Opening and animation

28-second `PaperTrailOpening.playable`; five bound Cinemachine shots, two humanoid animation tracks and one subtitle track. Explicit actor staging pins world positions after Timeline evaluation. No recorded voice acting. Subtitle clips reserve empty voice-slot metadata; recorded-dialogue playback remains future work. Existing audio is retained.

| Seconds | Shot | Action / subtitle |
| --- | --- | --- |
| 0–6 | Facility arrival, wide | Administrative archive / recover the classified file. |
| 6–12 | Ahmed, medium | Ahmed walks to cover at 8–10s. Commander: “The building was cleared two hours ago.” |
| 12–18 | Occupied reception desk, insert | Records officer typing. Ahmed: “Then somebody forgot to tell them.” |
| 18–23 | Ahmed reaction | Commander: “Records room. Bring me that file.” |
| 23–28 | Cover and gameplay handoff | Crouch; main floor or service corridor. |

Ahmed uses the existing catalog model; the staged officer uses an existing humanoid enemy visual without gameplay AI or any new affiliation. Ahmed uses the project’s established H2H_Stealth_Idle, H2H_Stealth_WalkForward_rm and H2H_Stealth_TurnLeft90 clips through Timeline. The officer uses the existing humanoid Typing clip. The imported Mixamo walk/listening/reaction clips were replaced after visual inspection found incompatible poses on Ahmed’s replacement rig; built-in foot IK is disabled for his staging track. The short translation to cover uses procedural staging at 8–10 seconds with foot-height alignment. Explicit world staging avoids Timeline root-offset resets; this substitutes for a separate transform animation track. Ahmed’s boot geometry is sampled in the Editor every 0.25 seconds to author a sole-correction curve. Runtime staging does not bake meshes. Five rendered-mesh pose samples verify floor alignment. No package upgrade or animation-import changes were made. Gait speed, foot sliding, composition and the officer’s hands still require human artistic review. There is no closing cinematic; the recovered-file readout and debrief carry the handoff.

The optional scene controller pauses player input, guard perception/navigation and gameplay timing, protects player damage and hides HUD during the intro. It reuses the existing reversible silhouette suppression helper; staged visual actors use the ordinary render layer. Natural end, Skip and failure share an idempotent release path. Space and the landscape-safe Skip button skip the opening. Existing gameplay pause/failure/result controls resume after handoff. The opening temporarily suspends the gameplay pause controller to prevent competing camera ownership.

## Asset and code paths

- `Assets/CampaignRedesign/PaperTrailProtocol1/`: Timeline, officer humanoid root mask, local material palette and separately baked target navigation (`ArchiveNavigation-59094.asset`). Sole-correction curves and shot staging are serialized in the target scene.
- `Assets/LowPolyOfficeInterior/Prefabs/Int_Furniture/`: CornerDesk1_C1, Desk2_C1, Shelf4_C2 and WorkChair1_C1.
- `Assets/LowPolyOfficeInterior/Prefabs/Int_Props/`: MagazineFile_01 and Box_01. Box_01 is the verified reusable carton prefab; no prefab path was fabricated for the scene's StorageBox_C3 object family.
- `Assets/Animation/Cinematics/Typing.fbx`: existing officer motion.
- `Assets/StealthFinishers_Knife_and_Hand/Animations/H2H_Stealth/`: the established gameplay idle, walk and turn motions.
- New opt-in runtime components: MissionCinematicController, MissionSubtitleTrack/Clip, EnvironmentalIntel and MissionMasteryTracker. Existing MissionFlowController, MissionObjective, MissionInteractionPrompt and MissionExtractionGate remain the interaction system.
- Shared changes are opt-in references on GameManager, the cinematic input gate in MissionFlowController, damage protection in PlayerHealth and result metrics from an attached mastery tracker. Other scenes have null references and preserve their prior behavior.
- `Assets/Editor/ColdStatePaperTrail*.cs`: target-only native authoring, review and validation. The authoring entry point refuses to overwrite an already authored scene.

## Validation and timing

Native compilation and the target Editor/PlayMode checks are recorded in `Evidence/paper-trail-protocol-1/validation.txt`; progression logic checks are in `progression-logic.txt`. Final native run: **106 target checks PASS**, plus **58 existing progression logic checks PASS**. Native Unity compilation passed with existing project warnings. No game-script runtime errors occurred in the exercised flows.

| Coverage | Executed result |
| --- | --- |
| Required file, extraction, optional memo ignored/collected, service route | PASS through actual mission interaction/extraction APIs |
| Intro damage/input lock; failure during intro; natural end; repeated Skip | PASS; ownership restored once; all five shot times visited |
| Pause time/interaction protection, duplicate callbacks, terminal guards | PASS |
| New attempt/reset after reload, campaign save reload, replay, next unlock | PASS; Continue enables GENESIS OF BREATH; no duplicate receipt |
| Target NavMesh and patrol paths | Rebaked target data; complete routes to all stages, extraction, all original patrol waypoints and all seven body-removal approaches |
| Existing body-hiding and physical-concealer validators | PASS for this scene only; no campaign-mutating tool run |
| Rendered boot geometry at 3, 9, 15, 20 and 25 seconds | PASS; mesh minimum matches floor within 0.15 units |
| Landscape review captures | 1600×900 opening/debrief, 1950×900 intel, 1200×900 intel/debrief; rendered desktop previews, not device certification |
| Desktop profiling sample | 1501 opening frames; median delta 16.69 ms; 758 MiB allocated Unity memory on Intel i5-8257U / Iris Plus 645. Editor and screenshot overhead included; no gameplay/mobile benchmark claim |

The automated objective fixture pauses guard perception and warps between reachable interaction approaches. It verifies lifecycle and persistence, **not an actual ghost playthrough, player route balance or first-clear duration**. One fixture clear records seconds of active gameplay; this is not comparable with the 6–8 minute design target. A manual first clear has **not been measured**.

Human QA remains: full stealth clear and service-route balance, physical touch controls, continuous framing/foot sliding/hand contact, staged-officer continuity at handoff, device performance and signed mobile build. The opening temporarily suspends gameplay pause; pause during the opening is not supported. The officer is cinematic staging only, removed with the opening actor rig. Existing project warnings (deprecated APIs, duplicate Newtonsoft assembly and stale Visual Scripting node-cache messages) remain outside this mission change.

Final preview/evidence paths, relative to this record:

- `Evidence/paper-trail-protocol-1/playback-1.png` … `playback-5.png`: actual opening playback with subtitles and Skip.
- `Evidence/paper-trail-protocol-1/preview-01-Facility-arrival.png` … `preview-05-Blend-at-cover.png`: Editor shot frames; world HUD can appear in Editor-only captures.
- `Evidence/paper-trail-protocol-1/memo-wide.png`, `memo-tablet.png`, `debrief-no-memo.png`, `debrief-memo.png`.
- `Evidence/paper-trail-protocol-1/before-full-layout.png`, `after-layout.png`, `baseline-inventory.txt`, `baseline-components.json`, `body-hiding-validation.json`, `staging-grounding.txt`, `validation.txt`, `progression-logic.txt`.
- `Evidence/paper-trail-protocol-1/iterations/`: diagnostic records of corrected authoring/root-offset issues.

The final git scope check confirms that **no other mission scene changed**. Package versions, Build Settings, source animation imports, shared UI/font assets and backend/economy configuration are unchanged. Never infer a timed first-clear result from the automated warp fixture. Target human first clear: **6–8 minutes**. Cinematic target: **20–40 seconds**, authored **28 seconds**. Physical mobile profiling and human artistic/gameplay QA remain outstanding.

Commands (Unity 6000.2.6f2):

```sh
Unity -batchmode -projectPath /private/tmp/lt-ahmed-cold-state \
  -executeMethod ColdStatePaperTrailValidation.Run \
  -logFile /private/tmp/cold-state-validation.log
```

Validation uses a fresh campaign profile under `/private/tmp`, not the user's campaign save. No live backend, authenticated XP claim, deployment, push or merge was performed. Retry's existing loadout handoff is exercised and cancelled; the automated fixture reloads the same scene without deploying equipment.

Only PAPER TRAIL PROTOCOL 1 is redesigned. No other mission scene is authorized for modification. The next suggested mission is GENESIS OF BREATH; it is not executed in this task.


## Active-area readability — 21 December 2026

The explicitly requested cross-mission cue pass adds five scene-owned pulsing area bindings for active required/optional evidence, the service route and original exit. It preserves the mission graph, architecture, NavMesh and opening. Small overhead markers account for foreground architecture. See [area-readability.md](area-readability.md) for state lifecycle tests, scene integrity evidence and actual gameplay captures.
