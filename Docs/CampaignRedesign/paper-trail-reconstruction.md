# PAPER TRAIL PROTOCOL 1 — complete architectural reconstruction

This reconstruction supersedes the previous layout-preserving implementation. Working branch: `codex/cold-state-campaign-redesign`; reconstruction base: `b7bd3e5638d73fab22361f61006c80a6873bffb4`. Original mission: `b4a0362b738a1068c769016ed59b0b4fa6514eb0`. Scene identity: `Assets/Scenes/PAPER TRAIL PROTOCOL 1.unity`, GUID `2568688846f0e47fc9c9e8776e5aad33`, mission `LTA_001`.

## Recovery

The original scene is preserved at the original commit and in `Evidence/paper-trail-reconstruction/original.unity.gz`. The earlier redesign is independently preserved at the reconstruction base and `previous-redesign.unity.gz`. Decompress a backup outside Assets for inspection; restore through Git when deliberately replacing the working scene. No duplicate scene GUID is imported. User Editor settings are excluded from changes.

## Asset inventory — stage 1

`Evidence/paper-trail-reconstruction/asset-inventory.json` recursively indexes 7,952 reusable model, prefab, material, animation, controller and scene assets across the entire Assets tree, with per-folder file-type counts. All seven requested directories exist. LowPolyOfficeInterior supplies 523 prefabs, PolygonMilitary 1,532, PolygonBattleRoyale 363 and Lowpoly Style 315. ArtStore3D is character content; it is inventoried but unsuitable for facility architecture. Native Unity prefab dimensions, materials and collider availability are recorded separately before authoring.

## Independent floor plan — stage 2

New facility coordinates are independent of the old office. A purpose-built administrative intelligence registry spans x=0–80, z=0–104, with an arrival forecourt to the south and an extraction loading bay to the east. Human standing height is approximately 3 game units; door openings are 5–6 units, public circulation 12 units and service circulation 10 units. The building is represented as a roofless cutaway for the existing elevated gameplay camera. Walls remain physical, opaque sightline blockers.

Functional sequence: exterior arrival → reception → security → public spine → archive. A separate office route branches north through administration and the director’s suite; a longer east service route traverses dispatch, storage and maintenance, with D-17 correspondence. The archive has separated shelving aisles, a separated intake room, an evidence desk and two exits. Extraction is a loading bay, accessible from the service circulation after intelligence retrieval, rather than the insertion point.

Primary route is short but crosses security and central patrol sightlines. The office route trades turns and observation for cover. The service route supplies optional correspondence, storage concealment and a separate archive entrance. Director’s routing index is a required clue before the classified file; it establishes that a cleared building is still processing transfers. No elimination objective exists. First-clear target is 6–8 minutes, including observation and exploration, excluding cinematics; measurement must be reported separately.

## Construction gates

1. Inventory and original recovery captured.
2. Floor plan documented before construction.
3. Fresh architectural blockout constructed after removing the original environmental roots.
4. Independent public, office and service routes established.
5. Blockout validated before dressing: complete navigation and standing capsule clearance on all three routes; all sampled camera sightlines clear. Route sample lengths: public 151.1, offices 88.7, service 179.5 game units.
6. Validated blockout replaced with native modular wall, floor and door-frame assets.
7. Offices, checkpoint, dispatch, maintenance, archive stacks, reception and loading bay furnished with contextual assets.
8. Clearance log, active archive transfer, director routing index, D-17 dispatch hold and Genesis last-contact records implemented.
9. Eight existing AI actors independently repositioned with 32 new patrol stops. Prefab overrides recorded and validated after scene reload.
10. Required director index → classified file → loading-bay extraction. Optional D-17 correspondence and service route mastery.
11. Scene-local predawn fill and warm/cool task lighting authored. No global render-pipeline change.
12. New scene-owned NavMesh baked. Paths to all stages, extraction, guards, patrol stops and seven concealment approaches validated. Both existing concealment validators passed on this scene only.
13. New 30-second opening and 10-second closing, with five and three shots respectively, authored around the reconstructed facility.
14. 127 native Editor checks, 110 runtime checks and the existing progression logic suite passed. Human first-clear timing, uninterrupted artistic review and physical mobile QA remain outstanding.

## Preservation

Existing player, AI, takedowns, body hiding, selection, managers, mission presentation, stable IDs, save/reward/backend authority and input/camera architecture remain authoritative. Scene dependencies are rebound to new physical positions. No other mission scene, production service, package, global navigation setting or Solana reference may change.


## Cinematic direction and dialogue

The opening and closing use newly authored `RebuiltOpening.playable` and `RebuiltClosing.playable`, with bound Cinemachine, humanoid animation and timed subtitle tracks. They do not reuse the previous opening asset or shot transforms.

