# Body discovery and carry-compatible investigation timing

This extends the existing fixed-position investigation and patrol-resumption pass.
The complete runtime change is in `Assets/Scripts/NPCcontroller.cs`. Existing
MonoScript GUID, serialized references, public execution/carry APIs, patrol arrays
and previous enum values are preserved. `ReactingToSound` is appended as value 8.
No animation, audio, prefab, scene or patrol-layout asset is changed.

## Response behavior

Suspicious sound follows:

`ReactingToSound → SoundDetected (approach) → Inspecting → optional local stops → ReturningToPatrol`

The guard stops, turns toward the stored sound position, and waits the configured
reaction period before requesting its approach path. The original sound position
is never replaced by the corpse's moving Transform. Investigation has its own
movement speed and uses the existing walking blend (`Speed = 0.34`). This replaces
the previous use of chase speed/running blend for investigation; no clips,
controllers, pickup speeds or animation lengths are edited.

Seeing Ahmed attack, pick up, carry or drop still takes priority through the
existing FieldOfView callback and action flags, bypassing the sound reaction and
uncertain alert countdown. The existing player FOV samples every 0.2 seconds;
“immediate” means on the next perception/update, without waiting for the sound
reaction timer. Ordinary visible Ahmed retains the existing alert policy.
Noise cannot interrupt alert, chase or firing.

Seeing an exposed corpse is new evidence and bypasses the sound-only delay. A
local discovery can therefore interrupt reaction or redirect an approach to a
newly observed body position. Moving an unseen body does not provide that evidence.
The last observed position is a snapshot too, so guards do not track bodies through
walls. Repeated views of a stationary body do not restart inspection. A directly
observed relocation of at least 2 world units is new local evidence.

## Visual body perception

The existing `NPCController.DeadBodies` registry supplies candidates, including
bodies the guard never heard. Death caches hips, chest and head Transforms, which
continue to animate/move during carrying. Each candidate sample must be inside
the configured three-dimensional range and horizontal viewing angle, with a clear
eye-to-sample ray. Thus a low fallen body is not excluded merely because the guard
is standing above it. One unobstructed sample is enough to recognize a body.

Corpse hitboxes remain disabled as required by the existing carry system. Sight
checks do not require hitting those colliders: they test for intervening solid
colliders. They ignore triggers, this guard and the observed corpse. Other solid
objects, including environmental cover and other actors, can obscure the samples.
Body perception has independent range/angle settings; it does not expand the
player's existing FOV settings.

The guard exposes these local hooks:

```csharp
public event System.Action<NPCController, Vector3> BodyDiscovered;
public NPCController LastDiscoveredBody { get; private set; }
public Vector3 LastBodyDiscoveryPosition { get; private set; }
```

Subscribe on the observing guard and unsubscribe when the consumer is disabled.
The event arguments are the recognized body's identity and observed world-position
snapshot. Fields are set and local investigation begins before the callback.
The callback still fires if no complete approach path exists. It fires once for
first discovery and again for a sufficiently relocated body that is actually seen.
No subscriber is required. Body discovery itself creates no global alarm or
shared incident knowledge. Confirmed player sightings can separately recruit one
nearby guard; see [NearbyGuardAlerts.md](NearbyGuardAlerts.md). Existing combat takes priority and defers body scans until the
guard is no longer alerting/chasing/firing.

## Exact integration and Inspector setup

1. Open the project in Unity **6000.2.6f2**, keeping `NPCcontroller.cs` and its
   original `.meta` in place. Let Unity compile. Keep existing `NPCController`,
   `NavMeshAgent`, `Animator`, `Weapon`, minimap/icon references, `TriggerSound`
   AudioSource/clip/range and waypoint arrays. Do not add another controller.
