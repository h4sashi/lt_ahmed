# Paired takedowns and cinematic camera

Select **Player → Player Script → Paired Takedowns → Enable Paired Takedowns**.
See [TakedownSceneSetup.md](TakedownSceneSetup.md) for the current per-scene camera
prerequisites and validation.

- **On:** the selected or randomly chosen enabled pair plays its matching attacker
  and victim clips together. Joystick controls require a manual TAKEDOWN tap;
  legacy click-to-move controls approach the target from behind.
- **Off:** optional moves are unavailable; Default Stab still plays the paired neck stab.

In both cases the **Player attacks and the enemy dies**. The Player enters the
chosen paired attacker state, then returns to `Idle`. The enemy
enters the matching victim state and holds its fallen pose. The takedown has no transition to
the Player's Death state. PlayerHealth ignores incoming damage while a committed
melee attack is running; ordinary damage resumes afterwards.

During paired takedowns and the original stab attack, `TakedownSilhouettes` temporarily disables the `PlayerHidden` and `EnemyHidden` URP Render Objects features across the configured graphics qualities. Both characters retain their normal materials and depth shading, with no see-through color overlay. The previous feature states return on completion, cancellation, target removal, or Player destruction. Pausing keeps the overlays suppressed until the attack resumes and ends.

Both variants begin when the Player is inside the rear attack cone and within horizontal melee range of the enemy. Range accounts for the actors' scaled navigation radii plus `Melee Contact Tolerance`, and is capped by `killDistance`. It does not require reaching an exact point behind a moving enemy. `Max Attack Height Difference` allows character roots at different heights while excluding separate floors. Enemies without waypoints can remain stationary and still be executed. Clicking a child hitbox resolves its parent NPCController.

The master option is enabled in all 29 gameplay scenes in `Assets/Scenes`.
Individual entries retain their scene selections. It can also be changed at
runtime through `PlayerScript.enablePairedTakedowns`; a change takes effect on
the next attack.

`Takedown Offset` sets the attacker's position relative to the victim's facing direction, in metres. Negative Z places the attacker behind the victim. The default is `(0, 0, -0.7)`; adjust this for different character proportions. `Takedown Sfx` accepts an optional AudioSource. The existing enemy death sound/noise notification still runs once on completion.

Both shared animator controllers include a `Takedown` bool. The combat code enters the paired states at time zero together and waits for both animations to finish. Both imported break-neck clips have looping disabled. Victims retain the final fallen pose instead of playing another death animation.

During either melee attack, `PlayerScript.IsAttacking` blocks movement input, and `NPCController.IsBeingExecuted` reserves the victim and blocks AI, hearing responses, shooting, and Rampage speed changes. Enemy death releases the waypoint, enables the existing loot/minimap death component, and disables navigation/FOV/all enemy hitboxes. The visible corpse remains active for the [body carry system](BodyCarry.md). Score and mission completion run once through the existing ScoreSystem.

Disabling Player, removing the victim, or interrupting a paired animation cancels the attack without awarding a kill and releases the victim. Missing animation states or an unsafe contact position reject the attack before either actor is reserved.

The enemy drops its rifle as soon as either melee execution starts. The rifle falls under gravity with its own collider and stays on the floor independently of the corpse, including when the body is carried or removed. It cannot fire or follow the enemy's aim while dropped. Cancelling an execution restores the surviving enemy's original weapon attachment, scale, collider settings and layers. Pausing freezes the drop with the rest of gameplay.

The existing PauseScript calls `SetCombatPaused(true)` before disabling Player and `SetCombatPaused(false)` after re-enabling both agents. This suspends the attack during the pause-camera transition and resumes it afterwards. Custom pause integrations should use the same calls.

## Cinematic camera

Paired takedowns use `TakedownCamera` on the Player across levels. **Automatic** selects a low side view, or a moderately elevated view for Head Stomp. The opening eases inward by 20% of the framing distance, then pulls back by 15% during the final third before a 0.4-second return to the live gameplay camera. Both actors and the accumulated animation envelope remain framed in grounded shots. `Opening Pullback`, `Finishing Pullback`, and `Orbit Degrees` tune this movement.

Solid floors remain part of camera collision detection. Short, upward-facing surface contacts beside tracked feet or falling hands are tolerated for the rigs' navigation base offsets; walls, ceilings, and distant floor intersections still obstruct visibility. If the requested grounded views are blocked, or a live camera becomes obstructed, the camera first tries a straight-down shot, then steep 82° and 72° views that can clear an overhead beam. Overhead candidates stay below roofs, require physical lens clearance, and must reveal both actors. The fallback frames their current animated positions instead of retaining empty space from an earlier pose near a wall. It keeps its overhead direction while viable, including through pause/resume, and suppresses the orbit. `TakedownCamera.IsOverheadFallback` reports this state.

