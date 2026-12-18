> The owner rejected the artistic result of this pass. See [the subsequent local artistic acceptance correction](paper-trail-artistic-acceptance.md) and its native comparisons for the current scene. No visual approval is implied by the test totals below.

# PAPER TRAIL PROTOCOL 1 — production environment revamp

Working branch: `codex/cold-state-campaign-redesign`. Starting commit: `c3244e96120569fa45a09b70d041c55390c9e4f0`. Mission `LTA_001`; scene `Assets/Scenes/PAPER TRAIL PROTOCOL 1.unity`; original scene GUID `2568688846f0e47fc9c9e8776e5aad33`.

This implementation remains local and uncommitted for owner review. No push, merge or pull request is authorized or performed. The starting working tree was clean. Existing campaign, save, reward, player, combat and mission authority remain in place.

## Asset audit and mapping

A fresh native Unity AssetDatabase audit ran before construction: [verified paths, mesh bounds, materials and colliders](Evidence/paper-trail-production-revamp/asset-audit.md). The audit inspected 523 office prefabs, 1,532 Military prefabs, 363 BattleRoyale prefabs, 315 Lowpoly Style prefabs, two ArtStore3D character prefabs and 53 project prefabs. Those counts describe the inspected folders; the detailed audit records the exact candidate prefabs.

| Environment use | Verified source |
| --- | --- |
| Window frames and glazing | `Assets/LowPolyOfficeInterior/Prefabs/Ext_Windows/Window1_01.prefab` |
| Existing partitions | `Assets/LowPolyOfficeInterior/Prefabs/Ext_Walls/Wall1_01.prefab` |
| Existing floor and door modules | `Assets/LowPolyOfficeInterior/Prefabs/Ext_Floor/Floor1_01.prefab`, `Floor2_01.prefab`; `Assets/LowPolyOfficeInterior/Prefabs/Ext_Doors/DoorFrame_01.prefab` |
| Roof ventilation and interior wall equipment | `Assets/LowPolyOfficeInterior/Prefabs/Int_Props/AirConditioner_01.prefab` |
| Reception waiting seats | `Assets/LowPolyOfficeInterior/Prefabs/Int_Furniture/Sofa1_C1.prefab` |
| Director filing and office storage | `Assets/LowPolyOfficeInterior/Prefabs/Int_Furniture/Cabinet1_C1.prefab`, `Storage1_C1.prefab` |
| Working reception records | `Assets/LowPolyOfficeInterior/Prefabs/Int_Props/MemoBoard_01.prefab`, `MagazineFile_02.prefab`, `Doc_06.prefab` |
| Maintained forecourt landscaping | `Assets/LowPolyOfficeInterior/Prefabs/Int_Plants/Plant_02.prefab` |
| Existing archive stacks | `Assets/LowPolyOfficeInterior/Prefabs/Int_Furniture/BookCase1_C1.prefab`, `BookCase2_C1.prefab`; installed magazine-file props |
| Existing screening, service and dispatch | `Assets/PolygonMilitary/Prefabs/Props/Military/SM_Prop_Metal_Detector_01.prefab`, `SM_Prop_Locker_01.prefab`; `Assets/PolygonBattleRoyale/Prefabs/Props/SM_Prop_Generator_01.prefab`, `SM_Prop_Pallet_Loaded_01.prefab` |
| Existing exterior task fixtures | `Assets/PolygonMilitary/Prefabs/Environment/SM_Env_Road_Lights_01.prefab` |
| Simple original architectural geometry | Flat roof, ceiling, parapets, canopy, pilasters, sills, plaque backings and work-light housings use project-compatible opaque URP materials. The audited office roof modules are pitched; stretching them across the registry would create inappropriate proportions. |

No asset download, purchase, package upgrade or global material replacement was performed. New materials live under `Assets/CampaignRedesign/PaperTrailProtocol1/Production_*.mat`; shared source materials remain unchanged. Existing source animation imports are unchanged.

## Completed facility and interior identity

The existing ground plan is retained. A continuous roof covers the 80×104 registry; matching ceiling, upper perimeter closure, roof edges, parapets and ventilation complete the envelope. Pilasters, window bays, sills, entrance canopy, supported overhang, compact institutional title and fictional Registry IV seal give the forecourt a recognizable public entrance. Side elevations also receive consistent window bays. The east loading bay has a weather canopy, fascia, dock face, markings and industrial illumination. No playable upper floor was added.

