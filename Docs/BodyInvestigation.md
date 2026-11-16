# Body evidence and guard investigations

## Existing code path and changes

The previous kill path was `PlayerScript.CompleteAttack` →
`TriggerSound.PlaySound` → `Sounds.MakeSound` → `NPCController.RespondToSound` →
`MoveToSound`/`MonitorSoundPosition`. The sound already held a `Vector3` snapshot;
it did not need a corpse-following Transform. However, responding guards used
chase speed immediately. Patrol occupancy/arrival logic also ran during alert and
combat, and a sound-response coroutine could reset *other* guards to patrol.

The implementation keeps `IHear.RespondToSound`, `TriggerSound.PlaySound`, the
existing range/ability settings, Animator controllers, NavMeshAgents, waypoint
references, execution reservation and carry mechanics. Existing enum values keep
their numbers; Reacting, Inspecting and Searching are appended to `EnemyState`.
The original `NPCcontroller.cs` MonoScript GUID remains unchanged. The additional
`NPCController.Investigation.cs` file extends that same component using a partial
class; do not add another NPC component.

The death event now lives in the once-only `NPCController.Die` path, so deaths
outside `CompleteAttack` also emit the existing sound. The old call in
`CompleteAttack` is removed. Repeated death sound callbacks are deduplicated.
No new audio is needed. Even a missing/already-playing AudioSource does not
suppress the AI's death event. Death emitters default to Suspicious severity,
including existing emitters serialized as Danger. For other sounds, Interesting
means suspicious and Danger means unmistakable; the old three-argument Sound
constructor still works.

## Implemented behaviour

`NPCController.Update` gives movement to exactly one branch: combat, incident
response, or patrol. There are no sound or patrol-idle movement coroutines to wake
up later and override a new destination. Investigations save the original waypoint
index and idle progress, release only this guard's waypoint reservation, and return
to that reachable waypoint. An occupied/unreachable waypoint falls back to another
reachable point in the guard's original array. With no reachable route, the guard
waits and retries every two seconds. Stationary guards return to their original
anchor. Existing random selection within an authored waypoint array is preserved.

| Perceived information | Result |
| --- | --- |
| Suspicious death/noise | Brief orientation, approach a stored incident position, inspect, then search nearby authored points |
| Unmistakable sound | May confirm and recruit responders immediately, according to level mode |
| Visible corpse | Confirm and report the observed position, without requiring a prior noise |
| Ahmed visibly carrying, lifting, dropping, or performing a takedown | Immediate confirmed combat; uncertain reaction/alert countdown is bypassed |
| Ordinary visible Ahmed | Existing `alertDuration` before confirmed combat |
| Lost sight of Ahmed | Investigate the last visible position; never path to his unseen current Transform |
| Empty incident location | Inspect/search locally, then use the level's unresolved-suspicion policy |

Ordinary noise cannot interrupt alert, chase or firing. A new hostile sighting can
interrupt any uncertain response. Player sight uses the existing FieldOfView
range/angle and player detection callback, plus a clear eye-to-player ray check.
Witnessed hostile actions also work without the FOV mesh component. Occlusion is
rechecked before each shot. Weapon damage, rate and execution protection retain
the existing implementations.

Body checks run on staggered intervals (default 0.25 seconds). They use distance,
horizontal angle, and unobstructed rays to hips, spine and head, because dead-body
colliders are disabled by the carry system. Non-humanoid test bodies use a low
root sample. Ordinary environmental cover blocks these rays but never gives a
body a permanent invisible flag. Carried bodies remain evidence; seeing Ahmed
carry one confirms hostility when Ahmed and a body sample are observable; seeing
Ahmed alone does not reveal a corpse hidden from the guard by cover.

The existing GameManager handles mission/UI flow rather than guard coordination.
A `GuardAlertCoordinator` is created automatically per loaded scene. Most levels
therefore default to WiderSearch without scene migration. Add one authored,
enabled coordinator before entering Play mode to override settings for a level.
Do not add a second coordinator in the same scene.

