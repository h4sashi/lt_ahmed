# Optional break-neck takedown

Select **Player → Player Script → Optional Break Neck Takedown → Enable Break Neck Takedown**.

- **On:** clicking an enemy approaches from behind, then plays `Ninja_Sneak_Attack_BreakNeck_Attacker` and `Ninja_Sneak_Attack_BreakNeck_Victim` together.
- **Off:** the existing `Stab` / `Death` flow runs with `stabAnimationDuration`.

In both cases the **Player attacks and the enemy dies**. The Player enters `Ninja_Sneak_Attack_BreakNeck_Attacker` or `Stabbing`, then returns to `Idle`. The targeted enemy enters `Ninja_Sneak_Attack_BreakNeck_Victim` or `Death`. The takedown has no transition to the Player's Death state. PlayerHealth ignores incoming damage while a committed melee attack is running; ordinary damage resumes afterwards.

During paired takedowns and the original stab attack, `TakedownSilhouettes` temporarily disables the `PlayerHidden` and `EnemyHidden` URP Render Objects features across the configured graphics qualities. Both characters retain their normal materials and depth shading, with no see-through color overlay. The previous feature states return on completion, cancellation, target removal, or Player destruction. Pausing keeps the overlays suppressed until the attack resumes and ends.

Both variants begin when the Player is inside the rear attack cone and within horizontal melee range of the enemy. Range accounts for the actors' scaled navigation radii plus `Melee Contact Tolerance`, and is capped by `killDistance`. It does not require reaching an exact point behind a moving enemy. `Max Attack Height Difference` allows character roots at different heights while excluding separate floors. Enemies without waypoints can remain stationary and still be executed. Clicking a child hitbox resolves its parent NPCController.

The option is enabled on Player in `Assets/Scenes/GHOSTS & GEARS.unity`. Other scenes default to off. It can also be changed at runtime through `PlayerScript.enableBreakNeckTakedown`; a change takes effect on the next attack.

`Takedown Offset` sets the attacker's position relative to the victim's facing direction, in metres. Negative Z places the attacker behind the victim. The default is `(0, 0, -0.7)`; adjust this for different character proportions. `Takedown Sfx` accepts an optional AudioSource. The existing enemy death sound/noise notification still runs once on completion.

Both shared animator controllers include a `Takedown` bool. The combat code enters the paired states at time zero together and waits for both animations to finish. Both imported break-neck clips have looping disabled. Victims retain the final fallen pose instead of playing another death animation.

During either melee attack, `PlayerScript.IsAttacking` blocks movement input, and `NPCController.IsBeingExecuted` reserves the victim and blocks AI, hearing responses, shooting, and Rampage speed changes. Enemy death releases the waypoint, enables the existing loot/minimap death component, disables navigation/FOV/all enemy hitboxes, and schedules removal after seven game seconds. Score and mission completion run once through the existing ScoreSystem.

Disabling Player, removing the victim, or interrupting a paired animation cancels the attack without awarding a kill and releases the victim. Missing paired animation states or an unsafe alignment point fall back to the existing stab.

The existing PauseScript calls `SetCombatPaused(true)` before disabling Player and `SetCombatPaused(false)` after re-enabling both agents. This suspends the attack during the pause-camera transition and resumes it afterwards. Custom pause integrations should use the same calls.

## In-scene checks

1. With the option enabled, click `Terrorist (31)`: both characters should stop, face the same direction, and complete one break-neck animation. Check hand/neck alignment and tune the offset for the scene's character rigs if needed.
2. Confirm one score increment, normal loot/minimap updates, hidden enemy FOV, and restored Player movement. The corpse should stay down until removal.
3. Disable the option and attack another enemy: confirm the existing stab/death animations, sound, and score.
4. Pause/resume during an execution; confirm it resumes without a premature kill. Try rapid clicks and Rampage during an execution; confirm no movement or animation interruption.
5. Disable Player during an execution; confirm the enemy resumes and no score is awarded.

## Automated validation

Run `python3 Tools/prepare_takedown_validation.py`, then run the Unity batch command it prints. This prepares an isolated project in `/private/tmp/lt-ahmed-takedown-validation` using the real combat scripts, PlayerHealth, ScoreSystem, controllers and imported animations. Menu, health-bar and floating-text UI dependencies are stand-ins; this does not replace visual testing of the current scene's character rigs.

The harness checks both attack modes, synchronized playback for a slowed victim, navigation locks, duplicate attacks, score/mission completion, death cleanup, cancellation/retry, target removal, missing-state fallback, pause-menu transitions, and navigation into attacks against moving enemies. It also checks suppression and restoration of both silhouette passes, previously disabled effects, and overlapping executions using real URP Render Objects features in a headless fixture. Rear-approach regressions use the scene's 1.8 character scale, 0.5 agent radii and different character root heights. It also checks that the Player never enters Death, lethal incoming damage is ignored during an attack, stabbing starts from Idle, enemies without waypoints work, and child-hitbox clicks resolve correctly. Results are written to `/private/tmp/lt-ahmed-takedown-result.txt`.
