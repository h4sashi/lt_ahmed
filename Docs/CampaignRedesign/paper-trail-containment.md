# Paper Trail Protocol gameplay containment

The active gameplay footprint is the existing main facility (x 0–80, z 0–104) plus its designated extraction bay (x 80–96, z 0–20). The forecourt, neighborhood streets and other exterior scenery remain visual staging.

Six invisible, solid scene-local boundary colliders seal the front entrance and outer perimeter, including both exposed edges of the extraction bay. They use Ignore Raycast so they do not mask floor taps, interactions or camera compositions. Five Not Walkable modifier volumes exclude exterior areas from the facility NavMesh. The existing navigation asset is rebaked in place, preserving its GUID. No shared movement script, mission objective or floor plan is changed.

The scripted exterior arrival remains a cinematic. The gameplay player already starts indoors and cannot move during that cinematic. Restoring neighborhood scenery after the outro does not restore exterior navigation; the player follows the existing green route to the extraction marker within the permitted footprint.

The Public route's authoring/check start moves from the exterior forecourt to the actual interior spawn. The exterior cinematic staging coordinates are unchanged.

Native validation covers all baked navigation vertices, each physical boundary, exterior navigation samples, objectives, the three interior routes, eight guard patrols and concealment approaches. The focused PlayMode fixture completes the opening naturally, holds the actual HUD joystick against every boundary, attempts exterior click destinations, and runs the existing document-recovery/manual-extraction regression with retries and interruption.

Native EditMode: 85 checks passed, including every navigation vertex, all six boundary colliders, all objectives and patrol/concealment routes. PlayMode: 52 checks passed, including held mobile joystick input and exterior destinations at all six edges, natural intro handoff, continuous 131.26-unit movement to extraction, exactly one progression receipt, repeated Skip and interrupted recovery.

Evidence: `Evidence/paper-trail-containment/edit-validation.txt` and `runtime-validation.txt`. Requests: `production-containment-build`, `production-containment-validate`, `production-containment-playtest` through the existing Unity request runner. Changes remain local and uncommitted.
