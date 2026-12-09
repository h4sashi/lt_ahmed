# Mission design runtime and authoring

The native baseline survey is [MissionDesign_Audit.md](MissionDesign_Audit.md). The rollout matrix records actual authored changes and pending missions in [MissionDesign_MissionMatrix.md](MissionDesign_MissionMatrix.md). This implementation preserves the eleven enabled release entries and disabled Keyboard benchmark; no chapter layer, new campaign authority, economy, rank policy or global AI tuning is introduced.

## Scene-local contract

`MissionFlowController` contains serialized `MissionStage` definitions and scene references. Definitions remain unchanged in play; a separate dictionary stores Inactive, Active, Satisfied and Superseded state. Actual mission failure is owned by the existing GameManager. Stage IDs are authored within each mission, independently of filenames and catalog indexes. Prerequisites support sequential and simultaneous ALL-required stages. Optional stages do not block extraction. This is a small adapter, not a visual scripting engine or replacement inventory.

Only the actual mission player's current attempt can act. Pause, death, terminal state, another actor/scene, stale attempt ID, missing required references and inactive conditions block progression. Reach uses authored proximity; interaction also checks distance and unobstructed access, validates again on the button click and rejects duplicate completion. Target/group conditions bind specific NPCController instances, using confirmed unique deaths rather than arbitrary kill tags. Missing actors are never inferred dead.

The existing NPC death cleanup publishes `DeathConfirmed` once and exposes `HasConfirmedDeath`; AI patrol, evidence, perception, route and search logic is unchanged. A scoped 0.15-second evaluation also handles an actor confirmed dead before its stage activates or during an input-locked animation. Listeners unregister on disable. No new frame-by-frame scene-wide runtime searches are introduced.

Existing MissionObjective components keep their text, timers, onStart/onComplete, presenter and single-fire terminal guard. A managed objective adds a completion authorization supplied by its scene flow. Old score/trigger callbacks therefore cannot complete the managed objective out of order. Managed activation retains onStart and the existing briefing handoff; superseding cancels the old text-only routine. Legacy scenes without a flow keep their existing behavior. The existing CustomScore final event is now single-fire and cannot grant a completion from an empty target list or after terminal lock.

The converted pilot introductions retain their serialized event lists. Calls that re-enabled the retired StealthAbility/RampageAbility scripts with missing HUD buttons are set to Off; the current paired-takedown controls stay authoritative. Native execution of the real intro-end events exposed these stale bindings. The disabled campus is left read-only, so its complete legacy intro remains an explicit separate regression gate.

## Interaction and complications

`MissionInteractionPrompt` creates one contextual Button using the existing zoom button's plate, font and UI parent. It follows that customizable control's scale/position, stays inside the safe area, uses ordinary EventSystem pointer handling and hides outside a valid nearby action. It does not own joystick/camera input or add a permanent panel. Interactions are unavailable during pause, takedown, carrying and terminal state. Mouse/editor clicks and mobile UI use the same route; physical touch remains a device QA gate.

Where an authored package has scene-specific TriggerEvent callbacks, its stage retains references to them in `interactionCallbacks`. A successful authorized interaction invokes their original enter events once, preserving package counts and guard-group activation. Automatic legacy pickup triggers are disabled for converted packages; disabled TriggerEvent and ArrowTrigger components no longer receive progression through physics callbacks. Serialized UnityEvents are retained, not globally deleted or regenerated.

The pilot uses only an authored relocation complication. `MissionComplication` has a triggering completed stage, a superseded stage, an explicitly authored replacement and local object visibility effects. It validates its owning flow/scene and can run once per attempt. The original requirement becomes Superseded; the required replacement remains unsatisfied until completed. No shared plan asset, global lighting/audio setting, unlimited guard spawner or new AI state machine is mutated.

## Extraction and progression

`MissionExtractionGate` reuses the authored extraction collider and beacon. It remains unavailable until all current required stages are satisfied/superseded, then validates the actual living player inside the active volume. The flow requests `GameManager.CompleteAuthoredMission`; the manager checks ownership, current requirements and extraction before using its existing terminal/save/result path. Legacy arrows remain serialized but cannot authorize an alternate completion when an authored flow is assigned.

GameManager owns failure/success exclusion, gameplay cleanup, result presentation and navigation. The campaign service remains responsible for stable IDs, unlocks, Continue, receipts and saves. Missions never write PlayerPrefs/PlayFab or load the next scene. The approved XP policy continues through the same committed result and existing reward service; no rewards are calculated by these adapters. Retry reloads fresh scene state and a fresh attempt; a failed replay cannot erase earlier progress.

## Designer workflow

