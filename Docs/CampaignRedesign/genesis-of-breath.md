# GENESIS OF BREATH — missing operative investigation

Execution date: 19 December 2026. Unity 6000.2.6f2. Branch: `codex/cold-state-campaign-redesign`. Base SHA: `d272c76a3c9e6a6b205a52eaf023b0d2b1c129ba`. Scene: `Assets/Scenes/GENESIS OF BREATH.unity`. Scene GUID: `99c9720ab356a0642a771bea13969a05`. Stable mission: `LTA_002`, campaign order 2.

This invocation supersedes the earlier level-only draft. The existing dirty Genesis layout is retained as the building-footprint baseline; its disabled original-world backup remains in the scene for continuity with the pre-existing draft. Its pre-invocation scene and scope hashes are recorded under `Evidence/genesis-of-breath/reimplementation/`; unrelated font and editor-layout changes are excluded from the mission commit. The existing redesign branch and active Unity checkout are reused to preserve the in-progress scene instead of recreating the branch or discarding its work. No other mission scene, release enablement, catalog entry, economy/backend service, package version or player input implementation is intentionally changed.

## Mission and layout

The existing Security, Listening, Service records, Workshop, Signal relay and Operations building footprints remain. Interiors have radio duty desks, disturbed chairs, scattered reports, electrical repair equipment, service files, severed communications, report storage and exchange scheduling. The central court offers a short exposed approach; offset perimeter alleys provide cover and the eastern route mastery checkpoint. The original six guard identities and native AI remain, with existing authored patrols and seven native body-hiding containers.

The helicopter and its extraction variants are disabled. A communications checkpoint uses existing camouflage shelters, a radio desk, abandoned generator, roadside barrier, sentry hut, observation tower and radio mast. Extraction is a physical ground trigger in the checkpoint lane. A contiguous faceted terrain skin extends under and far beyond the site. Asymmetric rocky shoulders, distant ridges, broken masonry, hillside ruins, woodland, brush and grass surround the retained footprint. Loose papers, cardboard, rubble, bottles and grass are decorative and noncolliding. Pavement has scene-owned fracture geometry. Cool directional moonlight contrasts with warm interior work lights and localized cold roadside pools.

Assets are resolved by exact prefab name with `AssetDatabase.FindAssets`, then instantiated with `PrefabUtility.InstantiatePrefab`. Full paths are in `Evidence/genesis-of-breath/reimplementation/environment-assets.txt`, together with prior architecture provenance in `layout-assets.txt`. Sources include `Assets/PolygonMilitary`, `Assets/PolygonBattleRoyale`, `Assets/LowPolyOfficeInterior` and existing project concealment/character assets. No downloads or purchased assets were introduced. Terrain and fracture meshes are simple original scene-owned geometry; shared source materials are not edited.

## Objective graph and handoff

`workstation` and `severed-lead` start together and may be inspected in either order. Both are prerequisites of `operative-log`. Recovering the log enables `Ground exit / checkpoint lane`; entering it authorizes success through the existing `MissionFlowController` and `GameManager`. `personal-note` and `covered-route` are optional and never gate extraction.

- Listening clue: chair dragged back, interrupted duty report, scattered papers.
- Workshop clue: communications lead deliberately cut; check-out channel never opened.
- Operations log: “Scheduled exchange: FIRST LIGHT — WINDPIPE SURREAL.” It records the D-17 meeting before the operative lost contact.
- Optional personal note: a message to the missing operative’s sister, enriching the disappearance without changing unlocks.

The existing `MissionInteractionPrompt` provides the contextual touch action; `EnvironmentalIntel` presents the recovered text. Managed objectives reject legacy completion callbacks, range/occlusion bypasses, duplicate interactions and actions during cinematics, pause or terminal states. Reload starts a new attempt with reset local state.

`MissionMasteryTracker` retains ghost, nonlethal, optional intel, covered-route and time-target reporting through the existing attempt result. Its backward-compatible opt-in evidence IDs and clue-order IDs add all-evidence and order reporting only when a scene authors those arrays. No new reward authority, XP schema or duplicate reward path is added. The gameplay design target remains 7–9 minutes and the upper time mastery threshold is 540 gameplay seconds. An automated warp/traversal fixture does not measure a human stealth clear or certify this pacing target.