Warm reception remains occupied after the opening: the existing typing actor now sits at the actual reception desk rather than the security desk. Waiting seats, memo board, wall equipment and active paperwork reinforce the clearance-order contradiction. Administration retains organized workstations and storage; the director has an organized filing run and a marked active Genesis transfer. Archive shelving uses a restrained oak finish, muted binder covers, aisle identifiers and focused records-station light. D-17 sits within the existing service/dispatch story and remains optional.

Simple matte terrazzo and slate finishes replace the distracting floor atlas grid. Muted sage walls and dark/brass trims retain Cold State's stylized institutional palette. Clearance records, original-transfer trays, restricted signage and the fictional seal supply narrative detail without changing objective authority.

## Two architectural presentations

`PaperTrailArchitecturalPresentation` is opt-in on this scene only. It subscribes to the existing opening/closing PlayableDirector `played` and `stopped` events. The opening Timeline emits a bound Signal at 24 seconds, revealing the gameplay cutaway before the elevated handoff shot. No per-frame roof polling or transparent roof shader is used.

- Cinematic: roof, ceiling and upper exterior renderers enabled; guard FOV/indicator renderers suppressed.
- Gameplay: those obstructive architecture renderers hidden; authored guard indicator states restored.
- Pause: presentation is stable because visibility changes only on director events/Signal.
- Natural end, Skip and interrupted presentation: director stop returns to cutaway.
- Retry/reload: subscriptions and authored indicator defaults are initialized from the new scene instance.

The component never switches a structural GameObject, collider, agent or NavMeshSurface. Its visibility array contains renderers only. Existing structural sightline blockers remain active. New cabinets and waiting seating have physical colliders; only the target NavMesh is rebaked. Public, office and service routes, eight guards, 32 waypoints, seven concealers, objective IDs and extraction order remain intact.

Reception seating and the typing actor were aligned to the same desk after reviewing actual runtime frames. Old signs crossing doorway openings were removed; compact plaques and memo boards were moved onto solid wall sections.

The existing `MissionCinematicWorldAction` receives a backwards-compatible clerk anchor/yaw instead of a hardcoded security position. Defaults preserve its previous behavior in scenes without the new authoring. No mission-flow, economy, backend or save-system redesign was introduced.

## Cinematic direction

Opening remains 30 seconds and five shots: completed facade; Ahmed at the entry leaf; occupied reception; Ahmed's reaction; elevated handoff with roof hidden at 24 seconds. The established clearance-order and contradiction dialogue remains. Opening and closing use the existing humanoid tracks, input/damage locks, guard suspension, Skip controls and subtitle infrastructure.

The reception shot frames the seated clerk and desk inside the roofed building. Close actor compositions stay below the ceiling. The last closing shot is reframed beneath the loading canopy rather than exposing it from an overhead camera. Closing remains approximately ten seconds and completion continues through GameManager's existing receipt authority.

## Evidence and validation

Evidence directory: [paper-trail-production-revamp](Evidence/paper-trail-production-revamp/).

Before/after exterior frames use the exact same camera position, rotation, resolution and field of view. Roof-visible and gameplay aerial frames use the same overhead camera. Native review cameras use the gameplay camera's culling mask to exclude minimap-only icons; environment review frames temporarily suppress staged Ahmed and FOV meshes, while runtime cinematic captures show actual actors and initialized sensors.

Final saved-scene native validation passed **142 Editor checks**, plus the existing **58 progression logic checks**. Final complete acceptance passed **143 runtime checks**, with **no game-script errors** in the exercised flows. The separate focused lifecycle and carry suites passed 6 and 10 checks respectively. Automated objective fixtures use warps and suspended perception in some scenarios. They cannot certify an uninterrupted stealth clear, human first-clear duration or physical mobile performance.

## Performance and limits

Before/after native scene counts and Unity allocated memory are recorded in `before-stats.json` and `after-stats.json`.

