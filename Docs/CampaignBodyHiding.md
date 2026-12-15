# Body hiding across mission scenes

The campaign uses `Assets/Prefabs/BodyHidingSpot.prefab`, based on the authored
`BodyHide` in **PAPER TRAIL PROTOCOL 1**. It contains separate Storage and Removal
anchors and a direct `BodyHideAura` child. The aura reuses the reference scene's
nested Water aura prefab and its effect overrides.

Carry a dead enemy toward a marked hiding area. The existing contextual **HIDE**
button plays the paired drop; concealment starts only when both clips finish.
The occupied area offers **REMOVE** afterward. Dead enemies remain dead and
active, and hiding does not award another kill or erase an earlier discovery.
The aura is visible while the player carries a dead body, following Paper Trail's
existing behavior. Ordinary cover never grants the designated concealment flag.

The scene migration includes inactive guards and their authored patrol routes,
since missions enable them only when play starts. New spots are distributed near
cover and sheltered map edges. Their interaction approaches are checked against
the player agent's baked NavMesh, complete paths from nearby mission actors,
obstruction rays, and clearance for a carried body. Placement anchors account for
the enemy agent's base offset. Existing valid spots and their child effects are
retained. Obstructed existing removal anchors are repaired; markers beneath
non-walkable buildings move together with their anchors and aura to usable ground.

Missing navigation references in legacy variants are replaced with separately
baked assets under `Assets/Scenes/BodyHidingNavigation`. Repaired surfaces collect
only their own environment hierarchy, keeping separate environments from producing
overlapping full-scene bakes. Existing navigation assets and release availability
are preserved.

## Validation and maintenance

The native Editor planner/validator opens disposable preview scenes and never
saves or replaces the editing scene. The text installer changes only the new
prefab instances, repaired anchors, required navigation bindings and scene root
registrations. Placement coordinates and validation totals are recorded alongside
this document. Full mission/device playthroughs are not part of these checks.

To plan missing hiding spots deliberately, create `Library/BodyHiding-Plan.request`
outside Play mode and let Unity finish `Library/BodyHidingCampaign/plan.done`.
Review `Library/BodyHidingCampaign/placements.json`, then run
`python3 Tools/install_campaign_body_hiding.py`. An interrupted initial planning
pass can be resumed by writing `resume` into the plan request.

To verify existing scenes without changing them, create
`Library/BodyHiding-Verify.request`. Results are written to
`Library/BodyHidingCampaign/verification.json` and `verify.done` (or `error.txt`).

For the isolated real-animation, HUD, perception and particle integration suite,
run `python3 Tools/prepare_campaign_body_hiding_validation.py`, then launch:

```sh
/Applications/Unity/Hub/Editor/6000.2.6f2/Unity.app/Contents/MacOS/Unity \
  -batchmode -nographics \
  -projectPath /private/tmp/lt-ahmed-takedown-validation \
  -executeMethod EvidenceConcealmentValidation.Run \
  -logFile /private/tmp/lt-ahmed-evidence-concealment.log
```

The fixture uses the project's real player, corpse, carry controllers and hiding
prefab. Menu/non-combat presentation dependencies retain the existing fixture's
stand-ins. Economy settings are omitted, so no network economy boots. Results:
`/private/tmp/lt-ahmed-evidence-concealment-result.txt`.

## Authored scene totals

237 spots across 31 scenes: 215 new prefab instances and 22 retained spots.
Seven missing navigation bindings and ten existing anchor/marker transforms were repaired.
Original coordinates: [initial placement manifest](CampaignBodyHiding-placements.json).
The later physical-container pass and current coordinates are described in
[Takedown contact and physical concealment](TakedownAndConcealmentFixes.md).

| Scene | Hiding spots |
| --- | ---: |
| ALVEOLI ABYSS | 8 |
| AORTIC ARSENAL | 9 |
| ARCANE BREEZE | 7 |
| BOARDROOM BREACH | 10 |
| CRYPTIC AIRFLOW | 8 |
| GENESIS OF BREATH | 7 |
| GHOSTS & GEARS | 6 |
| KEYBOARD KAMIKAZE 1 | 5 |
| KEYBOARD KAMIKAZE | 10 |
| LARYNX LABYRINTH | 5 |
| MAILBOX INFILTRATION | 10 |
| MEMO MELTDOWN | 10 |
| OFFICE PARTY OPS | 8 |
| PAPER TRAIL PROTOCOL 1 | 7 |
| PAPER TRAIL PROTOCOL 2 | 5 |
| PAPER TRAIL PROTOCOL | 5 |
| PERFORMANCE REVIEW PANIC | 10 |
| RAGE DIFFERENTIAL | 5 |
| RIBCAGE REALM | 6 |
| SERENE PASSAGE | 6 |
| SILENT WHIRLWIND | 5 |
| SINUS SECRETS | 7 |
| VEIL OF MIST | 10 |
| VEILED SURGE | 8 |
| VEIN VOYAGE | 12 |
| VISIONS & VAPOUR | 10 |
| VOCAL CORD VORTEX | 8 |
| Voicebox Vale | 8 |
| WINDPIPE SURREAL II | 6 |
| WINDPIPE SURREAL | 8 |
| VEILED SURGE 1 | 8 |

Native verification passed for all 237 saved spots in all 31 scenes. The isolated
real-animation suite passed 96 checks, including the campaign prefab, its child
aura, the real HIDE button, completed-drop concealment and removal. See the
[validation report](CampaignBodyHiding-validation.txt).
