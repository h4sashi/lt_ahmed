# Coordinated guard alerts and searches

The runtime implementation is `Assets/Scripts/GuardAlertCoordinator.cs`, integrated
through the original `NPCcontroller.cs`. The component stays in its original
file because Unity partial-component import requires an exact filename match.
Keep the existing NPC component and its MonoScript GUID. There is one movement
state machine; the coordinator reserves jobs and never commands an agent itself.

## Preserved behaviour

Unconfirmed Interesting and legacy Danger sounds retain the existing
`TriggerSound.PlaySound -> Sounds.MakeSound -> IHear.RespondToSound` path, collider
hearing range, reaction delay, investigation speed, and position snapshot. Hearing
alone neither confirms a body nor recruits guards outside hearing range. Multiple
hearers can independently investigate the original noise. Confirmed response-group
limits apply after visual confirmation, not to this original sound-only behaviour.
Ordinary non-death calls retain audio-overlap suppression. A dead guard now emits
one logical death sound independently of an already-playing or unassigned
AudioSource. The kill path still emits from `PlayerScript.CompleteAttack`, not
every kind of death. See [HearingTroubleshooting.md](HearingTroubleshooting.md).

Patrol arrays, saved waypoint/idle progress, stationary anchors, complete-path
checks, travel timeouts, execution reservations, carry animations, and hiding
storage/removal remain in place. Ordinary cover occludes body sight samples; only
successful storage in an authored `BodyHidingSpot` grants designated concealment.
Hiding or destroying evidence does not delete knowledge of its prior observation.
Player combat continues to require the existing perception callback. Lost-sight
movement uses the last observed position, not Ahmed's unseen current Transform.

## Setup

Open the project in Unity 6000.2.6f2 and allow scripts to import. Keep the existing
NPC components, script metadata and assigned references. No scene migration is required. A scene-local coordinator is created when its
first guard starts. Its default is **Wider Search**. To override a particular
level, add exactly one enabled **Guard Alert Coordinator** component to a root
object in that gameplay scene before entering Play mode. Additive scenes have
separate coordinators and do not exchange guards or reports. Do not create a
second coordinator after the automatic one has already been created in Play mode.
A disabled authored coordinator suppresses shared responses and preserves local
body investigation. Change escalation mode before the encounter, not mid-search.

| Setting | Default | Behaviour |
| --- | --- | --- |
| Escalation | WiderSearch | LocalInvestigation uses the witness only; NearbyResponse recruits within the witness's existing Nearby Alert Radius; WiderSearch uses the wider radius |
| Wider Search Radius | 60 m | Distance from the reporting guard's observed report origin; no guard is teleported |
| Max Responders | 4 | Total concurrent reserved search jobs across the scene |
| Max Responders Per Incident | 3 | Leaves room for a simultaneous incident; LocalInvestigation always caps at one |
| Search Duration | 30 s | Shared, finite episode including travel; starts when the first job is assigned, never extended by repeated or changed active reports |
| Body Revisit Interval | 8 s | Delay after the lead's first body inspection before circulation starts, then between returns to the heard position; uses complete paths and reserved spacing |
| Pending Incident Duration | 30 s | Maximum wait for an available responder; memory survives queue expiry |
| Post Search Behaviour | HeightenedPatrol | NormalPatrol restores the authored route/speed; heightened uses the settings below |
| Heightened Patrol Duration | 30 s | Finite extra vigilance after a completed confirmed search |
| Assignment Radius | 8 m | Maximum incident-to-marker distance, also bounds fallback local lookouts |
| Responder Spacing | 2 m | Minimum reserved destination separation; scaled agent radii/stopping distances may require more |
| Observation Displacement | 2 m | Global deduplication threshold; the existing local observer also requires a 2 m observed relocation |
| Path Query Budget | 32 | Maximum path queries per coordinator tick/report dispatch |