| Native scene statistic | Before | Final |
| --- | ---: | ---: |
| Renderers, including inactive/staged actors and UI | 1,672 | 1,856 |
| Active renderer flags in the enclosed Editor snapshot | 1,571 | 1,747 |
| Distinct referenced materials | 38 | 44 |
| Active lights | 21 | 29 |
| Realtime shadow lights | 1 | 1 |
| MeshFilter triangles, including non-visible meshes | 556,411 | 565,937 |
| Unity allocated memory in the current Editor session | 803.3 MiB | 950.8 MiB |

Geometry grows by approximately 1.7% in this count. Renderer count grows by approximately 11%. The memory samples include the Editor, asset imports, captured textures and caches; their difference is not an isolated runtime asset footprint. Redundant legacy light pools were disabled after visual review, reducing an intermediate 39 active lights to 29. These are scene counts rather than measured draw calls or mobile GPU cost.

 These are Editor scene statistics, not GPU timings or mobile measurements. New materials enable instancing. Architecture uses shared opaque materials, simple meshes and event-driven visibility; additional local lights have no realtime shadows. The existing single directional light remains the realtime shadow source. Physical-device rendering/memory performance remains unmeasured.

The concept is used for hierarchy, material language, warmth, routes and institutional composition. The result retains the installed stylized models and single-storey footprint; it does not attempt the illustration's photorealistic textures, decorative upper-floor scale or dense roof treatment. No new vehicle is added in the constrained playable loading lane.

The target 6–8 minute human first-clear duration remains unmeasured. Human artistic review of uninterrupted acting, entrance hand contact, room furnishing and mobile readability remains necessary. No recorded dialogue was generated or downloaded.


## Review instructions and source scope

Open `Assets/Scenes/PAPER TRAIL PROTOCOL 1.unity` on the existing redesign branch and press Play. The registry starts enclosed; at 24 seconds its roof/upper visuals open for the elevated handoff. Use the visible Skip control or Space to exercise the immediate handoff. Retrieve the director's index, recover the Genesis file and use the east loading bay. D-17 and the service route remain optional.

[Open the local visual review gallery](Evidence/paper-trail-production-revamp/review.html). It links the exact native images and validation files. The gallery is a repository review artifact and is not a deployed website.

| Source scope | Change |
| --- | --- |
| `Assets/Scenes/PAPER TRAIL PROTOCOL 1.unity` | Completed envelope, dressing, local lights, camera compositions, clerk anchor and Timeline/renderer bindings |
| `Assets/CampaignRedesign/PaperTrailProtocol1/RebuiltOpening.playable` | Bound 24-second architecture handoff Signal |
| `Assets/CampaignRedesign/PaperTrailProtocol1/RebuiltFacilityNavigation.asset` | Target-only NavMesh rebake for added furniture and repositioned reception chair |
| `Assets/CampaignRedesign/PaperTrailProtocol1/RegistryGameplayCutaway.signal` | New native Timeline Signal asset |
| `Assets/CampaignRedesign/PaperTrailProtocol1/Production_*.mat` | Scene-local opaque architectural and furnishing palette |
| `Assets/CampaignRedesign/PaperTrailProtocol1/Review_Navmesh.mat` | Editor evidence visualization only |
| `Assets/Scripts/Missions/PaperTrailArchitecturalPresentation.cs` | New opt-in renderer-only event-driven presentation component |
| `Assets/Scripts/Missions/MissionCinematicWorldAction.cs` | Configurable clerk anchor/yaw with previous defaults preserved |
| `Assets/Scripts/NPCcontroller.cs` | Lifecycle correction: resume unpauses an existing guard coordinator without recreating one during scene teardown |
| `Assets/Editor/PaperTrailReconstructionProduction.cs` | Native asset audit, authoring, screenshots, metrics and added acceptance checks |
| `Assets/Editor/PaperTrailReconstruction.cs`, `PaperTrailReconstructionLayout.cs`, `PaperTrailReconstructionValidation.cs` | Target-only production request routing, review camera culling and expanded tests |
| `Docs/CampaignRedesign/paper-trail-production-revamp.md` and its evidence directory | Implementation record, asset audit, native captures and test reports |

All new Unity assets include their generated `.meta` files. The detailed local file manifest is saved alongside the evidence after verification. No other mission scene, package, Build Settings, global navigation, backend or economy configuration is modified. No changes have been pushed to GitHub. The implementation is intentionally uncommitted pending personal owner review.


