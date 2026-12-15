Character sizing and takedown contact validation — 2026-12-10

Unity 6000.2.6f2; real imported meshes, humanoid avatars and animation clips in
the disposable project `/private/tmp/lt-ahmed-takedown-validation`.

All eleven playable models and the three available enemy models use a shared
neutral humanoid mesh height. Prefabs use 1.65 units; gameplay fits their visual
hierarchies to 2.97 world units, preserving Ahmed's existing size. This handles
both the older 1.8-scale actor roots and the newer unit-scale Ahmed roots in
PAPER TRAIL PROTOCOL 1/2. Navigation roots, agents and capsules retain their
authored settings. The measurement uses actual baked vertices instead of the
renderers' animation-padded bounds. Gameplay stances still change visible height.

CharacterSelector fits the menu's standing previews to Ahmed's evaluated menu
height, including deferred initialization when the character parent is inactive.
The prefab edits contain only visual scale and floor offsets; authored skeleton
poses, source meshes and avatars are preserved. The editor command
`Tools/Lt Ahmed/Match Roster Heights To Ahmed` evaluates separate sample instances
before saving the visual transforms.

Paired alignment accounts for the enemy visual parent's scale and floor offset.
TakedownContact applies smooth contact windows for all eight supported pairs,
using hand/foot IK and bounded pelvis lowering where needed. The legs retain
their authored foot positions during a lowering adjustment. Each solve is removed
before the next animation evaluation, reapplied during pause, and restored on
completion/cancellation. Explicit custom alignment overrides keep their authored
poses.

Final checks:

- PASS: CharacterScaleValidation.ValidateOnly — 28 prefab fits, 28 gameplay
  actor fits and 11 menu previews. Both actor scales (1 and 1.8), floor placement,
  unchanged navigation/capsule settings and enemy application idempotence checked.
  Log: `/private/tmp/lt-ahmed-character-scale-after.log`.
- PASS: CharacterScaleValidation.ValidateContacts — 3,696 actual contact frames:
  11 players × 3 enemies × 8 takedowns × 7 samples × 2 player root scales.
  Mean distance to target bone centres: 0.393 m before the contact solve,
  0.133 m afterwards; maximum 0.172 m. These distances include clearance for the
  head/neck/chest surface. Foot position, repeated application, frozen Animator
  resampling and restoration of every tracked transform checked.
  Log: `/private/tmp/lt-ahmed-takedown-contacts.log`.
- PASS: CharacterScaleValidation.RunGameplay — 48 full takedown, single-score,
  corpse approach, pickup and drop sequences: Ahmed and Papyrus × all three
  enemies × all eight pairs. Ahmed uses a unit root; Papyrus uses a 1.8 root.
  Pause at sleeper-choke contact and visual cleanup checked.
  Log: `/private/tmp/lt-ahmed-scale-gameplay.log`.
- PASS: Native renders of Ahmed and Papyrus against Taliban in all eight
  contact poses, visually inspected. Previews:
  `/private/tmp/lt-ahmed-contacts-ahmed.png` and
  `/private/tmp/lt-ahmed-contacts-papyrus.png`.
- PASS: Runtime/editor compilation, Python syntax and scoped whitespace checks.
  The ten relevant runtime source files matched their tested fixture copies.

Reproduce by running `python3 Tools/prepare_character_scale_validation.py`, then
launching the printed Unity project with one of the execute methods above.
`CharacterScaleValidation.NormalizeAndValidate` also regenerates the disposable
prefab fits. `CharacterScaleValidation.RenderContacts` produces native previews
when run without `-nographics`.

The available enemy models are Taliban, FaceOff and Bigman. The catalog's Asawana
reference already has no corresponding prefab/source in this checkout, so it
cannot be measured or regenerated here. Runtime selection skips missing models.
These tests use a generated flat NavMesh; complete mission and device playtesting
were not performed. The earlier independent cinematic-grounding limitation is
recorded in `Docs/BodyCollision-validation.txt`.


Update — 2026-12-15

The menu, Deploy, Bundle Shop and paired Shop previews now share the same
neutral-pose mesh measurement as gameplay. Bone-chain estimates and padded
renderer bounds no longer determine character height. All available characters
and enemies use Ahmed's 1.65-unit standing prefab height; presentation scales the
same standing mesh to a shared 2.10-unit target. Gameplay retains its 2.97-unit
world height across 1.0/1.8 actor roots. Crouches, hairstyles and authored poses
still affect the visible silhouette during animation.

Refreshed all available attacker/victim calibration poses. Recalibration retains
cached records for optional models, including the missing Asawana asset, rather
than deleting them. Normalization and calibration use isolated editor preview
scenes, preserving the open mission's objects and settings.

Fresh native checks in the actual Unity project:

- All 11 playable and 3 available enemy prefabs measured at 1.6500 units;
  their common preview fit measured at 2.1000 units with grounded idle feet.
- The real menu height-matching code passed for all 11 characters under both
  1.0 and 1.8 parent scales, including matching floor placement.
- 7,392 real paired-animation contact samples passed: 11 characters × 3 enemies
  × 8 moves × 7 contact-window samples × 4 combinations of player/enemy root
  scales. Mean distance to the target bone centre: 0.133 m; worst: 0.172 m.
  This includes surface clearance; it is not a claim of zero skin penetration
  throughout every animation. Planted feet and repeated paused solves checked.

Report: `Library/CharacterRosterValidation.txt`. To reproduce outside Play mode,
create `Library/CharacterRoster-Apply.request` to normalize prefabs, refresh
calibration and validate. `Library/CharacterRoster-Validate.request` refreshes
calibration and runs the checks without resaving model prefabs. Neither harness
changes inventory or purchases. The earlier 48 complete gameplay sequences above
are historical; this update reran pose/contact and presentation checks, not full
mission or device playthroughs. Asawana still has no source/model asset in this
checkout and cannot be fitted or tested until it is restored.
