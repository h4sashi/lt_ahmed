# Death hearing and interruptible patrols

Current coordinated escalation extends this original behaviour. See
[GuardCoordination.md](GuardCoordination.md) for setup, defaults and current
verification; the descriptions and results below record the earlier local phase.

This documents the first pass. The current extension and updated settings are in
[BodyDiscovery.md](BodyDiscovery.md); it adds reaction timing, local body perception
and optional inspection points while retaining this patrol-resumption behavior.

This pass changes only `Assets/Scripts/NPCcontroller.cs`. That file contains the
complete modified `NPCController` component. Its MonoScript `.meta` GUID, existing
serialized fields, waypoint arrays, audio references, Animator parameters, carry
reservation API and execution API are retained. No component needs replacing.
No essential source scripts were missing.

## Inspected death-to-movement path

1. `PlayerScript.CompleteAttack` calls `NPCController.CompleteExecution` to complete
   a successful kill. That calls the once-only `NPCController.Die` cleanup.
2. Back in `CompleteAttack`, the existing killed branch calls the victim's
   `TriggerSound.PlaySound`, then awards its score.
3. `TriggerSound` plays its assigned AudioSource and constructs
   `new Sound(transform.position, soundRange, soundType)`.
4. `Assets/GamePlay/AI Hearing/Sounds.cs` calls `Physics.OverlapSphere` at that
   position/range, then invokes `IHear.RespondToSound` on each matching collider.
5. Previously, `NPCController.RespondToSound` accepted `Interesting`, entered
   `SoundDetected`, and called `MoveToSound`. `MonitorSoundPosition` waited for
   arrival or eight seconds, and called `AssignPatrolStateToOthers`, which could
   reset other guards even during combat. After arrival it waited ten seconds.
   Separately, waypoint arrival/idle updates also ran during alert and combat.

The existing `Sound.pos` was already a readonly `Vector3`, not a corpse Transform.
The new receiver explicitly retains that snapshot in `investigationPosition`.
Both `Interesting` (the existing Terrorist prefab value) and legacy `Danger`
emitters now produce investigation. Neither category confirms a body or Ahmed's
location. `Default` remains ignored. The sound dispatch, hearing proximity check,
AudioSource, death timing, range modifiers and score/carry/death flow are unchanged.
As before, `TriggerSound.PlaySound` suppresses its event while its source is already
playing; this pass does not change that emitter behavior.

## Minimal state flow

`Patrol/Idle → SoundDetected → Inspecting → ReturningToPatrol → Patrol/Idle`

`SoundDetected` is reused for approaching the stored position. `Inspecting` and
`ReturningToPatrol` are appended to the enum, preserving all previous numeric
values. `Update` dispatches exactly one active behavior. Patrol arrival, waypoint
selection and idle progress run only in `Patrol`; the public `PatrolToDestination`
also rejects calls from other states. The two old sound/patrol-idle coroutines are
removed so they cannot wake during another behavior. There is no shared guard
coordination or body perception system.

The current waypoint/index and elapsed waypoint idle time stay frozen during an
investigation. The guard releases only its own waypoint reservation. After a
brief inspection it tries to reach that waypoint again. If unavailable or
unreachable, it selects another reachable unoccupied waypoint from its original
array. Ordinary patrol keeps its existing random waypoint selection within that
array; this change does not reorder or connect authored routes. A guard with no
waypoints returns to its original stationary anchor.

Destinations are sampled using the agent's type and area mask, then require a
complete path. Arrival checks remaining path distance and actual proximity to the
sampled destination; an empty/failed path does not mean arrival. An invalid or
stalled approach returns to the route. If the whole route is unavailable, the
guard waits and retries every two seconds. A stalled return tries another point;
no valid point leaves it waiting for the route to become available.

The existing FOV range/angle/obstacle checks still supply `DetectedPlayer`.
Ordinary visible Ahmed interrupts investigation through the existing alert delay.
If that same visible Ahmed is attacking or has an active pickup/carry/drop,
existing `PlayerScript.IsAttacking`/`IsCarryingBody` flags take priority and skip the
uncertain delay. Merely having an action flag does not make an unseen Ahmed
visible. Alert, chase and firing reject noise. Weapon damage and fire rate use the
existing Weapon implementation. This pass retains the existing combat target and
chase policy; it does not implement a new lost-sight system.

Death clears the response, stops coroutines/navigation, releases its own waypoint
and retains the existing body registry/carry path. Execution reservation still
stops movement; cancellation returns the guard to its route. Pause/resume rebuilds
a discarded investigation/return/patrol path, without resampling a moving body.

