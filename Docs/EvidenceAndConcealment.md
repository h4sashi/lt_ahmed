# Evidence and body concealment

The integrated runtime changes are in `Assets/Scripts/NPCcontroller.cs`,
`Assets/Scripts/BodyCarry.cs`, the carry-action gates in `Assets/Scripts/PlayerScript.cs`, and the optional new
`Assets/Scripts/BodyHidingSpot.cs`. The value record lives separately in
`Assets/Scripts/GuardIncident.cs` so the enemy MonoScript imports as
`NPCController`. Existing script GUIDs, serialized references,
patrol arrays, death sounds, pickup restrictions and paired animation assets are
preserved. No scene or prefab migration was performed. No designated hiding
interaction existed in the supplied scripts; the new minimal interaction was
added with your approval.

## Guard outcomes and memory

The existing death path remains `PlayerScript.CompleteAttack` →
`NPCController.CompleteExecution/Die` → victim `TriggerSound.PlaySound` →
`Sounds.MakeSound` → each nearby guard's `RespondToSound`. A sound still captures
its original position, triggers the configurable orientation delay, and never
confirms a body by itself.

- A guard visually observing a body records `BodyConfirmed` and immediately
  investigates that observed location. The existing range, horizontal cone,
  obstruction mask and bone samples govern visibility, including unheard bodies.
- Without visual evidence, the guard inspects the incident and its finite,
  optional local inspection points, then records `Unresolved`.
- Seeing Ahmed during a takedown, pickup, carrying or drop records
  `HostileActivityConfirmed` and uses the existing immediate combat response.
  Ordinary sightings retain the existing identification countdown. Hostile action flags are captured together with the position in the existing visual-perception callback; beginning an unseen action after an earlier sighting cannot create evidence between scans.
- Losing player sight stops shooting and searches the last perception snapshot
  using the existing report approach/inspection/return behavior. An expired
  uncertain countdown without a current sighting also searches that snapshot.
  Neither chase paths nor reports follow an unseen player's current Transform.
  Visible pursuit only requests a new path after a meaningful position change
  or loss of the current path, at most twice per second, including failed path attempts.

The guard retains confirmed evidence if the body is moved, hidden, deactivated or
destroyed. A confirmed body investigation finishes with its confirmed outcome
even if the corpse disappears before arrival. Moving/hiding it before anyone sees
it can leave the sound investigation unresolved. A new sound does not discard an
active confirmed investigation. A later unrelated investigation has its own
outcome; it does not clear prior records.

`ConfirmedIncidents` exposes a read-only collection of value records containing
`SubjectInstanceId`, `Evidence`, `ObservedPosition` and `ObservedAt`. Evidence
kinds distinguish bodies, takedowns, carrying and identified players. Records
contain no Transform/object reference. The identity is valid for this runtime
session, not a save-game ID. One record per subject/evidence kind is retained;
a directly observed relocation of at least 2m updates it and raises the event
again. Repeated stationary views do not restart investigation or broadcast events.
Destroyed body references are pruned from the separate perception deduplication
cache; the value records survive for that guard's lifetime.

`IncidentConfirmed(GuardIncident)` publishes new/changed confirmed records.
`BodyDiscovered(NPCController, Vector3)` remains available for existing subscribers.
`CurrentInvestigationOutcome` exposes the current result, and
`LastInvestigationOutcome` plus `InvestigationCompleted(outcome, position)` expose
a completed inspection. The latter fires once after its finite local route,
before an optional unresolved wait completes. Hostile activity is published
immediately through `IncidentConfirmed`, regardless of how long combat continues.
A confirmed body still completes its finite inspection and returns to its own
route; memory persists afterward. These hooks now also feed the scene-local coordinator described in
[GuardCoordination.md](GuardCoordination.md). Confirmed incident responses use
its level policy and bounded reservations; the original local behaviour remains
available with LocalInvestigation. A body seen while approaching a player
report is recorded without diverting that higher-priority movement target.

## Inspector setup

On existing **NPC Controller → Investigation**:

