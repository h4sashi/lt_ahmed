# Nearest-guard assistance after a player sighting

Current coordinated escalation extends this original behaviour. See
[GuardCoordination.md](GuardCoordination.md) for setup, defaults and current
verification; the descriptions and results below record the earlier local phase.

`NPCcontroller.cs` now lets a guard with a confirmed, current player sighting
recruit **one nearest available guard** within a configurable distance. Ordinary
sightings still use the existing alert countdown; visible hostile actions bypass
that countdown as before. Suspicious sound and body discovery alone do not recruit
other guards. This extends the previous local investigation behavior.

Set **NPC Controller → Nearby Guard Alerts → Nearby Alert Radius** on the existing
guard prefab/instance. The default **20 world units** is a playtest starting point.
Distance is three-dimensional straight-line distance between the guards, not their
patrol waypoint distance. Set it to **0** to disable that guard's outgoing alerts;
set it to 0 on all guards to disable recruitment throughout an encounter. No new
component, Inspector reference, audio asset, scene migration or patrol edit is needed.

The nearest eligible guard must be alive, enabled, initialized and on NavMesh,
with a complete path to Ahmed's reported position. Guards already in alert/combat,
already pursuing a report, currently seeing Ahmed, or reserved for an execution
are skipped. An unreachable nearest guard is skipped in favor of another reachable
nearby guard. Guards can be recruited out of a sound/body investigation, because a
confirmed player sighting is higher priority.

The recruit receives **Ahmed's last observed world position**, captured by the
witness's existing `DetectedPlayer(true)` callback. It immediately approaches that
snapshot using existing chase speed and running blend. It does not receive a live
player-position feed or automatically shoot through walls. The new enum state
`RespondingToPlayerAlert` is appended as value 9; earlier serialized values remain
unchanged. `IsRespondingToPlayerAlert` is available as a read-only runtime property.

If the recruit sees Ahmed through its own existing perception callback, it enters
combat immediately. Until then it approaches the reported location, inspects it,
visits its own optional local inspection points, then physically returns to its
original route using the existing progress-preserving fallback. Ordinary noises
and body scans do not divert an active player report. Once it has its own visual
contact it uses the project's existing combat/chase policy; no new lost-sight
combat system is introduced here.

Each witness recruits at most one guard per combat episode. A recruited guard does
not relay that response into a chain alert, including when it acquires its own
sight during that response. Independent witnesses can each recruit one guard.
Returning to patrol resets the episode. A witness with no available recruit retries
at most once every two seconds while it still has a confirmed sighting. Losing
sight before notifying means it waits for a fresh observed contact. Disabling,
executing or killing guards excludes them from recruitment; killing the witness
does not invalidate a report that was already delivered.

The existing `allNPCs` list is now maintained by OnEnable/OnDisable/OnDestroy,
replacing its previous per-Start scene search that excluded the last starter.
Selection queries this registry and checks path reachability only on notification
attempts. It introduces no per-frame scene searches. Body perception, fixed sound
targets, reaction timing, carry animations and patrol layouts retain their existing
behavior. This is a local distance-limited gameplay communication rule; it does not
model voice occlusion, radios or a global alarm.

## Validation

Prepare the existing disposable fixture:

```sh
python3 Tools/prepare_patrol_investigation_validation.py
/Applications/Unity/Hub/Editor/6000.2.6f2/Unity.app/Contents/MacOS/Unity \
  -batchmode -nographics -job-worker-count 2 \
  -projectPath /private/tmp/lt-ahmed-patrol-investigation-validation \
  -executeMethod NearbyGuardAlertValidation.Run \
  -logFile /private/tmp/lt-ahmed-nearby-alert.log
```

The focused tests verify nearest-only selection, range, complete paths, active-guard
registration, unchanged unselected patrol movement, fixed reported positions,
noise priority, independent visual contact, no chain relay, bounded retries,
execution/death/disable exclusions, reporter death and original-route return.
The existing body-discovery, patrol, carry and takedown suites remain available
against the same fixture. Scene encounter feel and mobile frame cost still require
in-level/device playtests.

Unity passed **26 focused alert checks**, **35 body-discovery checks**, **32 patrol
checks**, **74 carry checks** and **1,180 takedown checks**. Runtime/editor C#
compilation, fixture Python syntax and the modified controller's whitespace check
passed. The tested runtime source matches the workspace byte for byte. See
[NearbyGuardAlerts-validation.txt](NearbyGuardAlerts-validation.txt) for recorded
checks and log paths.