2. The following values are **playtest starting points**, not promised safety:

   | NPC Controller field | Starting value |
   | --- | --- |
   | Investigation / Reaction Duration | 1.25 seconds |
   | Investigation / Investigation Speed | 2 world units/second |
   | Investigation / Inspection Duration | 2 seconds per stop |
   | Investigation / Investigation Travel Timeout | 20 seconds per travel leg |
   | Investigation / Destination Sample Radius | 2 world units |
   | Investigation / Inspection Points | Empty initially; optional markers below |
   | Investigation / Inspection Radius | 8 world units from the incident |
   | Investigation / Max Inspection Points | 3 additional stops |
   | Body Perception / Perception Origin | None uses the humanoid head automatically |
   | Body Perception / Fallback Eye Height | 1.5 local units, scaled by guard height |
   | Body Perception / Body View Distance | 9 world units |
   | Body Perception / Body View Angle | 110 degrees horizontally |
   | Body Perception / Body Obstruction Mask | Everything initially |
   | Body Perception / Body Scan Interval | 0.3 seconds |

   Existing serialized inspection/travel/sample settings retain their authored
   values. New fields use their initializers. Check prefab and scene overrides
   when tuning. `Body View Distance = 0` disables body perception for diagnostics;
   `Reaction Duration = 0` restores immediate sound approaches.
3. Give walls and cover normal solid colliders and include their layers in **Body
   Obstruction Mask**. Trigger-only cover cannot block these rays. Keep the
   existing player FieldOfView target layer/obstacle mask configured too.
4. An optional **Perception Origin** can be an empty child at the guard's eyes.
   If unassigned/destroyed, the cached humanoid head is used; without a valid head,
   the guard root plus Fallback Eye Height is used. Without humanoid corpse bones,
   a low root sample is used. Missing/destroyed/inactive bodies are skipped.
5. Keep the existing baked NavMesh, guard agent type/area mask, and reachable
   original waypoints. No rebake is needed just for this code change. Newly placed
   markers must be close enough to their intended walkable surface for Destination
   Sample Radius. Avoid a sample radius that can project onto unrelated floors.

No new body component, corpse collider, audio clip, animation or discovery volume
is required. Existing required Animator/Weapon/UI references remain required.

## Minimal inspection-point authoring

For an encounter that needs more coverage, create **two to four empty GameObjects**
near the likely incident, such as a doorway, a short side passage or a cover edge.
Position them on reachable NavMesh and assign their Transforms to that guard's
**Inspection Points** array in the desired visit order. Leave the existing
**Waypoints** array alone. These markers need no component or collider.

The guard inspects the incident first, then visits at most Max Inspection Points
additional markers whose positions are within Inspection Radius of that incident.
Arrival triggers the configured stationary inspection period, with a slow yaw
sweep using the agent's angular speed capped at 90 degrees/second. Perception
continues during approach, reaction, inspection and route return. Marker rotation
is not used; marker position and surrounding cover determine what becomes visible.

An empty or missing array gives the original single-location investigation and
return. Null, disabled, distant or unreachable markers are skipped. Each marker
entry is attempted once per incident. A marker removed after its leg starts leaves
that leg's stored destination intact; subsequent destroyed references are skipped.
A path that becomes invalid or exceeds the leg timeout advances to another marker,
then returns to patrol when there are none left. Arrival is never inferred from an
invalid/empty path. Pause/resume reconstructs the *current* leg rather than sending
the guard back to the original incident.

The interrupted patrol waypoint/index and elapsed idle progress remain frozen.
Return still prefers that reachable, unoccupied waypoint, with a reachable fallback
from the same original array. If the whole route is unavailable it waits and
retries every two seconds. Execution/death retain the previous cleanup behavior.
Bodies outside all visited/visible areas can remain undiscovered. There is no
map-wide route generation or coordinated search.

## Measured pickup and encounter tuning

The actual imported `Paired_Stealth_CarryBody_Start_Att` clip is **4.667 seconds**.
The existing `BodyCarry.pickupAnimationSpeed` is **1.5×**, giving approximately
**3.111 seconds** for pickup. Those animation settings are unchanged. The existing phase-completion threshold
is normalized time 0.995; a real-animation integration run observed 3.097 seconds
for pickup, close to the full-clip estimate.

The saved AORTIC ARSENAL fixture's closest reachable hearing-range guard pair,
**Terrorist (31) / Terrorist (29)**, has an **8.150 m complete NavMesh path**.
With the starting reaction/speed:

`available time after pickup ≈ 1.25 + 8.150 / 2 − 3.111 ≈ 2.214 seconds`

| Approach path | Estimated time remaining after pickup |
| --- | --- |
| 1 m | −1.361 s: guard can arrive during pickup |
| 4 m | 0.139 s: essentially no relocation margin |
| 8.150 m measured pair | 2.214 s |
| 12 m | 4.139 s |

