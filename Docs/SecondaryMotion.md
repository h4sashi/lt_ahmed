# Procedural secondary motion

## Project integration

The project uses Unity 6000.2.6f2. `Assets/Resources/PlayableCharacters.asset`
references `Assets/Prefabs/PlayableCharacters/Ahmed.prefab`; the Game_Menu roster
instantiates the same prefab. `CharacterActivator` instantiates the saved catalog
model in gameplay, assigns the existing controller, calls `Animator.Rebind`, fits
the visual to the player capsule, and reparents equipment to the humanoid hand.
Older mission scenes acquire this activator through `PlayerScript.Awake`.
`PlayerFootPlacement` operates in Animator IK; the spring pass runs afterward.
Mission restarts in `GameManager` and `PauseScript` reload the scene.

`PAPER TRAIL PROTOCOL 1` also contains an active `Ahmed Default Visual` instance
of the shared prefab under its existing Ahmed player root, so the new model is
visible before Play mode. Its obsolete unpacked skin is disabled and its missing
mesh/material references are cleared. The existing activator's `characters` list
registers this authored visual for deactivation when the runtime catalog model
spawns. Player scripts, cameras, equipment references, and the controller stay on
their existing objects. Reopen an already loaded scene after external scene edits.

The refreshed Ahmed prefab keeps its GUID and root fileID, so these connections
continue to resolve. Its FBX is `Assets/Model/Ahmed New Models/Ahmed/Ahmed.fbx`.
The new file imports as a valid Mixamo humanoid with one combined body/hair skin.
Its explicit Mixamo mapping prevents Unity's automatic mapper from assigning
hair branches to optional Humanoid slots. Hair bones remain outside the Avatar's
human mapping and retain their original transforms and skin weights.
The old prefab contained serialized evaluated bone rotations and an obsolete
normalization scale; the targeted refresh replaces those with the new import's
original transforms and a 2.2-unit model height. It retains the existing Ahmed
material and player controller. Its mesh bounds include horizontal secondary-motion
padding while retaining the height used by the existing gameplay sizing code.

`LtAhmed.SecondaryMotion.SpringBoneRig` is attached to the visual prefab root.
It only rotates configured secondary bones and restores their cached original
local positions. It never changes the humanoid skeleton, Animator settings or
controller, locomotion, combat, takedown calibration, networking, or mesh weights.
The shared `hair` scalp bone remains fixed under `mixamorig:Head`.

Ahmed's actual hair names differ from the example Hair_L/Hair_R names. The setup
includes all 21 weighted `Bone.*` joints in these ten nonoverlapping chains:

| Chain | Bones in order |
| --- | --- |
| Scalp branch | Bone.001 |
| Strand | Bone.002 → Bone.003 → Bone.004 → Bone.005 |
| Strand | Bone.006 → Bone.007 → Bone.008 |
| Strand | Bone.012 → Bone.013 |
| Shared branch | Bone.014 |
| Shared branch | Bone.015 |
| Strand | Bone.016 |
| Strand | Bone.017 → Bone.018 |
| Strand | Bone.019 → Bone.020 → Bone.021 |
| Strand | Bone.009 → Bone.010 → Bone.011 |

Exported `_end` children supply terminal lengths without requiring animation or
weights on those end markers. A shared branch joint is simulated once, before
its descendant chains.

## Configure a character prefab

Rook's shared prefab also has a `SpringBoneRig`: 54 strand bones in 11 chains
under the fixed `Hair` scalp, using the Locs profile and fitted head/shoulder
collision volumes. Its combined skin has lateral bounds padding and retains its
2.2-unit height and floor. **Tools > Lt Ahmed > Secondary Motion > Set Up Rook
Hair** reapplies the setup without replacing its FBX instance or menu references.
The setup removes Unity's automatic eye mappings for `Bone.015` and `Bone.001`,
keeping those hair bones outside the Humanoid Avatar, and refreshes Rook's
takedown contact calibration after the Avatar changes.

`Tools/prepare_rook_spring_validation.py` prepares an isolated project at
`/private/tmp/lt-ahmed-rook-hair-validation`. Run Unity with `-batchmode -nographics
-projectPath /private/tmp/lt-ahmed-rook-hair-validation -executeMethod
RookSpringBoneValidation.Run`, without `-quit`. The harness checks every strand,
repeated setup, all eight takedowns, and automatic Play-mode simulation. Results
are written to `/private/tmp/lt-ahmed-rook-hair-result.txt`; working scenes and
PlayerPrefs are not changed.