## Opening direction

`Assets/CampaignRedesign/GenesisOfBreath/GenesisOpening.playable` is a saved 32-second Timeline with five bound Cinemachine shots, humanoid animation, an establishing camera dolly and speaker-labelled subtitle clips. `GenesisReveal.anim` drives the camera movement. No voice performance is claimed; subtitle tracks retain slots for later recordings and existing scene audio remains in use.

| Time | Shot and staging |
| --- | --- |
| 0–8 s | Slow wide reveal of the abandoned post and mountainous setting. |
| 8–14 s | Ahmed reaches the checkpoint and listens for a reply. |
| 14–20 s | Insert of the discarded log in Operations, under scattered papers. |
| 20–26 s | Ahmed holds a crouched body pose and acknowledges with head gestures; “Ahmed: He didn’t leave voluntarily.” then “Commander: Recover his report.” |
| 26–32 s | Elevated handoff at the actual insertion position; clue locations and ground exit are introduced. |

Existing verified humanoid walk, listening, crouched idle and Head Nod clips are reused. The reaction uses a head-only AvatarMask, two non-looping nods, and a constant body heading. Staging uses the existing cinematic controller’s grounding and trajectory support. The saved cutaway presentation remains open during the montage so the log insert is not roof-occluded. The existing cinematic controller owns damage protection, input/HUD/AI locks, skip and idempotent restoration. Gameplay time starts after the cinematic releases control.

## Navigation and performance

The target scene’s `NavMeshSurface` is rebuilt into `GenesisLayoutNavigation.asset` with the existing agent type and collider geometry. Decorative terrain/dressing is excluded from collection; retained architecture, cover and checkpoint fixtures provide physical navigation geometry. The existing single-scene body-hiding verifier checks active spot approaches and storage/removal anchors without running a campaign-mutating setup.

Scene-owned meshes consolidate the floor, terrain and pavement fractures. Decorative geometry uses static batching flags, shared source materials, disabled decorative shadows and woodland culling LODs. Local lights avoid realtime shadow maps; the moon retains directional shadows. Desktop Editor observations are distinct from mobile device profiling.

## Validation and known limits

Native Unity results and screenshots are under `Evidence/genesis-of-breath/`. `reimplementation/edit-validation.txt` records scene/navigation checks; `reimplementation/runtime-validation.txt` records the actual exercised runtime paths. The final review gallery, `Evidence/genesis-of-breath/genesis-review.html`, links overhead, gameplay, opening and result screenshots. Earlier level-only evidence is historical and does not certify this implementation.

The production catalog has 12 entries, with 11 marked available in release; the master proposes 21 missions. Current Build Settings disable Genesis and Windpipe, so production campaign launch and Continue cannot be certified without a separate release-enablement change. Those settings are preserved. Runtime progression/save tests use a temporary validation profile and an Editor-only availability predicate inside the fixture; this is not a claim that disabled scenes can launch in a release build. No real user save, purchase or backend state is modified.

The native scene/navigation suite passed 67 checks. The mission runtime suite passed 66 checks, including a 261.7 m continuous traversal through eight destinations, both clue orders, ignored/completed personal note, all-evidence and nonlethal completion, native prompt interaction, pause, natural cinematic end, repeated skip, death, retry and replay. The existing isolated progression suite passed 58 logic checks, including duplicate receipts, save failures, replay and corrupted/future save handling. Tests used temporary stores and no real account rewards. The final run logs, comparison findings and scope verification are linked from the review gallery. The commit SHA is reported in the delivery message, avoiding a self-referential commit in this record. Human artistic approval, a timed 7–9 minute first-clear playthrough, physical mobile touch/device performance and signed build QA remain unperformed unless explicitly recorded in the final results.


## Reference comparison and corrections

Native overhead and checkpoint captures were compared with the supplied approved image. The retained site now has the corresponding rear operations bar, offset side buildings, central paved court, foreground camouflage communications shelters, sentry hut, observation tower, water tank, scattered supplies and ruined masonry. Deciduous vegetation and natural faceted slopes extend beyond the entire compound. The final overhead uses a frontal elevated composition to make the preserved footprints comparable with the reference.