These estimates assume pickup starts at the sound event. Subtract the player's
interaction delay. Acceleration, turning and avoidance affect travel; stopping
distance can shorten arrival relative to the full-path estimate. Carrying
distance and the unchanged drop animation consume further time. Visible killing,
a visible corpse or a visible carrier can pre-empt the sound delay/arrival estimate.
A positive number is not a guaranteed safe window, and intentionally dangerous
close pairs remain dangerous.

Use **Tools → Stealth → Measure Selected Incident Response** during Play mode:
select an existing enemy/child with a parent `TriggerSound`. The read-only editor
tool uses the current pickup rate, real imported clip length, hearing collider
range, each guard's settings and complete NavMesh path lengths. It reports estimated
arrival and time after pickup, flags travel beyond the timeout, and changes no
scene data. Recheck at several patrol phases; the saved initial layout is only one
sample. Choose nearby cover/inspection markers through encounter playtesting,
without requiring intersections in every patrol route.

A separate 8 m sound-only integration fixture ran the actual takedown, pickup,
and carrying clips alongside a responding guard. Pickup finished in **3.097 s**;
the guard arrived **2.234 s later**, during which Ahmed physically relocated the
carried body **3.966 m**. Visual pre-emption was disabled to isolate this timing
check. This validates a usable interval for that fixture, not an encounter-wide
escape guarantee.

## Mobile workload and checks

Each guard scans the existing body registry at a staggered interval, not every
frame. Already observed stationary bodies are skipped. Distance/angle checks run
before up to three non-allocating rays per unrecognized/relocated body. Humanoid
sample Transforms are cached at death. A fixed 16-hit ray buffer is conservative
when saturated. Existing combat defers scans. No runtime scene-wide search was
added; the timing menu's scene query runs only when invoked in the editor.
Navigation paths are requested on state/leg changes or recovery, not every frame
while approaching a sound or marker. Existing combat navigation is preserved.

Prepare and run the disposable test fixture:

```sh
python3 Tools/prepare_patrol_investigation_validation.py
/Applications/Unity/Hub/Editor/6000.2.6f2/Unity.app/Contents/MacOS/Unity \
  -batchmode -nographics -job-worker-count 2 \
  -projectPath /private/tmp/lt-ahmed-patrol-investigation-validation \
  -executeMethod BodyDiscoveryValidation.Run \
  -logFile /private/tmp/lt-ahmed-body-discovery.log
```

Also run `PatrolInvestigationValidation.Run`, `BodyCarryValidation.Run` and
`TakedownValidation.Run` in separate invocations against that project. The previous
patrol regression explicitly disables optional body perception/reaction to isolate
its original contract; the new suite exercises these features enabled.

Repeat in an authored encounter/device:

| Check | Expected result |
| --- | --- |
| Unheard exposed corpse inside range/cone | Local BodyDiscovered event and approach without sound delay |
| Corpse behind solid cover, outside angle or beyond range | No discovery; later genuine visibility can reveal it |
| Move a corpse while unseen | Existing sound/last-observed destination remains fixed |
| Leave the body somewhere outside all visited/visible areas | It can remain undiscovered |
| Hear a suspicious sound while patrolling | Stop/orient, approach at configured speed, inspect and return |
| Witness killing during reaction | Immediate combat response through existing FOV cadence |
| Add two local markers around cover | Finite detour can expose nearby evidence, then route return |
| Remove/block a marker or leave the array empty | Skip/recover without an exception or invalid movement command |
| Pick up and carry during a plausible response | Compare actual pickup finish, guard arrival and distance to cover |
| Pause during a marker approach | Resume toward that marker's stored position |

Headless NavMesh/physics and real-animation integration checks support the tuning;
cover readability, encounter difficulty and mobile frame cost still require
in-level/device playtests. No global alert or concealment system is introduced.

## Recorded validation

Unity passed **35 new discovery/timing checks**, **32 prior patrol checks**,
**74 carry checks** and **1,180 takedown checks**. C# compilation, fixture Python
syntax and `git diff --check` passed. The tested runtime/editor source matches the
workspace byte for byte. See [BodyDiscovery-validation.txt](BodyDiscovery-validation.txt)
for individual checks, measured timing and log paths.
