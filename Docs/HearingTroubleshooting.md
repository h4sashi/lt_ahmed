An empty Perception Origin is supported. Body sight uses the humanoid head bone,
or the scaled Fallback Eye Height when there is no humanoid head. Sight checks
slope from that eye position to samples on the fallen body (hips, chest, head;
a low root sample for bodies without a cached rig). The view cone is horizontal,
so a lower body is not rejected for being below the eyes. Distance and actual
walls/floors/cover still matter. Navigation separately samples the observed body
position on the NavMesh; the eye position is never the movement destination.

The focused native regression leaves Perception Origin empty, confirms a low body
from a real humanoid head above it, and checks the guard physically reaches the
body's ground position. No matching-height Transform assignment is required.

The reported missing death response was investigated against the current code.
The recent body-identity tagging did not reduce hearing radius; the first level's
saved emitters still use 18.5 metres. Coordinated responders deliberately retain
stronger search/combat jobs when another sound is heard. That priority alone does
not explain an idle first-kill failure in the user's encounter.

A native reproduction demonstrated an existing delivery bug: TriggerSound returned
without notifying AI whenever its AudioSource was already playing. The baseline
fixture failed the nearby-hearer assertion with a confirmed playing source. The
fix sends a dead guard's logical death event once, even with playing, disabled or
unassigned audio playback. It retains ordinary non-death overlap suppression,
the serialized source/range/type fields, and the existing completed-kill timing.

The hearing dispatcher now resolves listeners through parent components, explicitly
includes trigger colliders and all layers (including camera Ignore Raycast), and
notifies each listener once per event. This fixes hierarchy/trigger/layer delivery
gaps while keeping the configured radius, reaction delay and movement priorities.
Hearing does not require a view ray or confirm a corpse. Positive-range overlap
queries still allocate an array; the new per-event listener set adds a small event
allocation. There is no new per-frame physics or scene scan. Profile sound bursts
on the target phone; no device performance measurement is claimed.

Actual native results and source comparisons are in
[HearingTroubleshooting-validation.txt](HearingTroubleshooting-validation.txt).
These are focused follow-up checks. The earlier broader HUD/carry/concealment/
takedown results remain historical records of their earlier tested source versions.
The exact missing response in the user's authored encounter has not been reproduced
interactively, so these fixes are not proof of that encounter's cause.

After Unity imports, restart Play mode and repeat the first kill. If a nearby
idle guard still does not respond, run **Tools > Stealth > Report Hearing State
(Play Mode)** before stopping Play. The read-only Console report includes:

- Each emitter's logical emission count, configured radius, last sound snapshot
  and optional audio playback state.
- Each living guard's event count, last sound position, active/navigation status,
  enabled collider count and decision (investigating, unavailable navigation,
  visible-player/combat response, assigned search, disabled/executing, or sound type).
- Current collider distance to each emitted snapshot. Guards may have moved since
  emission, so this is diagnostic context rather than a replay of event-time range.

Zero emitted events points upstream to the completed-kill/emitter path. Emitted
but zero received events points to range/collider setup. A received event with a
non-investigating decision explains the guard's navigation/state priority. This
report avoids guessing that missing movement always means missing hearing.

To reproduce the native hearing checks in a disposable project:

```sh
python3 Tools/prepare_patrol_investigation_validation.py
/Applications/Unity/Hub/Editor/6000.2.6f2/Unity.app/Contents/MacOS/Unity \
  -batchmode -job-worker-count 2 \
  -projectPath /private/tmp/lt-ahmed-patrol-investigation-validation \
  -executeMethod GuardCoordinationValidation.RunHearing \
  -logFile /private/tmp/lt-ahmed-hearing-after.log
```

The result is `/private/tmp/lt-ahmed-hearing-regression-result.txt`. Existing
`BodyDiscoveryValidation.Run`, `PatrolInvestigationValidation.Run` and
`GuardCoordinationValidation.Run` cover perception, navigation, hearing timing and
coordinated jobs. No full game build or authored-level/device playthrough was run
for this follow-up. Existing scene edits, hearing radii and network authority were
not changed by this follow-up.
