# Route spacing, observation cover and objective readability

Base: `f17ae35e`. Requested follow-up covers WINDPIPE SURREAL's playable routes and terrain, plus glowing crucial areas across the three implemented missions. All changes are authored through Unity Editor APIs. Original scene identities remain:

| Scene | Mission | Scene GUID |
| --- | --- | --- |
| PAPER TRAIL PROTOCOL 1 | LTA_001 | 2568688846f0e47fc9c9e8776e5aad33 |
| GENESIS OF BREATH | LTA_002 | 99c9720ab356a0642a771bea13969a05 |
| WINDPIPE SURREAL | LTA_003 | f9674e921beb143cf868f3fedbda8925 |

Windpipe's rotated prop colliders previously used world bounds rotated a second time. Their scene-local boxes now fit the local mesh bounds. Cargo has been consolidated away from crossing lanes, screening walls and rock shoulders moved apart, and tall planting moved off the walking ribbons. Seven important corridor/stance samples have at least 2.5 Unity units of physical capsule clearance. Building footprints remain fixed.

The west observation stance has an opaque east flank and rear screen. The east stance has opaque side, rear and return screens. Both also have a solid forward barricade. Courier confirmation uses two additional three-sided screened landings, separate from the exchange observation points: west (-28, 21) and east (19, 16). Their front walls reach 2.1 units above the landing and their side walls reach 3.1; the western front screen is 2.8 units forward to preserve clearance at the adjacent exchange stance, while the eastern screen is 4.2 units forward; each has an open rear entrance. Body-height rays are blocked toward the exchange, while the 2.7-unit-high observation lens sees over the top. Exchange observation has a 2.5-unit radius and courier confirmation a 1.8-unit radius. The corresponding centers are approximately 5.1 and 10 units apart; the interaction areas do not overlap. Both retain clear elevated views toward Octane's meeting. Nearby authored patrol waypoints run outside the recesses. Guard identities, vision ranges/angles and shared AI behavior remain unchanged; leaving cover can still expose the player.

The walkable apron now has continuous graded collision geometry. Four measured route samples rise approximately 1.4–2.1 units. Existing paving, dirt and crack meshes are subdivided and draped over the same field; ground props are seated on the terrain. Building foundations, objective landings, the meeting and extraction remain level. The original NavMesh asset is rebaked in place and the minimap geometry regenerated.

Seventeen scene-owned `MissionAreaCue` bindings provide pulsing cyan required-area accents, amber optional-area accents and green extraction accents: five in Paper Trail, six in Genesis, six in Windpipe. Each has a ground ring, nearby prop rims, a localized shadowless light and a small overhead beacon for foreground-wall readability. Cues follow active objective state, including either Windpipe observation route and its changing optional opposite viewpoint. Locked/completed cues hide; cinematic, pause and failure input locks hide all cues. Existing mission flow, clues, extraction authority and progression own their original states.

Cue-only authoring verifies the mission graph, every collider signature, NavMesh dependency hashes and opening Timeline hashes before/after in each scene. No Paper Trail/Genesis navigation, architecture or narrative assets are rebuilt.

## Windpipe investigation depth

The opening remains its original 36-second mentor exchange and valley reveal. Three scene-owned Timeline/Cinemachine presentations now give the existing required interactions visible consequences:

- Observation (24 seconds) begins behind the player's actual western or eastern cover position, cuts into the two-person exchange, and establishes that personnel are being routed separately from D-17 cargo. The Commander asks for positive identification.
- Identification (25 seconds) starts from either separate screened courier landing, approximately 24–39 units from the courier. It uses optical close-ups within the actual cover pocket; the face lens tracks Octane’s head and uses a 0.9-unit shoulder offset to clear the eastern lamp pole; the player does not enter the exchange circle. Octane glances toward that side of the yard, allowing a face match from either angle. It shows the contact address Octane by callsign and frames his existing face. The duplicate routing page is visibly discarded. Octane exits the shelter toward the service lane; the contact takes the open yard. At 21 seconds both cinematic actors, their original scene copies and the carried case disable, and the background exchange director stops and disables. They remain absent during manifest recovery. Skip applies the same final departure and document state; retry loads fresh actors.
- Manifest recovery (23 seconds) presents the original D-17 routing record while the operative and Commander discuss ROOK's unaccounted personnel entry and LARYNX LABYRINTH. Extraction unlocks after this presentation ends or is skipped.