A retained test iteration, `runtime-pickup-approach-failure.txt`, rejected body pickup at the fixture's fixed removal-anchor standing point. The production fixture now records body position, pickup eligibility and sight blockers on a rejection, then attempts the unchanged pickup API from clear, NavMesh-reachable positions around the fallen skeleton. It does not disable obstacles, change pickup range, force reservations or modify gameplay carry code. The earlier complete run before the final seating pass passed 136 runtime checks; it is retained separately and is not substituted for the final run.


The next iteration completed pickup, paired carry, containment and removal, then caught a real scene-unload exception (`runtime-unload-race-failure.txt`): cinematic cleanup called resume after the guard coordinator had already been destroyed. `NPCController.SetInvestigationPaused(false)` now looks up an existing coordinator rather than creating one. A missing coordinator cannot contain paused state, so nothing needs recreating during resume. Pausing still creates and pauses the coordinator as before. A focused regression fixture explicitly destroys the coordinator, verifies resume creates no replacement, then verifies a live cinematic can still create/pause one. This is a small backwards-compatible lifecycle correction, not an AI redesign; other mission scenes remain untouched.


The fixed-point pickup rejection was subsequently reproduced and diagnosed in `raised-body-diagnosis.txt`: the corpse root had been pushed to y=1.53 and its hips to y=1.68 beside the new waiting sofa, exceeding the existing pickup height limit. The waiting sofa was moved from the concealment fall area into the reception seating cluster and the target NavMesh was rebaked. Pickup range and body-collision rules remain unchanged. The focused carry regression then passed **10 checks**, using the larger `bigman` model: corpse root y=0.41, hips y=0.56, direct pickup from the original removal-anchor approach, paired carry, physical containment and removal. `carry-clearance-position.txt` and `carry-validation.txt` retain those measurements. The failure reports are preserved rather than replaced by success claims.

The focused coordinator lifecycle regression passed **6 checks** (`lifecycle-validation.txt`). Final full mission acceptance is recorded independently in `runtime-validation.txt`.


## Final acceptance result

- Native compilation succeeded on Unity 6000.2.6f2.
- **142 Editor checks passed**, including original scene identity, two required objectives, optional objective independence, all route segments, 32 patrol stops, seven concealment anchors, existing hiding validators, Timeline bindings, rendered boot grounding, complete roof coverage, visual-only architecture and collider preservation.
- **143 full mission runtime checks passed**, including natural/Skip camera handoffs, the 24-second cutaway Signal, actual joystick movement and touch raycasts, input/damage protection, actual patrol movement and exposed-player detection, early extraction rejection, index-before-file ordering, optional evidence ignored/collected, gameplay pause/resume, closing presentation, failure/retry, replay, saved progression and receipt deduplication, paired pickup, hiding and removal. No game-script errors occurred in the final exercised flows.
- **6 focused lifecycle checks** and **10 focused carry checks passed** independently. **58 existing progression logic checks passed.**
- As in the existing design, gameplay pause controls are suspended during the mission cinematics; this pass does not add a cinematic pause UI. Gameplay pause/resume and architecture state are tested explicitly.
- Full human stealth duration and physical mobile touch/performance remain unmeasured. Automated warps and temporarily suspended perception are described in the runtime report; they are not a 6–8 minute human-clear certification.

Desktop profiling sample from this run: Desktop Editor intro: 1007 frames, median 21.60ms, Unity allocated 966MiB. Intel(R) Core(TM) i5-8257U CPU @ 1.40GHz / Intel(R) Iris(TM) Plus Graphics 645. Includes screenshot/editor overhead; no mobile result.

This is an Editor intro sample with screenshot overhead, not a before/after GPU benchmark or a mobile performance claim. Fixed opaque geometry and event-driven roof visibility avoid transparency/volumetric cost. No roof-dependent lightmap bake was introduced, because baked roof occlusion would persist when the gameplay cutaway is open; the current local-light approach keeps both presentations readable without global render-pipeline changes.

Final review confirms that only `PAPER TRAIL PROTOCOL 1.unity` changed among mission scenes. HEAD remains at the starting commit. No implementation commit, push, merge or pull request was created. The owner must review the scene before authorizing any such action.