Dial's replacement uses the same shared-prefab integration: 33 strand bones in
nine chains below its fixed `Hair` scalp, the Locs profile, and head/shoulder
collision volumes. **Tools > Lt Ahmed > Secondary Motion > Set Up Dial Hair**
clears the previous FBX's saved pose overrides while retaining its nested instance,
restores the existing Dial material and gameplay controller, normalizes its bounds,
and recalibrates Dial's eight takedowns. Its explicit Avatar mapping retains the
real `Left_Eye` and `Right_Eye` bones and excludes hair from Humanoid ownership.

Prepare Dial's isolated fixture with `Tools/prepare_dial_spring_validation.py` and
run Unity with `-batchmode -projectPath /private/tmp/lt-ahmed-dial-hair-validation
-executeMethod DialSpringBoneValidation.Run`, without `-quit`. It validates the
catalog/menu identities, all strands, all eight takedowns, automatic Play-mode
motion, reactivation, and respawn. With graphics enabled it also renders a full-body
preview and an updated roster portrait. Results are written to
`/private/tmp/lt-ahmed-dial-hair-result.txt`. Transfer the checked Dial prefab,
model metadata, and portrait; merge only Dial's calibration entries.

Kairo and Kenji use **Tools > Lt Ahmed > Secondary Motion > Set Up Kairo Model
and Hair** and **Set Up Kenji Model and Hair**. Kairo has 22 `Bone*` strand joints
in seven chains directly below Head. Kenji has 38 strand joints in twelve chains
below a fixed `Hair` scalp; its shared `plug_01` branch is simulated only once.
Both use the Locs profile, fitted head/shoulder volumes, padded mesh bounds, and
2.2-unit normalized visuals. Their original prefab and nested FBX identities are
retained, old evaluated-pose overrides are cleared, and their eight takedown
contacts are recalibrated individually after Avatar changes.

`Tools/prepare_kairo_kenji_validation.py` creates the combined isolated fixture at
`/private/tmp/lt-ahmed-kairo-kenji-validation`. Run Unity with `-batchmode
-projectPath /private/tmp/lt-ahmed-kairo-kenji-validation -executeMethod
KairoKenjiReplacementValidation.Run`, without `-quit`. It checks all hair joints,
branch ownership, humanoid pose preservation across all sixteen character/takedown
combinations, automatic Play-mode motion, reactivation, respawn, and native previews
and portraits. It also exercises the real `CharacterActivator` with lightweight
stand-ins for unrelated player/equipment scripts: character switching, visible boot
grounding after scale, Animator handoff, and weapon parenting/scale. Working scenes
and saved selections are not changed. Transfer only these two characters' outputs
and merge only their calibration entries.

Octane's replacement has 37 strand joints in eight chains beneath its fixed `Hair`
scalp. **Tools > Lt Ahmed > Secondary Motion > Set Up Octane Model and Hair**
clears the old FBX pose overrides, retains its prefab and menu Animator identities,
restores the Octane material and player controller, normalizes the visual to 2.2
units, fits head/shoulder volumes, and refreshes all eight takedown calibrations.
It uses the Locs profile and keeps scalp/strand joints outside the Humanoid mapping.
The roster portrait also reflects the replacement model.

`Tools/prepare_octane_validation.py` prepares `/private/tmp/lt-ahmed-octane-validation`.
Run Unity with `-batchmode -projectPath /private/tmp/lt-ahmed-octane-validation
-executeMethod OctaneReplacementValidation.Run`, without `-quit`. It checks repeated
setup, every strand, body-pose preservation, all eight contact/foot calibrations,
Play-mode movement, reactivation, respawn, grounding, and weapon attachment using
the real activator with lightweight player/equipment stand-ins. Graphics-enabled
runs also create a textured preview and roster portrait. Transfer only Octane's
prefab, FBX metadata, and portrait; merge only its calibration entries. Results:
`Docs/OctaneReplacement-validation.txt`.

1. Select the character FBX. In **Rig**, use **Humanoid**, a valid Avatar, and
   disable **Optimize Game Objects** so weighted secondary transforms remain
   accessible. Keep the hair bones under Head and their original skin weights;
   the combined skin needs no separation. In **Configure Avatar**, verify that
   no hair/accessory bones were guessed as optional eyes or jaw. Apply importer changes.
2. Open the **visual model prefab** in Prefab Mode. Add **Lt Ahmed > Secondary
   Motion > Spring Bone Rig** to the root that contains the model hierarchy.
   Use one rig component for that visual hierarchy.
3. Assign the model's **Animator** and the visual prefab root as **Motion Root**.
   Motion Root must move with the character. The gameplay parent may subsequently
   scale or position the visual; the first simulation frame resets after that fit.