| Coordinator mode | Behaviour |
| --- | --- |
| LocalInvestigation | One incident responder; other hearers briefly orient and retain their duties; no recruited guards |
| NearbyResponse | Limited heard-noise response; confirmation recruits a limited group within `nearbyAlertRadius` |
| WiderSearch (default) | Same investigation-first death noise; confirmation can recruit guards within `widerSearchRadius` |

The response budget is shared across active incidents. Defaults are two sound
responders and four confirmed responders. Unselected hearers still react briefly.
Existing combatants retain combat. Responders reserve distinct, complete-path
positions, separated by the configured spacing or their combined scaled agent
radii plus clearance. The lead can inspect the source; others use nearby authored
points or a small ring of local lookout positions. If no separated reachable
position exists, another guard is not sent there.

During a search, guards visit only their own or the coordinator's inspection
markers within the incident's configured radius. With no suitable markers they
look around locally, rather than inventing a map-wide roaming route. Unreachable
markers are skipped. Each travel leg and the overall search have time limits.

Reports contain incident identity, observed position and whether a carrier was
seen. They never give other guards a live player/body Transform to pursue.
Repeated sight of the same body does not rebroadcast or restart a finished search.
A new witness can react locally; a newly observed relocation or carrier can update
the incident. Confirmation persists until level unload,
even if the body is concealed, disabled or destroyed. Search duration is finite;
persistent knowledge does not mean guards search forever.

Guard death/disable releases its response and waypoint reservations. A temporary
PauseScript disable preserves response ownership and freezes state timers; normal
disable resumes patrol when re-enabled. Body/carry cancellation still follows the
existing restoration path. This AI is local MonoBehaviour AI; no network authority
model was present in the inspected gameplay code, and none was introduced.

## Concealment and minimal scene authoring

1. Leave existing patrol arrays in place. Put two to four empty Transform markers
   near the route, covering a doorway, a short side passage and/or a cover edge.
   Assign them to that guard's `Inspection Points`, or the level coordinator's
   shared list. Keep them on reachable NavMesh and inside the incident search
   radius. These markers are temporary inspection destinations, not patrol changes.
2. Use ordinary cover with solid environmental colliders. Ensure it is included
   in `Evidence Obstruction Mask` (default all layers). A guard rounding that cover
   can discover a body later; a body outside every visited or visible area can
   legitimately remain undiscovered.
3. For a designated storage place, add `BodyHidingSpot` to a separate empty object.
   Its required BoxCollider becomes a trigger. Size the volume to include Ahmed's
   interaction position **and the complete final drop/body footprint**, including
   the character's NavMesh base offset. Do not replace a wall collider with this
   trigger. Interaction Range defaults to 2 m; one spot stores one body.
4. The current carry button shows HIDE when carrying inside an available volume,
   HIDING during its reserved drop, otherwise DROP. It reuses the existing paired
   End clips and movement/combat locks. Only a completed drop with both Ahmed and
   the released body still inside the enabled volume conceals it. An interrupted
   animation, occupied spot, moved actor or removed volume leaves the body visible.
   No trigger-entry or pickup event grants concealment.
5. A stored body releases its carry reservation, hides its existing renderers and
   is excluded from discovery and pickup. Disabling/removing the hiding spot
   restores those renderer states and normal discovery. This implementation does
   not add a separate retrieval interaction. Confirmed incident knowledge remains.

The current takedown/stone disabled styling still follows its existing control
availability. Hiding uses the carry/drop availability; unavailable actions are not
re-enabled by this feature.

## Starting tuning and measured timing

These are **starting points for encounter playtesting**, not a guaranteed cleanup
window. Close guards can see the act immediately, and visible evidence bypasses
an uncertain hearing reaction.