1. Keep the current reaction, investigation speed, inspection duration and optional
   inspection-point array. Points remain separate from the original patrol route.
2. Set **Unresolved Suspicion Behaviour** to **Return To Patrol** (default, matching
   the previous behavior) or **Wait Then Return To Patrol**.
3. For the latter, set **Unresolved Wait Duration**. The default **3 seconds** is a
   playtest starting point. The guard stops and faces the incident, then physically
   returns to a reachable point on its original route. New direct evidence can
   preempt the wait. Unreachable destinations/markers retain the existing finite
   skip/timeout behavior; unavailable patrol routes retain the existing retry.

Keep **Body Perception → Body Obstruction Mask** and the existing player
`FieldOfView.obstacleMask` configured to include walls/opaque cover.
`FieldOfView.targetMask` must include Ahmed's Player layer. No extra per-frame
scene searches were added: body perception retains its staggered interval and
corpse registry; hiding uses a small active-spot registry. New hiding HUD reach
checks refresh at most every 0.2 seconds during a stable phase, and action taps
validate again immediately. Hiding reach checks use NavMesh sampling/raycast,
not repeated full path calculations.

## Authoring a designated hiding spot

Create just one optional `BodyHidingSpot` component per single-body container:

1. In **Edit mode**, select the container or your `BodyHide` GameObject and add
   `BodyHidingSpot`. If its references are empty, click **Create Missing Anchors**
   in the component's Inspector. This creates and assigns two separate children;
   it preserves references that are already assigned.
2. Position **Storage Anchor** inside the container. Its world position and rotation
   place the corpse root after the drop finishes. It must remain a child of this
   spot. Check the fallen pose fits inside the prop; the script does not resize
   the body, open lids, or disable its renderers.
3. Position **Removal Anchor** on clear, reachable ground **outside** the container,
   separate from Storage Anchor. This is also the interaction point for HIDE.
   The component/container root can be inside the prop collider; reachability is
   tested against the outside anchor. Generated anchor positions are authoring
   starting points and must be checked against the actual cover and NavMesh.
4. Set **Interaction Range**; **2.5 world units** is a playtest starting point,
   measured from Removal Anchor. No trigger collider, tag, extra animation asset,
   UI wiring, or component on ordinary cover is needed. Save the scene/prefab.

A missing/invalid anchor, occupied slot, another carrier's reservation, blocked
interaction point or unreachable exit prevents starting HIDE. Keep spot ranges
from overlapping where practical: the HUD presents the nearest in-range spot,
including a full/invalid one, rather than silently selecting a farther container. The tap uses the same target that the HUD presented, and immediately refreshes availability if that target changes or becomes blocked.
If navigation/obstacles change after storage, REMOVE becomes unavailable until
its exit is reachable again. No automatic teleport through a new obstruction is
performed for an ordinary removal request.

## Body state and UI behavior

| State | Ordinary body discovery | Available interaction |
| --- | --- | --- |
| Exposed on ground, including behind ordinary cover | Range + angle + unobstructed view | Existing CARRY restrictions |
| Picking up / carrying / ordinary dropping | Still exposed; seeing Ahmed carrying confirms hostility | Existing animation/movement restrictions; DROP when carrying |
| Hiding drop in progress | Still exposed until both End clips finish | HIDE/DROP/takedown unavailable |
| Successfully stored in a designated spot | Excluded from ordinary body scans | REMOVE when empty-handed, in range and exit reachable |
| Removed, externally relocated, or storage invalidated | Exposed again; normal visual tests apply | Normal CARRY when accessible |

The contextual HIDE/REMOVE button reuses the existing carry button's styling and
sits beside it. DROP remains a separate working action. A full container shows
**FULL**, disabled while carrying. Missing/invalid anchor references show **UNAVAILABLE**; an obstructed or unreachable interaction point shows **BLOCKED**. Unavailable text is also dimmed, so it does not resemble an enabled HIDE action. Both
buttons are disabled during pickup/drop; the new one reads HIDING for a pending
hide. Existing takedown controls already use `CanUseTakedownControls`, which blocks
and dims them throughout carry ownership. This integration keeps that gate.
Direct rear-attack and legacy fallback entry points now also enforce the same carry restriction; movement availability alone cannot authorize an attack during carry. All actions respect the existing health, pause, attack and HUD visibility rules.