1. Inspect the saved scene in Unity and update its audit: actual dialogue/orders, objective events including inactive objects, player entry, extraction, guard identities/routes, collision, NavMesh and available player verbs. Resolve narrative conflicts explicitly.
2. Add exactly one scene-local MissionFlowController and assign the existing GameManager and player. Assign it to `GameManager.authoredMission`. Create stable stage IDs, required flags, condition types and prerequisites. Reuse MissionObjective for presentation; keep real scene objects in scene bindings, not ScriptableObject references.
3. For an interaction, bind a reachable destination and marker, choose an action label and radius, and preserve any relevant pickup enter callbacks. Disable that package's automatic pickup triggers. For targets/groups, assign only the authored required actors. Do not replace unrelated kills with target success.
4. Add a MissionExtractionGate to the existing trigger volume, bind the same flow, and keep the legacy arrow component/events for compatibility while disabling its update/physics route. Assign the existing extraction briefing. Validate that the collider is a trigger and the beacon does not deactivate its own gate root.
5. Add a relocation only when both locations have complete reachable paths. Bind the completed trigger stage, original and replacement IDs, marker visibility and revised briefing. Required replacements stay required. Do not infer that a room being drawn or a NavMesh sample proves unobstructed player access.
6. Run ValidatePlan and the read-only native audit/path probes. Save/reopen the scene; verify references, input, briefing, pause, wrong actors, early extraction, duplicate events, death/victory race, retry reset and the existing committed result. Exercise actual distinct approaches and inspect the updated visuals before broader rollout.

The explicit pilot installer is `MissionDesignSetup`: it requires a before-change audit, only accepts approved enabled pilot scenes, refuses dirty target scenes, preserves an existing authored flow, appends owned objects rather than rebuilding geometry and logs changed scenes. Disabled Keyboard is never installed. The one-time callback binding utility is specific to the pilot migration, preserving nonempty authored bindings.

Mixed-case Voicebox was excluded from the earlier uppercase HUD rollout. `Tools/sync_voicebox_hud.py` uses that same established synchronizer on Voicebox only, supports dry run, keeps backups and validates idempotence, local references, original objective text/timers/events and kill counts. It does not modify main menu or other missions.

Run that explicit HUD migration before installing Voicebox on an unconverted scene. Its counter is labelled PACKAGES and remains owned by CustomScore. The legacy ScoreSystem keeps counting eliminations without a display binding, so killing a guard cannot overwrite the three-package count. ScoreSystem tolerates an absent display; other missions retain their existing display references. The HUD migration preserves the package label on repeat runs.

Paper's existing tutorial remains above gameplay controls until its Next sequence finishes. The test follows that sequence instead of forcing a contextual action through its modal. TutorialManager now rejects repeated final Next submissions and a delayed Start after the final panel; neither path indexes beyond the six authored panels.

## Validation and limitations

`Tools/prepare_mission_design_validation.py` prepares an isolated copy-on-write Unity project at `/private/tmp/lt-ahmed-mission-design`, with a separate company/product identity and temporary campaign profiles. Never refresh it while a previous Unity validation process is running. It copies existing installed packages/art/cache; no extra dependency or asset download is needed.

Native entry points (separate Unity invocations, after the prior one exits):

```text
MissionDesignAudit.RunBatch
MissionDesignSetup.DryRunBatch
MissionDesignSetup.InstallPilotsBatch
MissionDesignValidation.RunPaperBatch
MissionDesignSetup.ValidateVoiceboxBatch
MissionDesignValidation.RunKeyboardAndCaptureBatch
MissionDesignValidation.RunAllPilotsBatch
```

Use Unity 6000.2.6f2 with `-batchmode -projectPath /private/tmp/lt-ahmed-mission-design -executeMethod <method> -logFile <temporary-log>`. Graphics are needed for captures/UI checks; the dry-run path probe can use `-nographics`. The read-only audit is also available under Tools > Lt. Ahmed > Mission Design. The installer exposes an explicit current-pilot action, never an automatic all-scene conversion.

Tests use real saved scene components, baked navigation, physics, confirmed NPC death APIs, HUD pointer callbacks and GameManager/progression. Background AI is suspended and intro setup is controlled; prerequisite wins are seeded only into an isolated test profile. These are not complete player-controlled playthroughs or proof of encounter feel, multiple meaningful routes, paired animation success, mobile layout/performance or release readiness. Exact executed passes/failures and open MD acceptance gates belong in `MissionDesign-validation.txt`.

During initial authoring, use `MissionDesignSetup.ValidatePaperBatch` to apply the paper briefing/retired-intro migration before its controlled test; already saved production scenes can use RunPaperBatch directly. ValidateVoiceboxBatch similarly finalizes only the pilot's callback/marker bindings. The campus/capture entry point also checks that two installer re-runs leave each already authored pilot byte-for-byte unchanged, and writes supplementary after captures without replacing the before-change audit.

RunAllPilotsBatch finalizes the two pilot bindings and executes Paper, Voicebox and the read-only disabled campus within one native Play session. It seeds prerequisite fixture wins before testing, so Paper is a replay in this combined run; fresh-install campaign behavior is covered by the separate progression suite, not inferred from these checks. Scene reloads create new attempts. Loading has a separate timeout from the bounded gameplay checks, and runtime script errors/exceptions fail the current mission's report. Third-party Editor reflection/shutdown diagnostics are separate from gameplay errors.

Escort is not introduced. NpcFollow's missing lifecycle/obstruction/health guarantees and the hostage narratives in Sinus/Arcane remain explicit constraints. No fabricated duration, detection count, clean-run grade or XP bonus is reported. Bulk authoring requires the pilot review checkpoint; unconverted scenes remain explicitly listed rather than being represented as complete.