| Opening time | Shot and action | Dialogue |
| --- | --- | --- |
| 0–6 s | Registry exterior and arrival reveal | Commander: The building was cleared two hours ago. |
| 6–12 s | Ahmed approaches and pushes the entry leaf | Ahmed: The front entrance is still unlocked. |
| 12–18 s | Seated registry clerk still processes transfers | Ahmed: Then somebody forgot to tell them. |
| 18–24 s | Ahmed reacts inside reception | Commander: Find the director's routing index. Then the classified file. |
| 24–30 s | Blend toward the actual reception insertion | Route briefing: public offices or east service corridor; observe before moving. |

The closing comprises document inspection (0–3.5 s), Ahmed's reaction (3.5–7 s), and loading-bay departure framing (7–10 s). Ahmed: “He was still reporting after the clearance order.” Commander: “Recover his report. Bring it in.” Ahmed: “His last signal came from Genesis.”

Compatible project humanoid locomotion, turns and idle clips drive Ahmed, with existing typing and head-nod motion where appropriate. The installed door-opening retarget did not produce a suitable pose; entry contact uses verified motion plus a scene-local arm reach and animated hinge. The recovered folder follows Ahmed's hand during inspection. Rendered boot geometry was calibrated in the Editor every quarter second; runtime does not bake character meshes. The clerk remains seated after handoff and the door remains open. There are no recorded voices or external audio downloads.

## Runtime integration and preservation

`MissionClosingSequence` is an optional local presentation gate on `MissionFlowController`; GameManager remains the only completion/save/reward authority. Early extraction fails, and closing must end or be skipped before success is committed. Intro and closing freeze guard navigation/perception, protect the player from damage and gate gameplay input. Failure cancels either presentation without success. Existing pause resumes after the presentation. Mastery and attempt timing exclude both sequences. No new reward schema, backend operation, package or character-selection flow was introduced.

Mastery records ghost, no eliminations, D-17 correspondence, east service route and under-eight-minute status through the existing receipt. Optional evidence never gates required progress. Replay keeps existing progression and reward deduplication.

## Executed validation and evidence

- `edit-validation.txt`: **127 passed** native Unity checks, including final navigation, architectural occlusion, seven concealment containers, actual scene bindings and sampled boot grounding.
- `runtime-validation.txt`: **110 passed** checks, including natural intro/closing playback, repeated Skip, failure during both sequences, actual Retry loadout handoff, required and optional interaction paths, pause, replay, persisted progression, receipt deduplication, real guard patrol movement, paired body pickup, physical hiding and removal. No game-script errors occurred in the exercised flows.
- `progression-logic.txt`: existing campaign persistence/authority logic suite passed. The run used a temporary isolated validation profile; no live XP was granted and no real save was reset.
- Runtime automation uses warps and suspended guard perception for objective/containment scenarios; the patrol movement observation runs with real AI. It is not an uninterrupted human stealth clear or a full artistic sign-off.
- Desktop Editor intro: 276 frames, median 100.04ms, Unity allocated 714MiB. Intel(R) Core(TM) i5-8257U CPU @ 1.40GHz / Intel(R) Iris(TM) Plus Graphics 645. Includes screenshot/editor overhead; no mobile result. This is not a mobile or sustained gameplay benchmark.
- `before-after.html` compares native overhead screenshots with the same 1600×1000 resolution, 90° camera rotation, orthographic size 78 and height 130, centered on each respective facility. `floor-plan.svg` shows route intent; `blockout-overhead.png` and `blockout-validation.txt` establish the pre-dressing gate.
- `playback-opening-1.png` through `playback-opening-5.png` and `playback-closing-1.png` through `playback-closing-3.png` are actual runtime captures. `gameplay-reception.png`, `gameplay-director-index.png`, `gameplay-archive-file.png`, `memo-wide.png`, `memo-tablet.png`, and both debrief captures document the gameplay/UI states.

All evidence paths above are under `Docs/CampaignRedesign/Evidence/paper-trail-reconstruction/`. The old `paper-trail-protocol-1.md` and its evidence describe the superseded implementation and do not certify the reconstructed scene.

## Mobile HUD cinematic handoff correction

The saved scene still used legacy tutorial gating: TopContainer, BottomContainer (joystick/actions) and the zoom button were inactive, while TutorialManager remained enabled. These containers are now authored active and the obsolete tutorial is disabled for this mission's Timeline briefing. The existing cinematic Canvas hide/restore and player movement preference remain authoritative. The scene change consists of four serialized toggles; geometry and the baked NavMesh are unchanged.

Twenty added runtime checks verify rendered joystick artwork, on-screen bounds, actionable zoom/stone buttons, unobstructed touch raycasts and actual joystick-driven player movement after both natural opening completion and Skip. Native Editor checks also cover authored HUD state and independent legacy menu canvases. The automated runner now advances when Unity is in the background and restores that setting afterward.

Screenshots: [natural opening end](Evidence/paper-trail-reconstruction/mobile-hud-natural-intro-end.png) and [skipped opening](Evidence/paper-trail-reconstruction/mobile-hud-skipped-intro.png). These are Editor touch-event simulations; physical-device validation remains outstanding.