The comparison pass corrected sparse/undersized foliage, oversized distant mountains, front rocks crowding the entrance, sealed tall perimeter visuals, an empty flat floor, floating legacy exfil lettering, the helicopter thumbnail and a cropped Ahmed reaction shot. Irregular paving, fractures, worn ground patches, leaf litter and additional ruins break the sterile surface; moonlight and local warm work lights provide the requested nighttime contrast. The existing prefab architecture, exact material shapes and retained footprint proportions still differ from the illustration, and human artistic sign-off is not claimed.

An initial runtime failure exposed the legacy briefing's hidden HUD hierarchy; scene installation now restores the existing controls and objective canvas before Timeline assumes ownership. A fixture traversal stall was caused by the user's saved joystick mode clearing scripted destinations; the fixture now temporarily selects click-to-move through the existing player API and restores the mode without writing preferences. The actual gameplay input system is unchanged. An offscreen capture issue that reused stale result-panel layout between aspect ratios was corrected in the Editor capture helper. The mission-specific thumbnail now uses the native checkpoint capture.

## Reproduction and remaining QA

With this scene open in Unity, the scene-authored Timeline, interactions, patrols, body hiding and ground exit run normally. The editor polling utility accepts `campaign-validate`, `campaign-playtest`, `campaign-capture` and `campaign-review` in `Library/GenesisReconstruction.request`. `campaign-playtest` uses the isolated progression fixture described above; its result is `Evidence/genesis-of-breath/playtest.result`, distinct from the immediate dispatch marker.

The 21-mission proposal does not match the 12-entry local catalog, and Genesis/Windpipe are disabled in the current build list. Release availability is an existing blocker, preserved by scope. A real 7–9 minute stealth playthrough, artistic approval, physical-device touch/readability, mobile GPU/battery profiling and a signed mobile build remain separate QA. Desktop Editor frame timing includes background throttling, screenshot capture and Editor allocations; it is not a mobile performance result. Cinematic audio uses existing scene ambience and timed subtitles, with no newly recorded voice acting.

## Follow-up: reaction, extraction and health HUD — 20 December 2026

User-reported issues: the crouched reaction spun, the ground exit was unclear or did not extract, and health was absent. This follow-up is based on `311102b7`; other mission scenes, catalog availability, player equipment/purchases and production saves remain unchanged.

- Removed the looped 90-degree turn and animated 180→270→180 yaw. The existing `Head Nod.fbx` is layered over crouched idle through `GenesisHeadOnly.mask`; only head/neck channels participate, with short blends and looping disabled. Both dialogue lines and the 32-second opening remain intact.
- Moved the ground gate to `(0, .8, 16)` in the open checkpoint lane and expanded its trigger to `6 × 3 × 5 m`. Added a kinematic, gravity-free Rigidbody to deliver native trigger callbacks for the NavMeshAgent actor. The earlier direct extraction tests had not verified this physics path; the new regression walks into it. Existing mission requirements and GameManager still authorize completion.
- Added a noncolliding green ground ring, camera-facing EXTRACT label and shadow-free light. The marker appears after the required log, pulses every 1.4 seconds with a visible minimum brightness, and hides during cinematic/pause/terminal states. It uses one small shared mesh, an unlit material and property blocks; dressing is excluded from navigation collection.
- Reactivated the existing `Canvas/TopContainer/HealthContainer` artwork and bound its fill to PlayerHealth through the scene-opt-in `MissionHealthDisplay`. Existing cinematic canvas restoration still controls visibility. No replacement HUD or health rules were introduced.

Implementation and captures are in `Assets/Editor/GenesisReconstructionUsability.cs` and `Evidence/genesis-of-breath/usability-fixes/`. Run `usability-fix` to apply only these scene changes, then `usability-playtest` for the isolated native Play Mode regression. The latter's asynchronous result is `usability-fixes/playtest.result`, not the dispatch marker. Combat is suspended for deterministic traversal/objective checks. Results and screenshot review are recorded alongside the captures; device QA remains outstanding.

Final follow-up validation: Unity compiled the runtime and Editor assemblies; all 67 scene/navigation checks and 40 targeted Play Mode checks passed. The natural reaction measured 46.02° of head movement, 0.44° of hip movement and 0.000° of root-heading error. A separately rebound armored ROOK also nodded without root turning. Damage/healing produced 75%/100% health fills. Early exit stayed locked; native trigger entry saved both clue-order clears, with and without the optional note, preserving nonlethal/all-evidence results and the isolated Windpipe unlock. Repeated skip and a fresh attempt restored health and extraction state.