These scenes reuse `MissionClosingSequence`, Timeline subtitles and Cinemachine. The two intermediate sequences opt out of its previous all-objectives prerequisite; other missions retain the default. Observation and identification retain the actual selected gameplay character at the cover position. Manifest review reuses the existing selected-character cinematic binding and the tested one-handed standing pickup/reading rig from Genesis, with an aligned edge grip and planted feet. Gameplay position is retained throughout. No replacement character skin, artificial voice recording, compulsory confrontation or extra required trigger is introduced. The original three required objectives and optional opposite observation remain; observation and identification use distinct concealed anchors rather than sending the player beside the courier; the corroborating view explains why the personnel manifest matters more than the red case. These new lines are subtitle-only because no matching recorded performance was supplied. Guard vision outlines and observation labels hide during the new scenes, then restore; they do not contaminate the cinematic frame. The red case follows the courier's carrying hand during withdrawal, and the page follows the hand before its visible discard.

Input, combat, HUD, guard perception, camera ownership and gameplay timing use existing cinematic locks. Each scene can finish naturally or Skip once; completing/aborting a scene never writes campaign success. Only the original ground extraction and GameManager commit progression.

## Validation

Executed in Unity 6000.2.6f2:

- **193 native scene/navigation checks**: both approaches, raised-ground samples, seven 2.5-unit clearance samples, all 60 patrol segments, eight body-hiding containers/anchors and observation sightlines.
- **169 native full-mission Play Mode checks**: both approaches, separate triggers, one-time actor departures, remote identification, real passing-guard occlusion/exposure, standing manifest review, optional/all-evidence completion, physical extraction, nonlethal/ghost results, idempotent receipts, failure/retry and progression to LTA_004 in isolated saves. See [runtime-full-validation.txt](Evidence/windpipe-surreal/runtime-full-validation.txt).
- **89 focused Windpipe Play Mode checks**: natural courier scenes from both separate landings, Skip, permanent actor/case disable state, visible required glows at the new landings, completed-cue hiding and unchanged player position. See [runtime-remote-view-validation.txt](Evidence/windpipe-surreal/runtime-remote-view-validation.txt).
- **52 earlier three-mission cue regression checks**: actual required-clue interactions and viewport/foreground visibility, opening skip, gated clues, completed clues, recovery cutscenes, extraction without optional evidence, failure and fresh-attempt reset. See [cue-runtime-validation.txt](Evidence/area-readability/cue-runtime-validation.txt).
- **504 runtime/project sources compile** using Unity's Android player references/defines with `UNITY_EDITOR` absent. This verifies the player assembly, not packaging or a device build. See [player-compile.txt](Evidence/area-readability/player-compile.txt).

Visual review caught an out-of-date fixture camera after a long warp, Paper Trail's taller foreground headers, persistent guard vision outlines during the new cutscenes, an unaligned discarded page, decorative accents on the moving case, and an initially low remote face frame. Corrections settle the native gameplay camera, raise Paper Trail's beacon, hide and restore only cinematic guide visuals, align the page/case to their relevant hands, and restrict prop rims to stationary scenery, and center the identity close-up on the animated head. The manifest review reuses the standing recovery rig; native authoring contact error is approximately 3.2 mm. Rook's existing archive portrait remains visible in the recovered-record presentation.

Actual clue-area screenshots: [Paper Trail](Evidence/area-readability/PAPER-TRAIL-PROTOCOL-1-active-clues.png), [Genesis report](Evidence/area-readability/GENESIS-OF-BREATH-operative-log.png), [Windpipe observation](Evidence/area-readability/WINDPIPE-SURREAL-active-clues.png), [courier identification](Evidence/area-readability/WINDPIPE-SURREAL-identify-courier.png) and [manifest opportunity](Evidence/area-readability/WINDPIPE-SURREAL-manifest.png). Evidence is under `Evidence/area-readability/` and `Evidence/windpipe-surreal/access-pass/`. Native test profiles are isolated temporary directories. Device performance, a human timed stealth clear against the 8–10 minute gameplay target and human artistic acceptance remain unmeasured.

