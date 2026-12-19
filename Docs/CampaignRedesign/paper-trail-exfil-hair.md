# Extraction surroundings and restrained Ahmed hair

The existing neighborhood scenery (side buildings, streets, cars, trees and street furniture) now stays enabled throughout Paper Trail Protocol 1, including infiltration, archive recovery, extraction, skips and interruptions. The scene enables `MissionCinematicController.keepOpeningSceneryEnabled`; other scenes retain their existing default behavior. The same authored root is reused, with no duplicate props, floor-plan changes or new collision geometry. Existing decorative colliders beneath that scenery root remain disabled so its visuals do not obstruct the route.

`MissionClosingSequence.extractionScenery` is optional and bound only in Paper Trail Protocol 1. Completion still requires walking to the existing extraction gate; objectives, green guidance, cinematic audio and progression ownership are unchanged.

Ahmed uses a separate `AhmedLocs` spring profile through his existing playable prefab, covering the gameplay model and dynamically bound cinematic models. Relative to the original Locs preset:

| Setting | Original | Ahmed |
|---|---:|---:|
| Stiffness | 160 | 300 |
| Damping | 12 | 30 |
| Inertia | 0.7 | 0.2 |
| Maximum strand angle | 25° | 12° |

Gravity, strand thickness, bone chains, head/shoulder collisions and the existing simulation solver are unchanged. The shared Locs preset and other character presets are preserved.

Native authoring and solver results: `Evidence/paper-trail-exfil-hair/edit-validation.txt`. The solver comparison uses actual Ahmed bones with a 1.5 cm / 5° oscillation, followed by a settling interval. The focused PlayMode regression checks natural outro completion, skipping, interruption, controls, green guidance and continuous navigation to extraction. Runtime screenshots and results are in the same evidence directory.

Native EditMode: 7 checks passed. The actual-bone solver measured maximum excursion of 50.00° before and 9.09° after; accumulated settling motion dropped from 12515.63° to 47.16° across the configured bones and samples. These are controlled solver measurements, not a human animation-quality approval.

Earlier extraction-restoration validation (before the persistent-neighborhood follow-up): 37 checks passed, including natural and skipped outro scenery restoration, failed-recovery behavior, unchanged controls and green guidance, a continuous 131.50-unit route to extraction, and exactly one existing progression receipt.

Changes remain local; no commit, push or merge performed for this follow-up.