## Integration and Inspector

1. Open the existing project in Unity **6000.2.6f2** and allow script compilation.
   Use the modified `NPCcontroller.cs` in place; keep its existing `.meta` file.
   Do not add a second controller or an additional movement component.
2. On each existing enemy prefab/instance, keep all current `NPCController`,
   `NavMeshAgent`, `Weapon`, `Animator`, minimap, icon and waypoint assignments.
   Keep the existing `TriggerSound.Source` death AudioSource and clip. The existing
   Terrorist prefab uses `Interesting` with `Sound Range = 18.5`; keep authored
   scene overrides and StealthAbility range modifiers.
3. The only new settings appear under **NPC Controller → Investigation**:

   | Field | Default | Meaning |
   | --- | --- | --- |
   | Inspection Duration | 2 seconds | Stationary inspection after arriving |
   | Investigation Travel Timeout | 20 seconds | Maximum approach/return leg time |
   | Destination Sample Radius | 2 world units | Maximum projection distance onto navigation |

   Investigation reuses existing `chaseSpeed` and animation blend `0.67`; route
   return uses existing `patrolSpeed` and blend `0.34`. No audio or animation asset
   needs assigning. Runtime state/index/idle flags should not be edited manually.
4. Confirm that the existing NavMesh is baked for each guard's agent type, agents
   start on it, and route points are within the sample radius of its walkable
   surface. A sample radius should cover the authored vertical offset, without
   spanning unrelated floors. No rebake is necessary solely for this code change.
5. Keep the existing `FieldOfView` on the guard, its Player target layer and
   obstacle mask. `Sounds.MakeSound` resolves `IHear` on each overlapped collider
   GameObject, so preserve the current collider/controller placement. Hearing uses
   collider overlap, not strict center-to-center distance or line of sight.

## Checks

Run the disposable fixture without changing the open project's scenes/settings:

```sh
python3 Tools/prepare_patrol_investigation_validation.py
/Applications/Unity/Hub/Editor/6000.2.6f2/Unity.app/Contents/MacOS/Unity \
  -batchmode -nographics -job-worker-count 2 \
  -projectPath /private/tmp/lt-ahmed-patrol-investigation-validation \
  -executeMethod PatrolInvestigationValidation.Run \
  -logFile /private/tmp/lt-ahmed-patrol-investigation.log
```

The focused harness uses real Unity NavMesh/physics, the real FOV callback and the
existing death AudioSource dispatch. It checks range boundaries, moving the body
before arrival, exclusive movement, physical route rejoin, retained idle progress,
unreachable sound/route points, route retry, timeouts, pause, combat priority,
execution cancellation and death. Existing real-animation carry and takedown
regressions can run against the same project using `BodyCarryValidation.Run` and
`TakedownValidation.Run` respectively.

In an authored level, repeat these checks in Play mode:

| Check | Expected result |
| --- | --- |
| Kill within hearing range and beyond another guard's collider overlap | Only hearers investigate; no global patrol reset |
| Pick up and move the corpse behind cover before arrival | The guard still approaches the original sound location |
| Wait at an empty sound location | Inspect briefly, then return to the interrupted route point |
| Interrupt a guard during waypoint dwell | Resume remaining dwell after physically returning |
| Interrupt while far from the route; observe `agent.destination` and `enemyState` | No waypoint destination/index changes during investigation or inspection |
| Block the saved route point or place the sound on a disconnected island | Reject partial/invalid paths; use the original route's reachable fallback |
| Temporarily occupy every return point | Wait safely; resume when a point becomes available |
| Show Ahmed attacking/picking up/carrying/dropping inside unobstructed FOV | Hostile action pre-empts investigation; noise cannot pull combatants away |
| Kill an investigating guard or cancel its takedown | Death stays immobile and carryable; cancellation restores the route |
| Pause and resume during approach/inspection/return | Resume the same state; movement rebuilds its path if needed |

Headless tests cannot establish authored encounter feel, cover readability or
mobile performance. Scene/device checks remain appropriate. Body discovery,
coordinated searching and concealment are deliberately outside this pass.

## Recorded result

Unity 6000.2.6f2 passed **32 investigation checks**, **74 existing carry checks**
and **1,180 existing takedown checks**. The focused checks include scaled agents
with negative and positive base offsets. The fixture's controller source matches
the workspace script byte for byte. See
[PatrolInvestigation-validation.txt](PatrolInvestigation-validation.txt) for the
recorded checks and log paths. Gameplay/editor compilation, Python syntax and
`git diff --check` passed.
