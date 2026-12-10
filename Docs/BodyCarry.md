# Carrying dead enemies

The **CARRY** button appears beside camera zoom only when the player is near an
accessible dead enemy. It hides when the player walks away or the body becomes
unavailable. While holding a body, it stays visible as **DROP**, including after
moving away from the pickup location. The action follows gameplay HUD visibility.
Tap **CARRY** to lift the body, use the existing camera-relative joystick to move,
and tap **DROP** to put the body down.

Pickup measures distance and reachability at the fallen body's animated hips,
instead of the navigation root left at the kill location. Ahmed turns toward the
body and begins lifting from his current position; pickup no longer warps him to
the animation pack's fixed starting position. The opening hip position is
preserved and blends into shoulder support as the lift progresses.

Both actors play the matching `Paired_Stealth_CarryBody` clips:

1. `Start_Att` / `Start_Vic`: play at 1.5× speed, shortening the movement lock by
   one third. Both actors finish the complete lift before carrying begins.
2. `WalkForward_Att` / `WalkForward_Vic`: joystick movement, capped at 2 m/s.
3. `IdleLoop_Att` / `IdleLoop_Vic`: standing still while carrying.
4. `End_Att` / `End_Vic`: movement is locked until the drop finishes.

Idle and walk use pose-blended loops and 0.24-second crossfades in both directions.
Movement speed is filtered to prevent rapid state switching from small joystick
or obstacle fluctuations. Walk playback eases with travel speed for both actors.
They share animation phase and facing; the corpse follows the player without
navigation avoidance separating it.
Pickup and drop retain the animation pack's grounded placements. Once lifted,
the enemy's abdomen stays supported by the player's animated shoulder line,
including torso clearance. This uses world-space bones rather than a fixed gap
between character roots, so resized and nested playable rigs remain attached.
The attachment eases in during the lift and out as the body is lowered, with
zero acceleration at the easing endpoints to soften the handoffs.
The Start and End imports do not loop. Dropped bodies hold the final End pose and
can be picked up again. The player's selected weapon and legacy knife/kunai objects
are hidden during pickup and drop, then restored to their previous visibility.
Pause retains the hidden state; cancellation restores it. Carry idle and walking
use the weapon's normal visibility.

`PlayerScript` automatically installs `BodyCarry`, including in existing scenes.
The HUD button is created at runtime beside the button wired to that player's
`CameraZoom.ExecuteZoom`. No per-scene migration is required. The separate
`Resources/CarryBodyPlayer` and `CarryBodyEnemy` controllers reference the eight
imported clips. The active playable character supplies its own humanoid Animator;
its original controller is restored after carrying.

During Play mode, **Player → Body Carry** exposes **Pickup Range** (3.2 m),
**Pickup Animation Speed** (1.5×),
**Move Speed** (2 m/s), **Blend Duration** (0.24 s), and an optional **Body Offset**
in the player's facing space. Add BodyCarry in Edit mode to author overrides in a
scene or prefab. Joystick speed settings can further lower the carrying speed.
Pickup and drop offsets can also be tuned for a custom animation rig.
Walls, unreachable NavMesh positions, living enemies and already reserved bodies
are excluded from pickup.

**Carry Camera → Enable Carry Camera** is on by default. The shared takedown
camera frames both characters only during pickup and drop. Finishing pickup
returns to the normal player camera for both walking and carry idle, including
manual orbit and zoom. Pressing **DROP** starts a fresh cinematic at the current
location. Both cinematics use the existing wall and overhead fallback checks.
**Carry Camera Angle** selects the view; **Standard** uses the takedown side view.
The Player's existing **Takedown Camera** component supplies framing, lens,
obstruction and return-blend settings. It is added automatically if missing.

Both character see-through silhouette passes remain disabled for the entire
carry sequence, including walking, idle and pause. Normal opaque rendering stays
active. Completing or cancelling the carry restores each pass's prior state.

Enemy GameObjects stay active after death instead of disappearing after seven
seconds. Their AI, navigation, FOV and combat colliders remain disabled. Loot,
minimap updates, waypoint release and kill scoring still run once. Carrying does
not make the enemy alive or award more kills.

`BodyCollision` is installed automatically when execution starts or death is
committed. It sweeps collision spheres at the animated torso, head, hands, feet
and limb joints, correcting the body's root when the animation would cross solid
scenery. This includes Reverse DDT's displacement inside the skeleton, even
though Animator root motion is disabled. Overlap correction handles floor and
wall contacts. The grounded corpse keeps separate kinematic body colliders and
holds its fallen pose without a dynamic ragdoll drifting away. Triggers and
living characters do not obstruct this correction. Collision is suspended while
carried or stored in a hiding spot and resumes after an ordinary drop.

Pause/resume freezes both clips and retains the body. Disabling the player outside
pause, player death, removing the body or unloading the scene releases the pair and
restores control. Pause temporarily hands the view to the pause camera; resume
restores a pickup/drop shot only if that animation is still running. Resuming
while walking or idle keeps the normal camera. Drop, cancellation, death and body
removal restore the gameplay camera and its saved zoom. Takedowns remain blocked
while holding a body. Legacy click-to-move scenes can pick up and drop
bodies; movement while carrying uses the joystick control mode.

Run `python3 Tools/prepare_body_carry_validation.py`, then launch the isolated
project with Unity 6000.2.6f2, `-batchmode -nographics -projectPath
/private/tmp/lt-ahmed-takedown-validation -executeMethod BodyCarryValidation.RunAll
-logFile /private/tmp/lt-ahmed-carry-validation.log`.
Results: `/private/tmp/lt-ahmed-carry-result.txt`. The fixture uses real humanoid
animations, NavMesh, joystick pointer events, a real takedown, the runtime HUD,
all eleven playable models and the current insurgent rig. Omit `-nographics` to
render carry and drop previews into `/private/tmp/lt-ahmed-carry-*.png`.
Use `-executeMethod BodyCarryValidation.RunCamera` for carry-camera movement,
framing, looping, obstruction, pause, cancellation and gameplay-return checks
against both Cinemachine gameplay and a direct orbit with a nested playable rig.
Camera results: `/private/tmp/lt-ahmed-carry-camera-result.txt`.
Use `-executeMethod BodyCarryValidation.RunCollision` for real Reverse DDT wall
collision, fast displacement across a thin wall, floor clearance, resting body
stability, pickup from four sides without player warps, opening hip continuity,
shoulder support, and collision suspension/restoration on carry/drop. Results:
`/private/tmp/lt-ahmed-body-collision-result.txt`.
Device touch feel and detailed hand contact still benefit from an in-scene playtest.

The corpse collision and pickup update passed **556 carry/roster/collision checks**
and **88 evidence/concealment checks**. The broader takedown suite also exposed a
grounded-camera failure that reproduces with the new collision component disabled;
see [BodyCollision-validation.txt](BodyCollision-validation.txt) for logs and source hashes.
