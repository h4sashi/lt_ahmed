# Paper Trail Protocol 1 — artistic acceptance correction

Local work on `codex/cold-state-campaign-redesign`, starting HEAD `c3244e96120569fa45a09b70d041c55390c9e4f0`. Target scene: `Assets/Scenes/PAPER TRAIL PROTOCOL 1.unity`; stable mission `LTA_001`; GUID `2568688846f0e47fc9c9e8776e5aad33`.

The owner rejected the preceding production revamp. Its successful gameplay checks did not establish artistic acceptance. This pass preserves the existing layout and mission systems and addresses the actual rendered environment. No artistic approval is claimed.

## Recording review

`ColdState_006.mp4` is 34.73 seconds, 1920×1080 at 30 fps. Reviewed native video frames across the full recording, including 0, 4, 8, 12, 16, 20, 24, 28 and 32 seconds. This was a visual review; the soundtrack was not assessed.

- At 0–4 seconds, the facade reads as a shallow single-height strip, with an uninterrupted roof edge and sparse forecourt. Repeated oversized potted cacti and foreground barriers do little to establish institutional identity.
- At 8 seconds, the entrance reveals broad empty interior surfaces and weak continuity behind Ahmed.
- At 12–16 seconds, the clerk occupies a small isolated desk. Large bare wall and floor areas dominate the reception composition.
- At 20 seconds, Ahmed's reaction has little supporting foreground/background detail and a largely empty exterior beyond the door.
- At 24–32 seconds, the elevated handoff exposes the reception's unused space and sparse adjoining offices. The narrative and HUD handoff are present; these do not resolve the environmental shortcomings.

## Asset verification and saved authoring

Before placement, existing assets were instantiated and rendered through the running Unity Editor with original mesh proportions and materials. The audit includes sixty office/architectural prefabs, reverse-angle inspection of shelf interiors and wall art, and additional floor, vehicle, bench, rug and planting assets. Rejected examples include decorative bunting, the BOSS sign, and an incomplete truck chassis. No downloaded or generated artwork is used.

Evidence lives in [the native comparison gallery](Evidence/paper-trail-production-revamp/artistic-acceptance/review.html). Exact paths and native dimensions are in `visual-asset-audit.md`, the placement reports and saved JSON recipes in the same directory. A compressed copy of the starting scene is retained as `baseline.unity.gz`.

The architecture pass adds an entrance roof pavilion, stepped roof masses and cornice/sill detail using verified office roof modules. Native ceiling panels now meet the interior wall heads, with appropriate pendant fixtures. The existing scene-local roof/cutaway component remains authoritative. Roof and ceiling changes are visual only.

Reception gains a proportioned native U-shaped counter around the retained clerk workstation, file storage, copier, waiting furniture, water dispenser and wall decor. Administrative rooms gain complete processing workstations, reference libraries, printers, meeting documents and an abandoned visitor chair. The director's suite gains a reference library, visitor seating and a consultation table with a globe. Security, dispatch, stores, maintenance and service circulation receive functional storage and office/utility accessories. The archive gains filled records runs and a separate intake workstation. Shelf fronts are corrected to face the accessible aisles rather than one another. Existing atlas floor finishes restore tiled variation.

The final composition pass uses the inspected complete cargo truck and canvas load beside the extraction lane, and restrained forecourt furniture/planting. Lighting retains the existing shadow source and LightFlickerEffect components, with cooler ambient fill and warmer working stations. The occupied reception insert is reframed without changing Timeline duration, dialogue, objective authority or handoff logic.

Small new decorative meshes are combined in the Editor by room and shared material. This produces saved native mesh assets, with no new runtime batching or environment system. Physical furniture colliders remain independent. The target NavMesh is rebaked after physical dressing; no global navigation configuration changes.

## Evidence and limits

The gallery compares the saved starting scene with the final scene using matched elevated and eye-level room cameras, plus all five opening and all three closing shots. Cinematic previews evaluate the actual Timeline and authored camera lenses. Separate runtime captures document real playback and gameplay handoffs. The temporary baseline review scene is removed after rendering.