In Play mode, select the coordinator to see the runtime incident/report counts and
each active responder's incident, revision, job and reserved position.

Keep the existing guard's **Nearby Alert Radius**. Zero suppresses that guard's
outgoing confirmed player assistance in either recruitment mode. Body witnesses
can still inspect locally; NearbyResponse uses that radius for body recruits too.
A confirmed combatant keeps fighting and does not consume a search job. A recruit
that enters combat consumes its incident's participant slot, preventing assistance
from becoming a relay chain. Death, execution and failed travel free reservations.

Assign coordinator **Inspection Points** and **Watched Exits**, or retain guards'
existing local Inspection Points. Use empty Transforms on reachable NavMesh within
Assignment Radius of the proposed incident. An exit's forward (blue Z) direction
sets the watch direction after arrival. These are response markers, never patrol
waypoints. Lead responders inspect the observed incident; others prefer an exit,
an inspection marker, or one of eight bounded local lookout positions. Every
accepted stop requires a complete path and separation from all reserved jobs,
including other incidents. Fewer responders are used when no suitable stop exists.

Local mode retains the guard's existing finite inspection route and uses Search
Duration as a maximum. Nearby/wider responders travel to their reserved stop,
then inspect/look around or watch their exit until the shared deadline. The lead
body inspector periodically checks a nearby reachable point and returns to the
original heard death-sound position. If the body was found elsewhere, the first
return goes to that original sound position. Exit watchers retain their posts. Existing
per-leg Investigation Travel Timeout can fail a job earlier. The remaining search
time limits replacement responders too.

On **NPC Controller -> Heightened Patrol**, defaults are 1.1x authored patrol speed,
0.5x waypoint dwell time, and 1.2x body viewing distance. These reuse navigation,
waypoint idle timing and staggered body perception; they do not reveal Ahmed or
increase weapon damage. Existing player FOV range/angle is unchanged. Speed is
restored when heightened time expires. Ordinary patrol arrays remain unchanged.

## Body-found feedback on the main HUD

`ObjectivePresentation` automatically creates a separate `GuardAlertPresentation`
notice beside the existing objective panel, using the imported Lt. Ahmed panel,
reticle, accent artwork and TMP fonts. No scene or prefab migration is required in
scenes using this presenter. Mission orders retain their own text, animation and
visibility. The incident notice does not intercept touches. It stays below the
objective and uses the same parent canvas, scaling and pause visibility.

Only accepted, deduplicated **Body** observations activate **BODY FOUND**. Hearing
alone does not display it. The notice shows the actual shared search time remaining
(or **GUARDS RESPONDING** while queued) and tells Ahmed to break sightlines, leave
the area or remain concealed. It then shows **GUARDS ON ALERT** during heightened
patrol and briefly **SEARCH ENDED / INCIDENT STILL KNOWN**, with guidance to proceed
carefully. Multiple incidents share the notice; the timer shows the longest active
body-search deadline. The countdown is not a guarantee of safety: guards can still
see Ahmed, and the incident remains known. Repeat reports do not replay the notice.
The UI reads small scene-local summaries at 5 Hz and has no static subscriptions.
Legacy scenes without `ObjectivePresentation` need that existing HUD presenter
configured to receive this notice.

`TriggerSound` now optionally tags an actual dead guard's emitted sound with its
runtime identity. Only guards reached by the existing hearing dispatch contribute
that sound-position snapshot. No body is confirmed at this step. Later visual
confirmation can associate the incident with the first heard position. Moving,
hiding or destroying the body, or another sound from that subject, cannot move it.
If nobody heard the death, the first observed body position is the circulation
origin. No live body or unseen player Transform is used.

