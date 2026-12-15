# Takedown contact and physical body concealment

Default Stab now plays the existing `Paired_Knife_Stealth_NeckStab` attacker/victim
clips. The free loadout selection remains ID 0; selector 9 is internal to the
Animator controllers. Both actors enter together, the attacker closes to its
calibrated contact on reachable navigation, and crowd avoidance cannot separate
them during playback. An unsupported or blocked pair is rejected before either
actor is reserved. The legacy Stabbing clip remains available to custom
controllers, is no longer looping, and its event is relayed from selectable
character Animators to PlayerScript.

Default Stab's paired clips also have Loop Time disabled. With looping enabled,
freezing the victim at normalized time 1 sampled the opening standing pose;
the standing hips were above the carry system's pickup height limit. The victim
now holds the authored fallen final frame and can be picked up after completion.

Sleeper Choke fits the victim's neck inside the bend between the attacker's
upper arm and forearm. A forearm midpoint alone left Ahmed's torso too high and
the upper arm outside the hold. The stance now lowers to throat height while
preserving both planted feet; the supporting hand closes on the choking wrist.
Alignment blends in during the grab and releases with the authored animation.
Contacts are recalibrated for each avatar. The victim's phase is corrected against the
attacker every frame, including after external phase/speed changes; pause and
cleanup retain their existing behavior. Default Stab targets the stabbing hand
against the victim's neck. Optional custom alignment overrides are preserved.

During the final Sleeper Choke hold, the victim's head now settles inward toward
the attacker's upper torso. The neck adjustment is limited to 30 degrees and
uses quintic easing into the last squeeze and back into the authored fall.
It is fully released before the victim drops, and pause/cancellation restore the
neck pose without accumulating the adjustment. The existing arm motion is retained.

The campaign's designated body hiding spots receive closed physical containers:
office storage cabinets from LowPolyOfficeInterior and supply crates from
PolygonMilitary, plus a narrow utility locker for the restricted footprint in
VOCAL CORD VORTEX. The footprint planner seats containers on floor geometry,
rejects scenery penetration, and retains reachable removal and interaction points. Ten approaches are
adjusted after placement to keep a clear path around the new props. Storage anchors and their markers move together where
needed. Containers have opaque project meshes, solid colliders, and carving
NavMesh obstacles. Completed storage suppresses the corpse's renderers so its
final death pose cannot protrude through a closed door/lid. Removal, invalidation
and disabling the spot restore each renderer's previous visibility.

## Validation

`Tools/prepare_takedown_roster_playback_validation.py` prepares the isolated Unity
project. `TakedownRosterPlaybackValidation.Run` exercises every playable prefab,
each of the three available enemy models, and all nine takedowns through real
Play mode playback. It injects phase drift and a slowed victim, pauses/resumes,
and checks completion, a single mission score, navigation restoration, a stable
fallen corpse, nearby-body discovery, and real pickup/drop after each kill. Test
ownership is local to the isolated process; no account purchases are performed.

`CharacterRosterAlignmentValidation` checks contact, both actor root scales,
planted feet, and repeat stability in disposable preview scenes. The Asawana
enemy catalogue entry has no model asset and cannot be exercised.

`SleeperChokeAlignmentValidation.Run` independently checks neck clearance to
both arm segments, support-hand separation, planted feet, fixed navigation
roots and paused-repeat stability through 101 phases per rig/scale combination.
It covers all eleven players, three available enemy models and four root-scale
combinations. [Detailed results](SleeperChokeAlignment-validation.txt).
An additional 25,212 dense ending samples check head seating, angular steps,
motion continuity, neck length, paused repeats, and complete release before the fall.
The [Ahmed review](SleeperChoke-Ahmed-poses.png) shows phases 0.20, 0.35, 0.55
and 0.78 from front, side and oblique views; weapons are omitted.
The [ending review](SleeperChoke-ending-poses.png) shows phases 0.76, 0.84,
0.90 and 0.96 from the same views.

`Tools/prepare_campaign_body_hiding_validation.py` and
`EvidenceConcealmentValidation.Run` cover real pickup/drop/hide/remove, perception,
aura behavior, interruption and renderer restoration.

For scene placement, request `Library/CampaignConcealers-Plan.request` outside
Play mode. Review `Library/CampaignConcealers/placements.json` and `done.txt`, then
run `python3 Tools/install_campaign_concealers.py`. The installer backs up scenes
and edits only container additions, their references and placement overrides;
it never saves the open editing scene. Run native verification with
`Library/CampaignConcealers-Verify.request`, followed by the existing
`Library/BodyHiding-Verify.request` navigation/interaction check. The planner and
installer are deliberately separate; do not reapply an installed plan.

These checks supplement visual pose inspection. They are not complete mission
or mobile device playthroughs.

## Saved campaign pass

237 containers in 31 mission scenes: 80 office cabinets, 156 supply crates and
one utility locker. All ten PERFORMANCE REVIEW PANIC spots use office cabinets.
Ten removal/interaction anchors received navigation-checked approach repairs
([details](CampaignConcealers-approach-repairs.json)).
Coordinates and source prefab references: [placement manifest](CampaignConcealers-placements.json).

- [Playback report](TakedownRosterPlayback-validation.txt): 297 complete
  execution/pickup/drop sequences, 10,857 phase samples and 42,042 checks at a
  repeatable simulated frame rate. The earlier completion-only playback checks
  missed the looping Default Stab corpse; the current checks cover its fallen
  pose and pickup after every kill ([regression evidence](TakedownCorpseRegression-validation.txt)).
- [Roster contact report](TakedownRosterContacts-validation.txt): 8,316 samples,
  mean target distance 0.121 m, maximum 0.172 m (including body-surface clearance).
- [Sleeper Choke anatomy checks](SleeperChokeAlignment-validation.txt): 13,332 poses
  across 132 rig/scale combinations; maximum error from the intended arm/neck
  clearance 0.0172 m. Both sides of the bent arm enclose the neck.
- [Original event report](StabAnimationEvents-validation.txt): all eleven selectable
  character Animators receive the legacy Stab event.
- [Hide/remove report](BodyConcealment-final-validation.txt): 98 checks, including
  suppression and exact restoration of the stored corpse's renderer visibility.
- [Native pose review](TakedownStabChoke-poses.png): Sleeper Choke (top) and Default
  Stab (bottom) at phases 0.15, 0.30, 0.45, 0.65 and 0.80; preview weapons omitted.

Final saved-scene checks passed for all 237 spots in all 31 scenes:
[physical containers](CampaignConcealers-verification.json),
[navigation and approaches](CampaignConcealers-navigation-verification.json).
The [validation summary](TakedownAndConcealment-validation.txt) records totals and source hashes.
