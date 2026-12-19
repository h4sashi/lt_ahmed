# Playable character hair restraint

Rook, Dial, Kairo, Kenji and Octane now use `Assets/SecondaryMotion/Profiles/RestrainedLocs.asset`: stiffness 300, damping 30, inertia 0.2, maximum angle 12 degrees. This matches Ahmed's accepted restrained settings while retaining every model's bone chains, tip offsets, collision volumes and LOD settings. Gravity and strand thickness match the original Locs preset.

Ahmed retains his separate `AhmedLocs` profile. The original `Locs` asset is retained for comparison. Character setup commands and the inspector's Discover Hair action select the restrained profiles, so refreshing a character does not restore the older flowing preset.

This changes the playable models wherever they are instantiated, including gameplay and character-matched cinematics. It does not edit mission scenes, animations or the simulation solver. Characters without a spring hair rig are unchanged.

`native-solver-results.csv` compares the actual skeletons under the same native solver input: one second at rest, three seconds of 1.5 cm / 5 degree oscillation, then one second of settling. Each configured character must have valid profile/bone bindings, reduced maximum excursion and reduced accumulated settling motion. `result.txt` is the overall result. These are solver measurements; final visual feel can be reviewed in Play Mode.

Validation request: `production-exfil-hair-roster` through the existing `Library/PaperTrailReconstruction.request` runner. Changes remain local and uncommitted.