If overhead space is unavailable, the solver searches for another unobstructed angle. Confined shots hold a stable direction and zoom, and restrict movement to available space. An unsafe relocation cuts directly to the clear pose; entry and return also cut if their transition would cross solid geometry. If every cinematic view is blocked, the gameplay view retains control without interrupting combat. Camera placement cannot reveal body parts that the animation has moved fully inside solid scenery.

Invisible `TriggerEvent` volumes do not obstruct cinematic placement, even in older levels where their colliders have `Is Trigger` off. AORTIC ARSENAL has four such volumes under `CAMERA SYSTEM/CameraTriggerParent`, including one approximately 76 × 23 × 61 metres; previously, overlapping these boxes rejected all camera positions inside them. The filter leaves the colliders and their camera, lighting, and enemy activation events unchanged. Event objects with visible geometry, and ordinary wall/container colliders without `TriggerEvent`, remain obstructions.

**Player Top (Zoomed)** deliberately retains the gameplay camera's overhead orientation; select **Automatic** or **Standard** for a grounded shot. **Player Front** retains its explicit front-facing framing. The shared script changes apply without resaving each level.

## In-scene checks

1. With the option enabled, click `Terrorist (31)`: both characters should stop, face the same direction, and complete one break-neck animation. Check hand/neck alignment and tune the offset for the scene's character rigs if needed.
2. Confirm one score increment, normal loot/minimap updates, hidden enemy FOV, and restored Player movement. The corpse should stay down until removal.
3. Disable the option and attack another enemy: confirm the existing stab/death animations, sound, and score.
4. Pause/resume during an execution; confirm it resumes without a premature kill. Try rapid clicks and Rampage during an execution; confirm no movement or animation interruption.
5. Disable Player during an execution; confirm the enemy resumes and no score is awarded.
6. In open space with a solid floor, try each paired takedown: the camera should leave the overhead view, ease inward, pull back, and return to gameplay. Beside walls, confirm that an obstructed shot switches overhead when there is clear space above the pair. Under a low ceiling, confirm that the camera stays below the roof or uses another clear angle. Check the return path too. Explicit Player Top remains overhead by design.

## Automated validation

Run `python3 Tools/prepare_takedown_validation.py`, then run the Unity batch command it prints. This prepares an isolated project in `/private/tmp/lt-ahmed-takedown-validation` using the real combat scripts, PlayerHealth, ScoreSystem, controllers and imported animations. Menu, health-bar and floating-text UI dependencies are stand-ins; this does not replace visual testing of the current scene's character rigs.

Use `-executeMethod TakedownValidation.RunWeaponDrop` for focused weapon-drop checks: both melee variants, scaled attachments, gravity and floor contact, pause, corpse movement/removal, cancellation and immediate retry. Results use the same takedown result file below.

The harness checks both attack modes, synchronized playback for a slowed victim, navigation locks, duplicate attacks, score/mission completion, death cleanup, cancellation/retry, target removal, missing-state fallback, pause-menu transitions, and navigation into attacks against moving enemies. It also checks suppression and restoration of both silhouette passes, previously disabled effects, and overlapping executions using real URP Render Objects features in a headless fixture. Rear-approach regressions use the scene's 1.8 character scale, 0.5 agent radii and different character root heights. It also checks that the Player never enters Death, lethal incoming damage is ignored during an attack, stabbing starts from Idle, enemies without waypoints work, and child-hitbox clicks resolve correctly. Camera regressions sample all eight pairs over a solid floor at scales 1 and 1.8 with the scene's negative navigation base offset, and check the push-in/pullback, open and obstructed return paths, corridors, low ceilings, rooms, and invisible solid event volumes. Results are written to `/private/tmp/lt-ahmed-takedown-result.txt`.

The preparation script also prints an `AorticCameraValidation.Run` command. This reconstructs the level's 152 exported collision shapes using their real source meshes, projects all 27 enemy locations onto the level's baked NavMesh using real NavMeshAgents, and checks all eight camera entries and sampled animation poses. It asserts that each execution enters the cinematic and that active camera poses stay outside physical geometry, reports overhead recovery and any later safe fallbacks, and checks camera release after destroying its victim. Results and individual cases are written to `/private/tmp/lt-ahmed-aortic-camera-result.txt` and `/private/tmp/lt-ahmed-aortic-camera-cases.csv`. The snapshot is `Tools/Fixtures/AorticArsenalCamera.json`; **Tools → Combat → Export Camera Scene Geometry** captures the currently loaded scene to `/private/tmp/lt-ahmed-takedown-scene.json` without saving or changing the scene.

Default Stab and the current full roster checks are documented in
[Takedown contact and physical concealment](TakedownAndConcealmentFixes.md).