Circulation applies to the lead body inspector in Nearby/Wider Search. Its timer
starts after the guard reaches and inspects its first assignment, so travel time
does not consume the revisit window. It alternates reachable local checks with
returns to the heard position roughly every eight seconds (travel and inspection
can delay them). After checking the heard position, it begins the local leg
immediately and schedules the next return. Circulation stays within the original
finite search and does not add an endless patrol detour after the search. Failed
candidate destinations are skipped without stealing another guard's stop.
Confirmed hostile activity ends ordinary body circulation; combat keeps its
existing priority. LocalInvestigation preserves
its authored finite inspection route and can finish before the 30-second maximum.
A designer-authored coordinator retains its serialized Search Duration, so set it
to **30** if it was explicitly configured to 12. Automatic coordinators use 30.

## Knowledge, priority and lifecycle

Reports are `GuardIncident` value observations: subject ID, evidence kind, observed
position and sample time. IDs are runtime identities, not save-game IDs. The
coordinator merges evidence kinds for one subject. Identified-player, takedown and
carrier reports about Ahmed share his identity; an observed carried body can add
a carrier fact to its body incident too. It never follows a shared live target.
Each observer retains its own read-only evidence records and existing events.

Repeated stationary observations from any witness neither create a new alarm nor
restart a finished search. An observed relocation or newly seen evidence kind
updates the revision. Occupied responders keep their current travel leg; the
incident inspector can take the newer snapshot after inspecting its old stop.
Exit watchers and responders assigned to another incident keep their jobs. An
active episode is never prolonged by observation spam. Meaningful evidence after
completion may open a fresh bounded episode. Pending simultaneous incidents wait
for budget; an unavailable incident can expire without forcing unrelated guards
away from their duties. Knowledge still persists for this scene's lifetime.

Direct player perception/combat and execution outrank search jobs; confirmed
search jobs outrank ordinary noises. Jobs are released on death, disable,
execution, failed/stalled paths, agent removal from NavMesh and coordinator
teardown. Failed guards are excluded from that incident until new evidence arrives.
Other available guards may replace them on the coordinator's bounded retry.
Destroyed bodies/markers cannot invalidate value destinations. If geometry becomes
blocked, existing complete-path/timeout handling releases the assignment.

`PauseScript` marks investigation pause before disabling agents/components, and
clears it after reenabling them. This freezes the shared deadline through camera
transitions as well as `Time.timeScale == 0`, retaining reservations. A normal
disable releases a coordinated reservation and rejoins patrol when reenabled.
Custom pause systems must call `SetInvestigationPaused(true/false)` in the same
order. The existing noncoordinated agent-disable path restoration remains intact.

No networked AI authority layer was found in the gameplay scripts. The AI remains
local MonoBehaviour AI; this change introduces no RPCs, ownership changes or
network synchronization. A future networked port needs explicit server gating.

## Mobile costs and remaining tuning

No new per-frame scene searches or physics scans are introduced by coordination.
The HUD adds three images and three TMP labels, refreshing at most five times per
second while active; circulation adds bounded path validation once per scheduled
leg and reuses the existing NPC movement state machine.
It uses the existing enabled-guard registry. Small shared timers advance each frame. Assignment validation runs every 0.5 s,
and recruitment retries at most every 2 s per incident. Candidate retries advance
past unreachable guards instead of repeatedly exhausting the budget on the same
nearest set. Path queries are budgeted and
candidate/path storage is reused. Each accepted job additionally uses the NPC
controller's existing destination validation when movement starts; the screening
budget is not a total cap on every agent path request in a frame. Body scans retain their existing staggered
interval (default 0.3 s) and conservative nonalloc ray buffer. Heightened range can
increase the number of body samples that pass the cheap distance test. The
hearing dispatcher allocates an overlap array and a small per-event listener set
so multiple child/trigger hitboxes notify each listener once. This occurs per
sound, with no added per-frame physics scan. Hearing includes all layers and
trigger colliders explicitly and resolves listeners in their parent hierarchy. The existing FieldOfView
mesh also raycasts every frame (up to 1024 segments plus edge refinement), while
its 0.2 s player scan allocates an overlap array. Profile these existing costs
alongside peak coordination; they have not been retuned in this pass.