HIDE reserves one spot and calls the existing `TryDrop`. BodyCarry continues to
own both Animators, movement lock, camera, silhouettes and weapon restoration.
Only its natural, successful End completion releases the pair and places the body
at Storage Anchor. No animation clip, playback rate or existing carry alignment
was changed. REMOVE performs a simple exposed placement at Removal Anchor; it
does not claim animation ownership or auto-pick up the body. Press CARRY afterward
to use the existing paired pickup. Container-specific insertion/removal animations
are outside this minimal implementation.

Cancellation, player death/disable, interruption of either Animator, removal of the
body or destruction/disable of a spot before completion leaves an exposed ordinary
drop and releases the reservation. Pause retains the pending drop without finishing
it; resume can finish normally. Disabling/destroying a populated spot clears
concealment and places its active body at the exit if that reference still exists.
Removing/deactivating/destroying an occupant, moving it away from Storage Anchor,
or losing required references invalidates membership. A body reactivated afterward
is exposed. Membership does not depend on `NPCController.enabled`: dead AI is
intentionally disabled by the existing death code. Ordinary cover never sets a
hidden flag. None of these changes erases a witness's prior evidence.

## Checks

Prepare the isolated real-animation/NavMesh fixture with:

```sh
python3 Tools/prepare_patrol_investigation_validation.py
/Applications/Unity/Hub/Editor/6000.2.6f2/Unity.app/Contents/MacOS/Unity \
  -batchmode -nographics -job-worker-count 2 \
  -projectPath /private/tmp/lt-ahmed-patrol-investigation-validation \
  -executeMethod EvidenceConcealmentValidation.Run \
  -logFile /private/tmp/lt-ahmed-evidence-concealment.log
```

The focused suite checks actual pickup/drop completion, hidden-before-discovery,
known-body concealment, evidence surviving destruction, cancellation, body/spot
disable, pause/resume, external removal, missing references, unreachable exits,
HUD action availability, ordinary cover, and actual carried Ahmed recognition
through the existing FOV callback. It also checks finite unresolved inspection and
the configurable wait. Existing patrol, body-discovery, nearest-alert, carry and
takedown regressions run against the same scripts.

In the actual level, check both sides of a wall and a guard's cone; move/hide the
body before a responder arrives, then repeat after discovery. Walk a carried body
through a guard's view and ensure it immediately engages. Drop behind cover, cancel
HIDE halfway, pause mid-hide, remove a stored body, and disable/delete a container
and corpse. Check the original patrol resumes and only its active behavior issues
movement. Test the closest guards as well as typical distances: hiding now includes
the existing drop animation, and reaction + travel − pickup is still a tuning aid,
not a guaranteed escape window. New spot placement and button spacing should be
playtested in the intended mobile aspect ratios.

Unity passed **72 focused checks**, **32 patrol checks**, **35 body-discovery checks**, **26 nearest-alert checks**, **74 carry checks**, and **1,180 takedown checks** against the final runtime source. Runtime/editor compilation, fixture Python syntax and scoped whitespace checks passed. Source hashes, focused results and log paths are recorded in [EvidenceAndConcealment-validation.txt](EvidenceAndConcealment-validation.txt).

The subsequent NPCController missing-script fix separates `GuardIncident` into its own file while preserving the original enemy script GUID. Unity import/prefab serialization passed **6 checks**, with **72 evidence/concealment** and **32 patrol checks** rerun successfully. See [NpcScriptImport-validation.txt](NpcScriptImport-validation.txt). If the Editor still displays its cached missing-script warning, use **Assets → Refresh** and let compilation finish; keep the existing enemy component and its Inspector assignments.

The HIDE button follow-up passed **86 evidence/concealment checks**, including actual UI pointer clicks, missing-anchor setup, reference preservation and a solid container with an outside interaction point, plus **74 carry checks**. See [HideButton-validation.txt](HideButton-validation.txt).