Reviewed native captures: `reaction-ahmed.png`, `reaction-commander.png`, `reaction-armored-rook.png`, `health-75-percent.png`, `health-tablet.png`, `extraction-approach.png`, `extraction-all-evidence.png` and `extraction-complete.png`. The health bar is visible at the top left in both 16:9 and 4:3 captures; the green ring and EXTRACT label are visible ahead of the return approach. The physics regression first failed before the gate's Rigidbody was added, then passed through physical entry in both clears. Evidence records desktop Editor verification, not device profiling or a measured human clear.

## Health display clarification — 20 December 2026

The user clarified that the intended health display is `Player/Bar Canvas (World)`. This supersedes the screen HUD choice above. The existing world canvas is enabled, centered above the player and retains its native camera-facing `BarCanvasBhv` and Minimalist bar artwork. `BarBhv` now subscribes to the `PlayerHealth.healthBhv` quantity through saved native event bindings, with an initial full quantity and fill. Damage and healing use the existing PlayerHealth quantity updates. The screen `HealthContainer` is disabled again and its temporary `MissionHealthDisplay` component is removed from the scene. The same restoration helper is used by scene installation so reinstalling the mission preserves this choice.

Run `world-health-fix` through the native Editor request utility to apply only this correction. The usability regression now checks that the bar is a WorldSpace canvas under Player, subscribes to the correct quantity, and restores after natural cinematic end, repeated skip and a fresh attempt; damage/healing checks inspect the actual animated MainFill. Updated health captures are named `world-health-75-percent.png` and `world-health-tablet.png` under `usability-fixes/`; the older top-left HUD captures are historical.

All 43 updated usability Play Mode checks passed. Native captures confirm the segmented bar and 75/100 label above Player in both 16:9 and 4:3; healing restores 100%, and natural cinematic completion, repeated skip and a fresh attempt restore the world bar. The redundant screen-only `MissionHealthDisplay` script was removed after its last scene binding was deleted. No other mission or shared bar-system implementation changed.

Report-recovery dialogue remains unchanged: the log evidence readout includes “COMMANDER: We have the location. Return by the checkpoint.” This is a timed text cue alongside the log, rather than a separate back-and-forth conversation or voice performance.

## Report recovery cinematic and book grip — 20 December 2026

The log interaction now starts `GenesisRecovery.playable`, a 14-second Timeline with three Cinemachine shots at the report's location in Operations. The player kneels, reaches the resting book, lifts it to read, reports the scheduled exchange, then acknowledges Commander. The existing `MissionClosingSequence` is configured with `playAfterObjectiveId = operative-log`, so natural completion or Skip restores gameplay and enables the blinking checkpoint exit. Physical extraction still commits mission success through GameManager.

| Time | Shot / dialogue |
| --- | --- |
| 0–3 s | Book-edge contact and lift. “AHMED: I have his report.” |
| 3–11.5 s | Reading and radio exchange. “AHMED: Scheduled exchange. First light, WINDPIPE SURREAL.” then “COMMANDER: We have the location. Return by the checkpoint.” |
| 11.5–14 s | Wider return to gameplay. “AHMED: Copy. Moving to extraction.” |

The existing actor replacement, grounding, subtitle, skip, HUD/AI restoration and document action are reused. Dialogue is timed text with the existing scene ambience. The selected gameplay character is used by the recovery controller. The real evidence book is removed after recovery through a native ActivationTrack.

The book grip uses actual mesh bounds to locate the cover edge. A scene opt-in in `MissionCinematicWorldAction` aligns the wrist before contact, solves the arm to the wrist joint with the rotated palm offset removed, and maintains the grip while reading. Its defaults preserve the earlier document action in other missions. Source pose authoring verifies palm-to-book contact before lift; the pickup camera exposes that contact. `Ninja_Idle_Kneel.fbx` provides the existing humanoid kneeling pose, with the existing head-only nod layered over the final acknowledgement.

