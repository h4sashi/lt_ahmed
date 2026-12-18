# Paper Trail Protocol 1 — security furnishing and grounded entrance

Local follow-up to the owner’s report of an empty security area and jumping cinematic transitions. Work is on `codex/cold-state-campaign-redesign`; no commit, push, merge or PR is authorized before visual review.

Review [native before/after images and actual Game-camera playback](Evidence/paper-trail-production-revamp/artistic-acceptance/security-motion/review.html). Open `Assets/Scenes/PAPER TRAIL PROTOCOL 1.unity` and press Play to test the saved result.

## Environment

Added 47 instances of existing, visually inspected project prefabs: paired equipped clearance desks, a privacy divider, inspection benches with sealed parcels, personnel storage with issue boxes, a furnished waiting area, document trays, terminals, keyboards, telephones, lamps, bins, a water station, foliage and a duty clock. Physical furniture has colliders; small dressing remains decorative. The central screening lane and four-stop security patrol remain clear. Re-baked the existing scene NavMesh asset without changing its GUID or the floor plan. Security task lighting uses the existing light with a cooler local fill. The furnishing pass adds 62 renderers and 22,506 triangles; the scene still uses 47 materials, 29 lights and one shadow-casting light. These are scene counts, not a device performance result. Moved the clearance log away from the room plaque.

## Cinematic correction

The previous animation clips had separate 0.18-second fades without overlapping poses. At clip boundaries the retargeted bind pose entered the mix; the old sole-height calibration then recorded corrections over four metres. Dense original samples reproduced Ahmed’s head reaching 6.59 metres, above the interior ceiling.

The scene Timeline now uses 0.20-second overlaps with no isolated fades. The approach uses the project’s humanoid `TTBWalk2.FBX`, selected after native Unity comparison with existing ninja, rifle and soldier motions; the soldier candidate was incompatible and was not used. The extended crouched turn is replaced by standing observation and the existing neck acting. The exterior and threshold traversal remain authored on the ground plane. Recalibrated the blended poses at 60 Hz with linear interpolation. Applied the same continuity correction to the extraction clip boundary.

Entry now pauses briefly for a handle reach, swings the door over 0.65 seconds and crosses the threshold immediately afterwards. The existing 30-second narrative sequence, subtitles, five shots, objective handoff, controls, AI, mastery and progression ownership are retained. `briskEntry` is opt-in on this scene’s existing physical-action component; other scenes retain its existing timing.

## Validation

- 142 native Editor checks passed after furnishing and NavMesh baking; existing progression logic checks also passed.
- 1,800 motion samples offset from the calibration keys: maximum boot-floor error 0.0103 world units, maximum head height 2.9861, largest adjacent head-height change 0.0542.
- Actual Play Mode: 91 rendered samples spanning 0.3333–29.8572 seconds; maximum boot-floor error 0.0083 world units and maximum head height 2.9892. Independent measurement checks passed.
- Natural intro and repeated Skip restore controls and the mobile HUD; guard detection, required objective ordering, natural extraction, replay and progression receipts passed in the current saved scene.
- **Full regression is not green:** the body-pickup scenario failed near reception (corpse hips 1.70, player root -0.10; the existing pickup gate permits 1.5 vertical separation). This area is outside the added security furnishings; the cause has not been isolated. Shared body collision/carry code was not changed. Failure capture and diagnostics are included in the review evidence.
- Recorder diagnostics are retained: the original callback was incompatible with URP, a cold reload exhausted one run’s timeout, and a screenshot-heavy run produced 91 samples against an arbitrary 100-frame target. The recorder now requires at least 60 samples through the final second; the existing recorded data meets that coverage and the physical grounding limits. Gameplay regression ran separately without repeated screenshots.

Automated checks establish regression evidence; artistic acceptance remains the owner’s decision.

Evidence includes the pre-change compressed native scene, exact prefab recipe, native candidate previews, before/after CSV measurements and rendered comparisons. Device performance and human stealth balance are not established by these Editor checks.