## Guard detection correction

A native runtime reproduction failed with an exposed player five units in front of a guard. The guard root was at y=0.03 and the player root settled to y=-0.10; the root-to-root sight ray crossed Floor2_01 and incorrectly reported cover. The failure is preserved in `detection-before-fix.txt`, with scene/layer diagnostics in `detection-diagnosis.txt`.

FieldOfView now supports a world-space sight height, set to 2.2 units for all eight Paper Trail guards. Detection checks from that height toward the same height above the player root. The visible ground cone samples obstacles at the same height, keeping its outline consistent with detection. Solid walls and props remain obstacles; trigger volumes do not block vision. The default offset remains zero for existing scene setups. Running sight coroutines now respect the component's disabled state, including cinematic suspension.

The native runtime suite tests both natural opening completion and Skip: all sensors resume; a player behind the guard or across the reception/security wall remains unseen; an exposed player is detected by the actual periodic field-of-view scan, enters alert, then progresses to shooting/pursuit. `enemy-detection-skip.png` and `enemy-detection-natural.png` capture the response. Geometry and the baked NavMesh were not modified.

## Outstanding review and known limits

The **6–8 minute first-playthrough target has not been measured**. A human should play both the office and service approaches, tune patrol waits/exposure against that target, inspect continuous animation and hand contact, and review the cutaway architecture at gameplay camera angles. Physical mobile touch, performance, memory and a signed build remain untested. Existing project warnings about duplicate Newtonsoft assemblies, deprecated APIs and stale Visual Scripting type caches remain outside this scene work.

No dedicated installed surveillance-camera prefab was resolved in the inventory; security uses the actual military metal detector, guard checkpoint and office equipment. No asset purchase or download was required. Decorative exterior groundwork has no collider source and creates no walkable NavMesh bypass.

## Direct testing and authoring

Stay on `codex/cold-state-campaign-redesign`, open `Assets/Scenes/PAPER TRAIL PROTOCOL 1.unity` and press Play. The mission opens at the rebuilt registry. Read the director's routing index, recover the Genesis file, then extract through the east loading bay. D-17 correspondence is in maintenance. Space or the visible Skip control skips either cinematic.

The explicit Editor authoring tool consumes `Library/PaperTrailReconstruction.request` only on this branch. Stages are `inventory`, `blockout`, `validate-blockout`, `dress`, `refine`, `polish`, `cinematics`, `validate`, `playtest`, `repair-hud`, `inspect-detection`, `repair-detection`. Construction stages have guards against replacing already authored work; these are development tools, not required to play the committed scene. `playtest.result` and the validation reports determine asynchronous test success; a request acknowledgement alone does not.

Only PAPER TRAIL PROTOCOL 1 was reconstructed. Other mission scenes, global navigation settings, backend/economy code, package versions, and Solana remain unchanged. Commit SHA is reported in the completion message after committing.


## Final visual polish — 17 December 2026

Completed on the existing registry layout. Applied scene-local variants of the installed office atlas for sage wall paint, warm stone and slate floor finishes; added dark protective skirting and brass wall trim. Replaced twelve oversized room floor labels with compact wall signs and eight door plaques. Existing office assets supply desk lamps, phones, coffee, paperwork, clocks and a printer; a pushed-back meeting chair, dropped transfer papers and an unsent D-17 bundle suggest interrupted work.

Night lighting combines cooler directional shadow fill with warm desk pools and cooler archive/service illumination. Additional local lights cast no real-time shadows. Two utility lights use the existing LightFlickerEffect script with mild Perlin intensity variation. Physical mobile performance remains unmeasured.

The first opening shot now establishes the facade from ground level. Character camera offsets are tighter. Existing phone, head-nod and listening clips replace the last extended idle, with short motion easing and shorter dialogue. The existing scene-local acting component adds restrained neck/head observation during Ahmed's reaction; no new acting system was introduced.

The authored pass initially failed because Transform.Find interpreted slashes in an object name as hierarchy separators. The authoring lookup is corrected and repeat material creation reuses the three scene-local assets. The final scene was saved in Unity. All 844 serialized BoxCollider blocks, the player capsule, serialized NavMeshAgent blocks and native baked NavMesh bytes match the pre-polish scene. No floor plan, objective, patrol or collision change was made.

Representative captures: `polish-exterior.png`, `polish-reception.png`, `polish-offices.png`, `polish-archive.png`, plus the regenerated runtime opening, gameplay and closing captures. Static Editor captures may show pre-Start guard FOV mesh artifacts; runtime captures show initialized sensors.

Final polish validation: 127 native Editor checks passed. Natural and skipped opening playback, perception suspension/restoration, wall occlusion and actual exposed-player detection/combat passed. Full mission regression was stopped at the timebox; the earlier 110-check result predates this pass. Physical-device performance, full extraction replay and continuous artistic review remain unfinished.