`recovery-install` authors these target-scene changes using native Unity APIs. `recovery-playtest` runs the isolated report-recovery fixture; its asynchronous result and captures are under `Evidence/genesis-of-breath/report-recovery/`. Existing general Genesis fixtures explicitly skip the new recovery when checking their original objective/extraction paths; the focused fixture exercises natural recovery, Skip, interruption and hand contact. No release enablement, other mission scene or player save is changed.

Final validation passed 67 existing scene/navigation checks and 40 focused report-recovery Play Mode checks. The authored resting palm contact is within 0.000006 m of the book edge; the armored ROOK fixture also reaches the resting book before lift, and both reading grips remain attached. The reading hold preserves the book's facing and clears the desk. Adaptive upper-body reach accommodates selected-rig proportions while keeping the actor's feet and root fixed. The wrist solve, reading offset and gaze adjustments are enabled only for this recovery action.

Natural completion and repeated Skip restore the world health canvas, input, cameras and the actual pickup location; measured player displacement at handoff was zero. Cinematic time is excluded from mastery time. The fixture walks from Operations into the checkpoint, saves a nonlethal clear, exercises reverse clue order and all evidence, verifies Windpipe progression in the isolated profile, and cancels an interrupted recovery without unlocking extraction. The fixture waits for its NavMesh warp height to settle before recording the pickup position. Testing used the desktop Unity Editor; device and human timing QA retain the earlier limitations.

Evidence includes `contact-authoring.txt`, `contact-authoring.png`, `shot-1.png` (pickup), `shot-2.png` (reading), `shot-3.png` (Commander), `commander-tablet.png`, `shot-4.png` (handoff), `armored-rook-reading.png`, `return-to-extraction.png` and `runtime-validation.txt`. Commit only this scene, the recovery Timeline, necessary opt-in action support, mission authoring/fixtures and this execution record, based on `c2e9071d`.

## Standing report review and supplied voice recordings — 20 December 2026

This follow-up supersedes the kneeling review and unvoiced dialogue described above. The player bends from standing, picks up the book with the right hand, then straightens while reading and speaking. The free hand stays near the belt during the reach; both feet remain planted through a two-bone leg solve. The existing standing idle, head-only acknowledgement, selected-character replacement and book-edge/palm alignment are retained. This behavior is enabled only by the Genesis recovery action's `standingDocumentPickup` setting.

All six user-supplied recordings in `Assets/Sound/Genesis` are resolved through AssetDatabase and bound to native Timeline AudioTracks with two-dimensional, nonlooping AudioSources. The 32-second opening preserves “He didn’t leave voluntarily” and “Recover his report.” The recovery uses the four ending recordings in order: Ahmed reports the scheduled exchange; Commander orders him to proceed; Ahmed asks about the missing operative; Commander replies, “Stay focused on the assignment.” Subtitles use the recordings' actual wording, with sentence boundaries timed from local speech transcription. Audio runs at its original speed and full length. The recovery duration is derived from those clip lengths, with a final three-second dossier/extraction shot. That final caption identifies first light at WINDPIPE SURREAL and directs the player back to the communications checkpoint.

`GenesisReconstructionVoice.cs` authors the bindings and records the actual audio/subtitle schedule in `report-recovery/voice-schedule.txt`. Existing Timeline stop/skip and failure restoration stop the voice output together with the cinematic. The focused fixture checks voice bindings and timing, visible subtitles during playback, natural audio completion, Skip, one-handed contact, standing review on Ahmed and armored ROOK, HUD/control restoration, physical extraction and isolated progression. No other mission, release availability or production save is changed.

Final validation passed 67 scene/navigation checks and 66 focused native Play Mode checks. The recovery runs for 20.595 seconds. Both selected characters stand to review; Ahmed's measured head height is 2.66 m above the staged floor, both knees remain clear during the bend, and the free hand stays away from the book. The held palm/grip separation is below the recorded 0.0001 m precision; ROOK reaches the resting book within 0.0089 m before lift. All seven spoken subtitle phrases match their active recording during playback. Opening and recovery voices stop on natural handoff and Skip; mission failure also stops an actively playing recovery voice. World health, input, pickup location, physical checkpoint extraction, both clue orders, optional evidence and isolated Windpipe progression pass.