4. Press **Discover Hair Chains Under Head** for Hair*, Ponytail*, Locs*, or
   Ahmed's `hair/Bone.*` hierarchy. Discovery replaces the component's chain list;
   it is an explicit authoring action and supports Undo. It splits branches so a
   shared transform is listed once. The button initially assigns the Locs profile.
5. For other accessories, or names outside those patterns, expand **Chains** and
   add entries manually. Assign a profile and list each chain's transforms in
   root-to-tip order. Each subsequent bone must be a **direct child** of the
   preceding bone. Never list Head, Neck, shoulders, other humanoid joints, or
   their ancestors. Do not share a bone between chains or rig components.
   For `Hair_L_01 → Hair_L_02` and `Hair_R_01 → Hair_R_02`, create two entries.
   Split a branching Ponytail tree into chains with each joint owned once.
6. Set **Tip Offset** for the last bone if it has no single child. The vector is
   in that bone's local space, including its direction and length. When a last
   bone has one child, that child's original local position supplies the tip
   instead. For shared branch joints, aim the offset at the shared child origin.
7. Assign one of the profiles in `Assets/SecondaryMotion/Profiles`. Duplicate a
   profile for character-specific tuning, or use **Create > Lt Ahmed > Secondary
   Motion > Physics Profile**. A profile may be shared by multiple chains; edits
   affect every chain using it and take effect live.
8. Optionally press **Fit Optional Head / Shoulder Volumes**. This replaces the
   volume list with a head sphere and shoulder capsule estimated from the Avatar.
   Select the prefab root and enable Scene-view **Gizmos**. Adjust the anchors,
   local endpoints, and radii against the actual skin. Equal endpoints produce
   a sphere; different endpoints produce a capsule. Disable an entry or clear
   the list to remove collisions. These are mathematical visual constraints,
   not Unity Collider/Rigidbody components, so they do not affect gameplay.
9. Tune **Teleport Distance**, **Teleport Angle**, and **Reset After Seconds**.
   Defaults reset for a translation over 2 world units in one frame, a rotation
   over 100 degrees, scale changes, or a frame over 0.2 seconds. A zero distance
   or angle disables that particular threshold. Set thresholds above ordinary
   locomotion and below the warps used in your game.
10. Configure **Distance LOD**. Assign **LOD Observer** when using a custom camera
    or preview. Otherwise the component caches Camera.main, retrying once per
    second if no camera exists. Without an observer it uses full simulation.
    Defaults: full nearby, batched 30 Hz updates beyond 15 units, rest pose/sleep
    beyond 35 units. Zero distances disable the respective threshold. Waking or
    changing tiers resets velocity. Choose max substeps sufficient for the
    desired update interval (`simulationHz / reducedHz`, plus frame-time margin).
    When slow frames exceed that budget, the rig runs the allowed fixed steps
    and drops excess time while preserving particle history. Motion can slow
    under sustained load, but does not repeatedly snap to rest. Frames longer
    than **Reset After Seconds** still reset safely after a stall.
11. Save the prefab. Test idle, running, stopping, turns, teleports, deactivation,
    replacement, and both distance boundaries in Play mode. Cyan gizmos show
    bone links/tip radii, yellow shows collision volumes, green shows simulated
    particles, and **Draw Angle Limits** shows the allowed cones. Runtime chain
    list edits require **Rebuild After Configuration Changes**. Save configuration
    changes outside Play mode to retain them.

Ahmed is already configured. To repeat only its model refresh after another FBX
replacement, use **Tools > Lt Ahmed > Secondary Motion > Refresh Ahmed Model and
Hair**. This deliberately reconstructs Ahmed's nested FBX visual and strand
configuration; preserve any custom additions before rerunning it. It does not
save or rebuild scenes, other characters, portraits, or the catalog. Existing
static portrait artwork is retained; the live menu preview uses the new model.
The refresh also checks Ahmed's takedown calibration against the FBX dependency
hash and regenerates stale contact measurements. For alignment-only updates, use
**Tools > Combat > Calibrate Ahmed Takedowns**; it preserves other characters' poses.

## Physics profiles

These are starting values, with metre-scale gravity and thickness in visual-root
local units. Tune against the actual weights and accessory shape.

| Profile | Stiffness (s⁻²) | Damping (s⁻¹) | Inertia | Gravity Y (m/s²) | Max angle | Radius |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Locs | 160 | 12 | 0.70 | -1.5 | 25° | 0.012 |
| Ponytail | 65 | 6 | 0.90 | -3 | 55° | 0.018 |
| Scarf | 35 | 5 | 0.95 | -2 | 70° | 0.020 |
| TacticalAccessory | 240 | 16 | 0.50 | -4 | 20° | 0.015 |