Remote cinematic captures: [western covered view](Evidence/windpipe-surreal/depth-identify-courier-1.png), [western identity close-up](Evidence/windpipe-surreal/depth-identify-courier-2.png), [eastern covered view](Evidence/windpipe-surreal/depth-identify-courier-east-1.png), [eastern identity close-up](Evidence/windpipe-surreal/depth-identify-courier-east-2.png), [western 4:3 framing](Evidence/windpipe-surreal/depth-identify-courier-4x3-2.png) and [eastern 4:3 framing](Evidence/windpipe-surreal/depth-identify-courier-east-4x3-2.png). The gameplay actor stays behind the physical barricade throughout; the face camera stays at the concealed eye. Higher evidence/departure inserts rise within that same pocket to clear foreground walls; they do not move the player.

## Separate triggers and one-time departure — 22 December 2026

Latest follow-up base: `7154f466` (`Octane Interlude`). Only WINDPIPE SURREAL's mission scene changes in this follow-up. The earlier missions retain their committed cue content.

| Route | Exchange observation (x, z) | Courier confirmation (x, z) | Distance between triggers |
| --- | --- | --- | --- |
| West | (-23, 20) | (-28, 21) | 5.1 units |
| East | (25, 8) | (19, 16) | 10 units |

Observation radius is 2.5; confirmation radius is 1.8. All four observation/confirmation pairing checks reject overlap. The first interaction unlocks a separately highlighted landing, and identification cannot resolve at the exchange trigger or beside Octane. Both confirmation landings remain more than twenty units from the courier.

The 25-second identification Timeline gives the courier and contact distinct, collision-checked departures from seconds 14–21. The courier exits toward (14, -4); the contact exits toward (-1, 10). Both cinematic copies, both original scene copies and the carried case disable at second 21, before the final evidence insert. The original looping director stops and disables. An idempotent departure state prevents reactivation on subsequent gameplay frames. Skip applies the same final state. The complete replay verifies absence during manifest recovery and actor restoration on a fresh attempt.

The full Editor run sampled 7,515 frames at 16.88 ms median / 27.08 ms p95, with peak counters of 1,437 draw calls and 864,310 triangles. These are desktop Editor measurements, including loading/validation/background pacing, not device certification. The 8–10 minute human stealth-clear target remains unmeasured. Commit SHA is reported with the completed change.


## Script-driven withdrawal and courier book follow-up — 22 December 2026

Base `40ddbd7d`. The previous section records the earlier fixed-time departure; it did not verify visible gait continuity, and the player reported looping. `WindpipeParticipantExit` now takes exclusive world-movement ownership at second 14, eases translation along each existing collision-checked route, smoothly turns toward the endpoint, rejects rewinds, and disables each participant on arrival. The waiting director and original cast stop at departure start. Timeline supplies an in-place blended gait copied into a mission-local animation asset; it cannot restart travel. Existing observation/identification triggers stay separate.

The user's three unsaved scale changes were recovered: all `Staged participants` containers are **1.95**. The courier’s book uses a palm-relative underside grip, proportional open width (0.927 m on the enlarged actor), calibrated hand rotation and position, and a blend back to the existing dropped evidence size/orientation. Other character appearances, source model/animation imports, earlier missions and navigation geometry remain unchanged.

Native captures inspected: [western book grip](Evidence/windpipe-surreal/courier-book-grip-west.png), [eastern book grip](Evidence/windpipe-surreal/courier-book-grip-east.png), and departure frames [early](Evidence/windpipe-surreal/scripted-departure-west-1.png), [middle](Evidence/windpipe-surreal/scripted-departure-west-2.png), [late](Evidence/windpipe-surreal/scripted-departure-west-3.png). Active-renderer diagnostics identify exactly the two expected staged participants; surrounding riflemen are the existing guards. Frame-by-frame checks reject backwards actor travel, root jumps, support-foot height resets and abrupt rendered-head resets; both actors must reach their endpoints before disabling. Book/palm contact is checked throughout dialogue.


Final evidence: **193 scene/navigation**, **177 full mission Play Mode**, **97 focused Play Mode** checks passed; see `Evidence/windpipe-surreal/runtime-full-validation.txt` and `runtime-remote-view-validation.txt`. Android player-reference compilation passed for 505 runtime/project sources with `UNITY_EDITOR` absent: zero errors, 22 existing warnings. No device build/performance certification or human timed clear was performed. Only WINDPIPE SURREAL’s scene changed.