Screenshot review moved the final camera inside Operations after the taller standing pose was obscured by a wall. The final capture now shows the complete standing figure, book and dossier/extraction caption; a runtime line-of-sight check verifies the head is unobstructed. Updated evidence includes the four recovery shots, armored reading, tablet framing and both voiced opening lines. `scope-review.txt` records the native scene comparison: only four retained scene objects changed alongside replacement recovery objects and voice playback objects. These results are from the desktop Unity Editor; device audio/touch/performance QA and the earlier human-clear timing limits remain unverified.

## Recovery facial rig, reaching-hand visibility and extended reading hold — 20 December 2026

This correction replaces the previous recovery head-look adjustment. Imported playable models skin the facial area through both neck and head bones; rotating only the mapped head can pull that geometry against the neck. The recovery action now preserves the head's local pose and uses a gentle chest inclination that carries the facial rig together. The recovery-only head overlay is removed. The opening presentation is retained.

The reading target is measured from the selected character's right shoulder using that rig's actual upper-arm and forearm lengths. This extends the book in front of the same hand used for pickup, rather than drawing the wrist across the chest to a head-centred target. The physical book edge continues to follow the palm. The pickup camera moves to the right-hand side of the actor, and the reading camera frames the chest, extended forearm, book and face from that side.

The focused Play Mode fixture includes every catalog character. Its checks compare baked facial vertices in the head's rigid frame before and after the document action, measure forward wrist reach and elbow angle, check resting/held book contact, and test pickup-hand framing and visibility against scenery and the baked character mesh. Per-character pickup and reading captures are stored in `report-recovery/characters/`, with measurements in `character-matrix.txt`. The checks operate on temporary scene instances and the existing isolated progression profile; equipment selections and purchases are not saved.

## Replacement Commander radio voice and moving opening patrols — 20 December 2026

The three `Genesis-*-Commander-*-Radio.wav` imports replace the removed Commander MP3 files. Ahmed's recordings remain the same. Local waveform/envelope comparison against the original recordings establishes the same speech with a 230 ms radio lead-in; `radio-alignment.json` records the measured offsets, durations and correlations. Commander subtitle phrases start after that lead-in, and Timeline retains each complete radio recording and its ending effects at normal speed. Recovery duration continues to derive from the imported clip lengths.

The scene opts into `MissionCinematicController.allowOpeningPatrols`. Existing NPC controllers and their NavMeshAgents continue their normal waypoint/idle cycle during the opening, while detection, weapons and the investigation coordinator remain paused. Natural completion and Skip restore their previous perception states without resetting patrol progress. A terminal interruption stops the opening's active patrols. Other mission scenes retain the default frozen-opening behavior. The runtime fixture measures each guard's travelled distance, checks perception/combat suppression and verifies normal perception restoration at handoff; evidence includes `opening-patrols.txt` and two reveal captures.

Final follow-up validation against base `db83e70d`: 67 scene/navigation checks and 142 native Play Mode checks passed. All 11 catalog characters reach the resting book within 0.0001 m, keep the held book attached, preserve rigid facial geometry within 0.00002 m and extend the reading wrist 0.85–0.88 arm lengths forward (124–133° elbows). The planted-leg adjustment now closes horizontal as well as vertical reach gaps. Six guards moved 34–73 m during the opening without detections; natural handoff, Skip and terminal interruption passed. Opening stays 32 seconds; recovery is 22.027 seconds with the complete replacement radio recordings. Physical extraction, both clue orders, optional note, nonlethal/all-evidence save, world health canvas and isolated Windpipe progression passed.

Reviewed runtime evidence includes pickup/reading/Commander/handoff shots, armored ROOK, tablet framing, voiced opening lines and moving patrols. URP captures now use a native render request. Repeated character-matrix captures intermittently contain partial offscreen frames on this Editor/Metal session; those diagnostic images and their failed capture-only rerun are excluded from the commit. All-character pose metrics come from the complete successful regression, not those images. Device QA remains outstanding. Scene scope comparison preserves the creator’s current floor plan and all other retained objects except five cinematic/flow bindings; no other mission scene changed.


## Active-area readability — 21 December 2026

The explicitly requested cross-mission cue pass adds six scene-owned pulsing area bindings for active clues, optional routes/evidence and the original ground exit. It preserves this mission's objective graph, architecture, NavMesh, supplied voice recordings and cinematics. See [area-readability.md](area-readability.md) for state lifecycle tests, scene integrity evidence and actual gameplay captures.
