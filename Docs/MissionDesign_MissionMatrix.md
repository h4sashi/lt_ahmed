# Mission design matrix — current rollout

The current catalog has twelve permanent IDs and eleven enabled release missions. Disabled Keyboard is a read-only benchmark. Narrative conflicts take precedence over the proposed flavour names.

| ID | Native baseline | Authored change / status |
| --- | --- | --- |
| LTA_001 | Objective(1/2): Eliminate all enemy operatives.; Objective(2/2): Go back to exfil | Integrated pilot: eight-guard clearance retained; optional field-note interaction and concise briefing; existing movement/look tutorial retained. Player playthrough pending. |
| LTA_002 | Objective(1/2): Eliminate all enemies ; Objective(2/2): Go back to exfil | Not converted; pilot review and per-level authoring pending. |
| LTA_003 | Objective(1/2): Eliminate all enemies ; Objective(2/2): Go back to exfil | Not converted; pilot review and per-level authoring pending. |
| LTA_004 | Objective(1/2): Retrieve the packages on the island.; Objective(2/2): Go back to exfil | Not converted; pilot review and per-level authoring pending. |
| LTA_005 | Objective(1/2): Eliminate all enemy operatives.; Objective(2/2): Go back to exfil | Not converted; pilot review and per-level authoring pending. |
| LTA_006 | Objective(1/2): Retrieve the packages in the warehouse; Objective(2/2): Go back to exfil | Not converted; pilot review and per-level authoring pending. |
| LTA_007 | Objective(1/2): Retrieve the packages in the warehouse; Objective(2/2): Go back to exfil | Integrated pilot: three required packages retained; original cache relocated once; shared joystick/objective HUD and package counter explicitly migrated. Player playthrough pending. |
| LTA_008 | Objective(1/2): Eliminate all enemy operatives.; Objective(2/2): Go back to exfil | Not converted; pilot review and per-level authoring pending. |
| LTA_009 | Objective(1/1): Force your way to the EXFIL.; Objective(2/2): Go back to exfil | Not converted; pilot review and per-level authoring pending. |
| LTA_010 | Objective(1/1): Force your way to the bridge.; Objective(2/2): Go back to exfil | Not converted; pilot review and per-level authoring pending. |
| LTA_011 | Objective(1/2): Infiltrate the Signals campus. Eliminate all seven enemy operatives.; Objective(2/2): Campus secured. Return to the green extraction point beside the helipad. | Disabled benchmark. Existing seven guards and OfficeMissionFlow helipad retained without scene edits. |
| LTA_012 | Objective(1/2): Retrieve the packages in the warehouse; Objective(2/2): Go back to exfil | Not converted; pilot review and per-level authoring pending. |

No new ratings, rank thresholds, bonuses, enemy-count increases or live backend changes. Native controlled component tests are distinguished from a complete player playthrough.

## Pilot decisions and rollout risks

Paper Trail's scene-authored commander orders clearance. Its eight required actors remain the primary condition; recovering optional notes does not authorize extraction. The first briefing identifies the optional notes within the existing two-line panel; the existing tutorial teaches movement/look controls. Avoidance versus selective takedown alone cannot replace these existing clearance orders. An actual two-approach encounter test is still needed.

Voicebox's commander orders intel recovery. The compatible variation retains all three packages and relocates the first cache when its approach stage is reached. The original cache is superseded, the alternate becomes required, and the other packages stay required. Original package callbacks still activate later guard groups. Non-elimination completion is permitted by the plan; a controlled test with surviving guards establishes the condition contract, not the difficulty or viability of a whole stealth route. The briefing states the three-package requirement.

The disabled Keyboard campus remains the established clearance/extraction contrast. No new plan, geometry, guard, route, build flag or scene save is applied to it. Its historical courtyard/west-garden/east-yard route evidence remains historical; the new controlled benchmark exercises the seven-guard terminal contract separately.

Remaining rollout work cannot be inferred from the proposed flavour names:

- Genesis needs a deliberately identified target before replacing its all-guard HUD gate with a target condition; naming a random guard is not design validation.
- Windpipe and Vocal have explicit clearance orders. Add compatible opportunities/constraints or retain them as clearance contrasts rather than silently changing the commander's orders.
- Larynx needs a package/actor binding and concealment-route playtest; inactive leftover pickups are not automatically required objectives.
- Memo's score target is 13, while the native scene contains 28 NPC controllers including inactive groups/reference actors. Resolve the required authored group before conversion; requiring every discovered controller would change its mission.
- Sinus and Arcane have hostage/extraction narrative constraints. The legacy follower has not passed pause, death, blocked-path and retry tests. Escort remains pending rather than being claimed from script presence.
- Silent's existing primary route is traversal. Stealth feedback needs confirmed measurements; no new undetected hard failure is authorized.
- Alveoli has old package destinations outside the sampled mesh. Its capstone needs a real positioning, collision, multiple-stage and final-result authoring pass.

Pacing and duration are unmeasured in this revision. No timings, difficulty scores, performance labels or recovery-level claims have been assigned from screenshots. Nine enabled missions are explicitly unconverted at this pilot checkpoint; the campaign variety target is not complete.

## Native capture evidence

| Pilot | Before overview | After overview | Interaction HUD |
| --- | --- | --- | --- |
| Paper Trail | [Before](MissionDesignCaptures/LTA_001-before.png) | [After](MissionDesignCaptures/LTA_001-after.png) | [Native HUD](MissionDesignCaptures/LTA_001-interaction-hud.png) |
| Voicebox | [Before](MissionDesignCaptures/LTA_007-before.png) | [After](MissionDesignCaptures/LTA_007-after.png) | [Native HUD](MissionDesignCaptures/LTA_007-interaction-hud.png) |

Overviews retain the same existing geometry and camera framing; these are small prop/objective changes. HUD captures show controlled native play using the existing reduced-motion mode so the complete briefing is visible. They do not prove a complete route or mobile input experience. The disabled campus is unchanged; its before overview is linked in the baseline audit.