All major artistic passes retain their own native images (`structure`, `dressing`, `refined`, and `after`) so the visual iteration can be inspected. The final rendered images are reviewed separately from functional test results. These renders are not a substitute for the owner's artistic acceptance.

Validation results and final scope/performance measurements are recorded below. Physical mobile testing, continuous human stealth timing, voice performance and owner artistic approval remain outside the executed validation.

No commit, push, merge or pull request is authorized or performed. No other existing mission scene is edited.

## Executed validation

- **142 native Editor checks passed:** required/public/office/service routes, objectives, all guard patrol destinations, seven concealment approaches, physical occlusion, scene identity/bindings, humanoid grounding, roof coverage and cinematic/gameplay architectural presentation.
- **143 runtime checks passed:** natural and repeated skipped opening/closing, joystick movement and visible actionable mobile controls, guard perception and patrol restoration, actual detection/combat, required index→file→extraction order, optional memo ignored/recovered, service-route mastery, body pickup/hiding/removal, pause, failure, Retry, replay, persistence and reward deduplication. No game-script errors occurred in the exercised flows.
- **58 existing progression logic checks passed.** The fixture used a separate temporary validation profile and did not grant live XP or reset the owner's save.
- Navigation was rebaked in the existing scene-owned data asset; its GUID and mission scene GUID remain unchanged. Only the target mission scene appears in the scene diff.
- Reviewed rendered comparisons after architecture, dressing and composition passes. Corrected inward-facing shelves, an occluded maintenance review camera, two extraction camera/truck intersections, over-dark service floors and inappropriate exterior cactus planting. The final 35 before/after pairs include every major room, eye-level interiors, and all eight cinematic shots. Actual runtime captures supplement these comparisons.

The automated fixture warps between objective/containment approaches and temporarily suspends perception for those scenarios. It is not a continuous human stealth clear. The 6–8 minute first-clear target and physical mobile touch/performance remain unmeasured. Artistic acceptance belongs to the owner.

## Rendering measurements

Desktop Editor intro: 797 frames, median 29.31ms, Unity allocated 724MiB. Intel(R) Core(TM) i5-8257U CPU @ 1.40GHz / Intel(R) Iris(TM) Plus Graphics 645. Includes screenshot/editor overhead; no mobile result.

| Native scene snapshot | Before | After |
|---|---:|---:|
| Total renderers | 1,856 | 2,063 |
| Active renderers | 1,746 | 1,953 |
| Unique materials | 44 | 47 |
| MeshFilter triangles, including inactive content | 565,937 | 1,249,073 |
| Active lights | 29 | 29 |
| Realtime shadow-casting lights | 1 | 1 |

Combined 2,085 small decorative mesh renderers into saved room/material meshes. Physical furniture retains editable prefab renderers and colliders; vehicle LOD groups are excluded from combination. The final scene has about 11% more renderers and 121% more MeshFilter triangles than the rejected baseline, reflecting the added furnishings and records. Desktop Editor timing does not establish a mobile performance result. Allocated-memory snapshots are GC/load-state dependent and are not claimed as an asset-memory reduction. No new realtime shadow source, post-processing system or global quality change was introduced.

## Incremental file scope and review

This acceptance pass changes the target scene, its existing NavMesh data, the Editor authoring dispatcher/capture hooks, and introduces `PaperTrailReconstructionArt.cs` plus native meshes under `Assets/CampaignRedesign/PaperTrailProtocol1/ArtBatches/`. Documentation and native evidence are scene-specific. Earlier uncommitted production materials, Timeline and runtime fixes were preserved; their presence in Git status does not mean this pass rewrote shared mission systems. Generated TMP glyph-cache writes, temporary review-scene history and Unity's auto-added platform-quality default were removed from the final scope.

To review, open the comparison gallery linked above, then open `Assets/Scenes/PAPER TRAIL PROTOCOL 1.unity` on the redesign branch and press Play. Use the normal or Skip handoff and follow the existing director index→Genesis file→east loading extraction sequence. Review the service approach and D-17 correspondence separately. No commit, push, merge or pull request has been performed.