Incident memory grows with distinct subjects until scene unload, intentionally
retaining hidden/destroyed evidence. Candidate sorting scales with available guard
count; separate accepted reports can each use their path budget, so several new
incidents in one frame can still create a spike. Profile peak kill/report bursts
and long crowded levels on target phones before raising group sizes. No device
performance result or frame-time target is claimed here.

Tune reaction/travel/carry windows in actual encounters using the existing
**Tools -> Stealth -> Measure Selected Incident Response** in Play mode. Estimate:
`reaction + NavMesh path length / investigation speed - actual pickup duration`.
Include acceleration, turns, first possible visual exposure, carrying, and the
final drop/hide animation. Close encounters can intentionally leave no safe cleanup
window. No animation rate or authored patrol placement is changed by coordination.

## Reproducible automated checks

Prepare a disposable project (the open game's scenes/settings are not rewritten):

```sh
python3 Tools/prepare_patrol_investigation_validation.py
```

Run each method in a separate Unity process, after the prior process exits:

```sh
/Applications/Unity/Hub/Editor/6000.2.6f2/Unity.app/Contents/MacOS/Unity \
  -batchmode -nographics -job-worker-count 2 \
  -projectPath /private/tmp/lt-ahmed-patrol-investigation-validation \
  -executeMethod GuardCoordinationValidation.Run \
  -logFile /private/tmp/lt-ahmed-guard-coordination.log
```

Other methods: `PatrolInvestigationValidation.Run`, `BodyDiscoveryValidation.Run`,
`NearbyGuardAlertValidation.Run`, `EvidenceConcealmentValidation.Run`,
`NpcScriptImportValidation.Run`, `BodyCarryValidation.Run`, `TakedownValidation.Run`.
Also run `ObjectivePresentationValidation.Run` for mission-HUD handoffs. Omit
`-nographics` in the coordination suite to render the imported HUD preview.
The old local suites explicitly configure local/normal policy; the nearest-helper
suite configures NearbyResponse with one responder. Their original assertions
remain, while the new suite tests default wider coordination. See
[BodyDiscoveryFeedback-validation.txt](BodyDiscoveryFeedback-validation.txt) for the
current 30-second search/HUD follow-up results. The earlier coordination-only run
is recorded in [GuardCoordination-validation.txt](GuardCoordination-validation.txt). Historical documents' counts are not new
verification of the current code.

## Latest hearing follow-up

The hearing delivery fix passed **156 focused native Unity checks**, including
13 hearing failure/priority checks, 38 body-perception checks, 32 patrol/hearing
checks and 73 coordinator/HUD checks in headless mode. The empty perception-origin
head-to-body sightline and physical ground approach were verified. See
[HearingTroubleshooting.md](HearingTroubleshooting.md) and
[HearingTroubleshooting-validation.txt](HearingTroubleshooting-validation.txt).

## Latest circulation timing follow-up

The lead inspector now starts its eight-second revisit cadence after physically
reaching and inspecting its first assignment. After inspecting the original heard
position, it takes a nearby leg immediately and schedules the next return, making
repeat visits more likely within the finite search. The native coordinator/HUD
suite passed **73 checks**, including the first and later return to the immutable
sound origin. Log: `/private/tmp/lt-ahmed-circulation-validation.log`; result:
`/private/tmp/lt-ahmed-guard-coordination-result.txt`. Scene-dependent pacing still
needs a Play Mode check with the level's baked NavMesh and actual guard spacing.

## Earlier HUD follow-up result

The body-found HUD, circulation, and 30-second-search follow-up passed **1,549 native
Unity checks** across nine suites, including 74 coordination/HUD and 32 objective
presentation checks. See [BodyDiscoveryFeedback.md](BodyDiscoveryFeedback.md) for
setup and focused playtest steps, and [BodyDiscoveryFeedback-validation.txt](BodyDiscoveryFeedback-validation.txt)
for the actual run results and source comparisons.

## Earlier integration baseline

Before the body-found HUD follow-up, the native integration run passed **1,482 checks**: 39 coordination, 88 evidence and
concealment, 8 component/prefab serialization, 32 patrol/hearing, 35 visual body
discovery, 26 nearby-assistance, 74 carrying and 1,180 takedown checks. That baseline
report records the runtime and harness source digests for that earlier version. Full results and
SHA-256 comparisons are in [GuardCoordination-validation.txt](GuardCoordination-validation.txt).

That sound-only fixture measured a 3.096 s pickup, 2.233 s until guard arrival after
pickup, and 3.965 m of carried relocation. Visual pre-emption was disabled to
isolate sound response; this does not promise a safe window in an authored level.
The saved level sample's 8.150 m path gives a 2.214 s estimated post-pickup window
with 1.25 s reaction and 2 m/s investigation speed. Live patrol positions vary.

One first extended run failed an overhead cinematic blend assertion. The original
AI control and the final AI both subsequently passed all 1,180 takedown checks.
Camera code is unchanged; the initial failure remains unexplained and warrants a
cinematic transition check under authored-level/device load. No camera fix is claimed.

## Required in-level and device playtests

These use your authored project, baked navigation, colliders, animations and device.
The automated fixture cannot establish encounter feel or validate every level.

| Scenario | Playtest and expected result |
| --- | --- |
| 1. Hearing boundaries | Put guards just inside/outside the emitter's collider overlap range; kill out of view. Only hearers begin the original sound investigation. A later visual confirmation may recruit a wider group. |
| 2. Fixed sound target | Pick up and relocate an unheard/occluded body before arrival. Inspect the guard's investigationPosition/destination: the original sound stays fixed. |
| 3. Carry opportunity | Use the timing tool, then play a close and a spaced encounter with cover. Verify pickup, relocation and completed hiding fit where intended, without guaranteeing safety in close pairs. |
| 4. Unheard body | Place/kill a body beyond hearing but inside a later patrol's body view. The visible corpse confirms an incident. |
| 5. Walls and angles | Test front/back, low cover, doors and different floors against Body Obstruction Mask. No unobstructed sample means no body discovery. |
| 6. Cover versus storage | A body behind ordinary cover is discoverable when the guard rounds it. A successfully stored body is excluded until removed; interrupted hiding never grants concealment. |
| 7. Carrier sight | Reveal Ahmed lifting/carrying/dropping within FOV, then conceal him. A fresh visual hostile observation enters combat; lost sight searches the last observed position. |
| 8. Diverse jobs | With 5+ guards, confirm a corpse near inspection/exit markers. Check ActiveSearchJob: bounded group, separate reachable stops, exit orientation, untouched outside patrols. |
| 9. Deduplication | Keep several witnesses looking at one stationary body through and after the search. AcceptedReportCount should stay fixed; relocating it visibly or seeing a new hostile fact can increment it. |
| 10. Durable alert | Hide a discovered body. Reserved searches/knowledge remain at observed locations; hiding never cancels the alert. |
| 11. Lifecycle | Block a destination, destroy the body/marker, kill a responder, disable/re-enable an agent, unload the scene, and pause mid-response. No stale movement owner, frozen patrol, or invalid object access. |
| 12. Patrol restoration | Test both post-search policies, route occupancy and stationary guards. Confirm physical route rejoin, preserved idle progress, finite heightened vigilance, and restored speed. |

Profile scenarios 8-11 on the lowest supported phone. Tune marker positions,
spacing, NavMesh floors/agent masks, body occlusion, response budgets and durations
per level. Exit jobs watch a point/direction; they do not create a new tactical
cover/door-control system. Search knowledge is not persisted across saved games.