Higher stiffness returns toward the authored rest pose faster. Damping removes
velocity. Inertia 1 retains world-space momentum when the anchor moves or turns;
0 carries particles with the anchor. Gravity is world-space acceleration. Angle
limits are measured relative to each joint's original local rotation transformed
by its current parent, preserving the authored twist and segment lengths.

The solver uses fixed 120 Hz Verlet substeps with exponential damping and a
bounded backlog. It projects each tip onto its segment-length sphere and angle
cone, then iterates sphere/capsule separation against the whole segment. Bone
positions are never stretched. Extreme hitches/backlogs reset rather than
integrating one large unstable step. Prefer uniform positive character scale;
nonuniform scale introduces shear that rotation-only bones cannot fully cancel.

Listed secondary bones are owned by this component and use their **original
rest poses**, including when Animator culling skips a frame. Do not also keyframe
or procedurally drive those same joints. The body and Head continue to animate
normally. `LateUpdate` at execution order 10000 follows normal Animator/IK and
the project's earlier procedural passes. It also works when the Animator uses
fixed or unscaled evaluation; the latter uses unscaled delta time. With scaled
time paused, the last solved local pose is held. A manual late driver can call
`Simulate(deltaTime)` with the component disabled; do not also let LateUpdate run.

Place collision volumes **inside** the visible head/shoulders with strand roots
outside them. Embedded fixed anchors, overlapping volumes, or a cone too narrow
to escape may make constraints incompatible. Length and angle take precedence
in that situation; adjust the volume or angle. This solver provides secondary
bone collisions, not continuous collision detection, self-collision, cloth, or
triangle-level body collision.

## Reset lifecycle and local simulation

Instantiation, character activation, deactivation, and application pause request
a reset. Rest-pose particles are seeded after the next Animator evaluation, so
`CharacterActivator` can finish Rebind and model normalization first. Scene-reload
respawns and catalog character replacements therefore receive fresh simulation
without modifying their existing systems. Reusing a pooled model through
SetActive also resets it. Teleports/large turns and scale changes reset
automatically.

For a future in-place respawn that neither moves nor disables the character,
call `ResetSimulation()` on its SpringBoneRig after relocating/rebinding it.
The Inspector context menu exposes the same reset. Replacing the actual skeleton
on a retained component requires assigning its new chain references and calling
`Rebuild()`; a changed Avatar suspends simulation until this explicit rebuild.

No network state or authority check is used. Each rendered character simulates
independently on each client, including remote models. Do not synchronize these
extra transforms through a NetworkTransform or other bone replication mechanism.
Particle arrays, validation sets, and ordering are allocated only during Rebuild.
The steady simulation path uses cached transforms and indexed arrays, with no
LINQ, physics queries, hierarchy searches, coroutines, or per-frame managed
allocations. Camera lookup is throttled and does not gather scene objects.

## Verification

The native harness uses the real Ahmed FBX, existing controller, generated prefab,
and synthetic chains for numerical isolation:

```sh
python3 Tools/prepare_spring_bone_validation.py
/Applications/Unity/Hub/Editor/6000.2.6f2/Unity.app/Contents/MacOS/Unity \
  -batchmode -nographics -projectPath /private/tmp/lt-ahmed-spring-validation \
  -executeMethod SpringBoneValidation.Run \
  -logFile /private/tmp/lt-ahmed-spring-validation.log
```

Results are written to `/private/tmp/lt-ahmed-spring-result.txt`. The fixture is
isolated: refreshing or testing it does not save the working project's scenes.
Tests cover prefab references/skin/avatar, unique chains, real Play-mode update
ordering and lifecycle, inertia/gravity/settling, angular/length/rest constraints,
sphere/capsule contact, reset triggers, distance tiers, pause, frame-rate agreement,
and managed allocations after warmup.

For the scene-specific visibility regression, run
`python3 Tools/prepare_paper_trail_visual_validation.py`, then use the same Unity
command with `-executeMethod PaperTrailAhmedVisualValidation.Run`. Results are in
`/private/tmp/lt-ahmed-paper-trail-result.txt`. This inspects the saved scene
without saving it and tests the real CharacterActivator in a separate player
fixture. Unrelated level dependencies and player gameplay are omitted from that
fixture. It verifies current mesh/material/bone references, dimensions/layers,
the authored fallback, and exactly one visible model after startup/replacement.

Unity references: [execution order](https://docs.unity.cn/6000.1/Documentation/Manual/execution-order.html)
and [Rig import settings](https://docs.unity.cn/6000.1/Documentation/Manual/FBXImporter-Rig.html).