| Guard setting | Initial value |
| --- | --- |
| Reaction Duration | 0.65 s |
| Investigation Speed | 2.6 world m/s |
| Inspection Duration | 2 s per stop |
| Search Duration | 12 s total search |
| Travel Timeout | 20 s per approach/search leg |
| Inspection Radius | 8 m from the incident |
| Body View Distance / Angle | 9 m / 110 degrees |
| Evidence Scan Interval | 0.25 s |
| Heightened Patrol Speed | 1.1 times authored patrol speed; shorter waypoint idle; body view distance grows 20% |

Coordinator starting points: nearby radius 25 m, wider radius 60 m, assignment
radius 8 m, responder spacing 2 m and new observation displacement 2 m. Configure ordinary versus heightened patrol independently after an
unconfirmed or confirmed search. Confirmation memory is retained under either
patrol policy.

Unity measured the actual imported pickup clip as **4.667 s**, playing at the
already-established **1.5x**, so pickup takes approximately **3.111 s**. This
feature does not change any animation speed. The real-animation harness logs the
unchanged drop duration too.

    time after pickup ≈ reaction duration + path length / approach speed − pickup time

The saved AORTIC ARSENAL fixture's closest reachable hearing-range guard pair
(Terrorist (31) / Terrorist (29)) has an **8.150 m NavMesh path**. With the starting
settings: `0.65 + 8.150 / 2.6 − 3.111 ≈ 0.674 s` after pickup. That is little time
for relocation, and the guard could see Ahmed/body before reaching the source.
This is a saved initial-layout sample, not a guarantee across moving patrols.

For each live encounter, select the proposed incident/death location and use
**Tools → Stealth → Measure response to selected incident**. The tool reads the
imported pickup/drop clips, the current carry pickup rate, the actual guards'
Inspector settings and complete NavMesh path lengths. Run with baked navigation
available. The report is an estimate. Agent acceleration/turning can delay arrival; player
interaction delay, carrying and the final drop consume the cleanup budget. Account
for each separately when deciding whether a designated hide is feasible. If sight
occurs earlier, that arrival-based budget does not apply.

Use a mix of cover distance and guard spacing. Preserve deliberately dangerous
close pairs; they should sometimes force Ahmed to leave the body or avoid the
kill. Place occasional inspection markers where moving a body off the obvious
approach can avert confirmation, without adding intersections to every patrol.

## Focused validation

Run:

    python3 Tools/prepare_guard_investigation_validation.py
    /Applications/Unity/Hub/Editor/6000.2.6f2/Unity.app/Contents/MacOS/Unity \
      -batchmode -nographics -job-worker-count 2 \
      -projectPath /private/tmp/lt-ahmed-takedown-validation \
      -executeMethod GuardInvestigationValidation.Run \
      -logFile /private/tmp/lt-ahmed-guard-investigation.log

Recorded results: [BodyInvestigation-validation.txt](BodyInvestigation-validation.txt).
The focused suite passed 47 checks; existing carry and takedown suites passed 74
and 1,180 checks. Runtime results: `/private/tmp/lt-ahmed-guard-investigation-result.txt`.
The fixture uses
actual Unity physics/NavMesh and the real imported carry/drop and takedown clips.
It checks hearing boundaries, fixed sound positions after relocation, default
death severity and duplicate callbacks, unmistakable noise, visual discovery
without audio, ordinary-cover occlusion, all three escalation modes, distinct
response destinations and retained duties, report deduplication/new observations,
unreachable markers, responder death/disable, original-route return, configurable
post-search policy, investigation path restoration after pause, witnessing
pickup/carry/takedown, ordinary-noise combat
priority, interrupted/successful designated hiding, carry ownership and durable
confirmation after hiding. The existing BodyCarryValidation and TakedownValidation
suites remain available on the same isolated project.

The timing menu and complete implementations are in the project; no essential
source files were missing. Scene-specific marker placement, storage-volume fit,
cover readability and mobile performance still require in-level/device playtests.
No gameplay scene or patrol layout is rewritten by this implementation.
