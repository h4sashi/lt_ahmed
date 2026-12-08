# Lt. Ahmed — Mission Progression Implementation

**Document status:** Implementation directive for Codex  
**Repository:** `h4sashi/lt_ahmed`  
**Audited baseline:** `Solana` at `2776465532363bdb86b3c14c64dcdd47c021e683` (2026-12-02)  
**Unity version:** `6000.2.6f2`  
**Proposed repository destination:** `Docs/MissionProgression_Implementation.md`

## 1. Objective

Complete the existing single-player campaign loop without replacing working stealth, enemy AI, player controls, objective presentation or failure systems. The campaign is a flat sequence of levels: **no chapters**. A player must be able to select an available mission, complete its required objectives, receive one committed result, unlock the next mission, return to the menu, restart the application and continue their campaign without losing progress.

The progression service, rather than Unity build indexes, scene activation callbacks or UI, must own persistent completion, unlocks and campaign navigation. Existing gameplay remains responsible for determining whether the actual mission objectives have been satisfied. The shared Mission Complete UI must present the committed result, not create it.

**Completion criteria:** All P0 requirements and validation gates in this document are required for the core progression milestone. P1 statistics and XP are separate integration gates; do not report those complete until their actual data and reward policy are implemented. P2 cloud progression is not a prerequisite for an offline/guest Alpha, but is required before promising account-synced progression.

## 2. Baseline findings and existing code

Inspect the current checkout before implementation; the baseline may have changed. Preserve existing serialized references and scene callbacks unless the migration explicitly requires changing them.

| Existing path | Baseline finding / required integration |
| --- | --- |
| `Assets/Scripts/GameManager.cs` | `MissionComplete()` opens the legacy Animator canvas. `NextLevel()` uses active build index + 1, with a special return-to-menu branch for `MEMO MELTDOWN`. Route success and next-mission navigation through the progression authority. |
| `Assets/Scripts/GameManagerFailure.cs` | Owns `MissionFailed`, `MissionSucceeded`, `MissionEnded`, shared failure overlay, terminal guard and navigation recovery. Reuse these protections and ensure success and failure are mutually exclusive. |
| `Assets/Scripts/LevelManager.cs` | `Start()` invokes `CompleteLevel()`, which writes `Level_<buildIndex>` to PlayerPrefs. Inspect activation in all scenes; do not assume it currently executes at mission entry. Remove direct persistent completion and prevent early grants. |
| `Assets/Scripts/OfficeMissionFlow.cs` | Validates guards and extraction, then writes a legacy level key directly before calling `GameManager.MissionComplete()`. Keep gameplay gating; remove duplicate persistence. |
| `Assets/Scripts/MenuCampaignProgress.cs` | Derives mission list from Build Settings and records `Campaign.ResumeScene` on scene load. Replace with catalog-backed campaign state and separate last played from campaign continuation. |
| `Assets/Scripts/MissionSelector.cs` | Filters to the first mission and missions with legacy completion flags. No explicit next-uncompleted unlock rule; displayed ordinal is the filtered list position. Bind actual catalog order and state. |
| `Assets/Scripts/MenuManager.cs` | `Play()` loads active build index + 1. Route campaign entry via the catalog. |
| `Assets/Scripts/Hanzo/NewMenuManager.cs` | New Game, Continue, Featured Mission, Missions and Field Record use existing menu routes. Default featured scene is `PAPER TRAIL PROTOCOL`, disabled in baseline Build Settings; resolve the enabled catalog entry instead. |
| `Assets/Scripts/MissionObjective.cs` | Existing objective completion is single-fire and protected by the terminal guard. Preserve `onStart`, `onComplete`, timers and visual presentation. |
| `Assets/Scripts/ScoreSystem.cs` | Existing kill count and task callbacks; inspect repeated `OnComplete` calls from `Update()`. Do not allow repeated event dispatch to duplicate mission results. |
| `Assets/LtAhmedMissionCompleteUI/Runtime/MissionCompleteController.cs` | Existing result DTO, attempt ID, optional statistics, thumbnail, next/mission-select/main-menu actions and reward-state API. Wire the actual runtime view, rather than using its example component. |
| `Assets/LtAhmedMissionFailedUI/Runtime/MissionFailedController.cs` | Existing shared failure presentation. Preserve retry/menu routes and failure camera. |
| `Assets/Resources/MissionSnapshots/` | Reuse existing mission art, keyed by exact scene name, or explicit authored overrides. Verify resource paths and fallback handling. |
| `Assets/LtAhmedMainMenuUI/Runtime/MainMenuGameBridge.cs` | Existing menu bridge and currency presentation. Connect verified player progression display if implementing XP. |
| `Docs/GameplayUiRollout.md`, `Docs/ObjectivePresentation.md`, `Docs/KeyboardCampus.md`, `Docs/MissionFailedUI.txt`, `Docs/DailyRewards.md` | Existing implementation and test documentation. Read before changes; do not regress documented behavior. |
| `ProjectSettings/EditorBuildSettings.asset` | Current list of enabled scenes; useful for validation and legacy migration only, not the source of future campaign ordering. |

Search the full repository for all writers/readers of `Level_`, `Campaign.ResumeScene`, `MissionComplete()`, `CompleteLevel()`, `NextLevel()`, `SceneManager.LoadScene`, mission rewards, and persistent currency. Inspect scene and prefab UnityEvents, including inactive objects, not only C# references. Identify any other progression paths before editing.

## 3. Scope and non-goals

### P0 — Required for core progression

- Stable mission identity and explicit ordered mission catalog.
- Versioned local campaign persistence and safe legacy migration.
- Central authorization of mission launch, completion, unlocks, replay and continuation.
- Integration with the existing mission objective, extraction, failure and menu systems.
- Shared Mission Complete view connected to actual gameplay and navigation.
- Minimal horizontal mission-select cards with real locked, available and completed states.
- Campaign ending, save-error handling, editor validation and regression tests.

### P1 — Performance records and player XP

- Reliable attempt statistics; player XP and rank data; explicit reward and replay rules; accurate UI presentation.
- These should use the same committed attempt result. Do not invent economy/balancing values or grant simulated rewards in production.

### P2 — Cloud/account progression

- Account-scoped synchronization, migration, conflict resolution and verified server reward fulfillment when backend support is approved and deployed.

### Out of scope

New chapters, multiplayer, new combat mechanics, new levels, mission geometry redesign, enemy AI rewrite, checkpoint/resume-in-place, new shop systems or a replacement of the existing PlayFab economy. Continue resumes by restarting the appropriate mission; it does not restore in-scene enemy/objective state. Do not enable disabled scenes just to increase mission count.

## 4. Mission catalog and stable identity (P0)

Implement an explicit ScriptableObject catalog and serialized mission definitions. Suggested classes/paths (adapt names to existing project conventions; do not duplicate an equivalent current implementation):

```text
Assets/Scripts/Progression/
  MissionDefinition.cs
  MissionCatalog.cs
  CampaignProgressionManager.cs
  CampaignSaveData.cs
  CampaignSaveStore.cs
  MissionSession.cs
  MissionResult.cs
  MissionStatistics.cs             # P1
  MissionRewardService.cs          # P1
Assets/Editor/
  CampaignProgressionSetup.cs
  CampaignProgressionValidation.cs
```

A definition contains `missionId` (immutable), display name, scene reference/path (runtime-resolvable), explicit campaign order, description, thumbnail override/fallback, and availability in the current release. If objective metadata is included, keep it aligned with actual scene-authored gameplay; do not require re-authoring every mission's existing objectives in a new asset.

Use the following initial mapping, subject to validation against current Build Settings. IDs below are proposed permanent identifiers; once shipped, never reassign them. Scene names are exact and may differ from player-facing display titles. The order column also matches enabled build indexes at the audited baseline because `Game_Menu` is index 0.

| Order | Stable ID | Exact scene name |
| ---: | --- | --- |
| 1 | `LTA_001` | `PAPER TRAIL PROTOCOL 1` |
| 2 | `LTA_002` | `GENESIS OF BREATH` |
| 3 | `LTA_003` | `WINDPIPE SURREAL` |
| 4 | `LTA_004` | `LARYNX LABYRINTH` |
| 5 | `LTA_005` | `MEMO MELTDOWN` |
| 6 | `LTA_006` | `SINUS SECRETS` |
| 7 | `LTA_007` | `Voicebox Vale` |
| 8 | `LTA_008` | `VOCAL CORD VORTEX` |
| 9 | `LTA_009` | `SILENT WHIRLWIND` |
| 10 | `LTA_010` | `ARCANE BREEZE` |
| 11 | `LTA_011` | `KEYBOARD KAMIKAZE 1` |
| 12 | `LTA_012` | `ALVEOLI ABYSS` |

Validate duplicate IDs, duplicate scene mappings, duplicate ordering, missing scenes, scenes not included in the build, and missing metadata. Do not identify missions by uppercase filenames, list index, or a generated name. Alternate scene variants and disabled scenes remain outside the release catalog unless explicitly approved. Future additions must not change an existing mission ID.

## 5. Persistent campaign model and migration (P0)

Persist a versioned record under a new key or atomic local save file. Keep persistence behind an interface so account sync can be added later. Use the project's existing save conventions where safe. Store at minimum:

- `schemaVersion`, `catalogVersion` (or equivalent), profile scope.
- Mission records keyed by stable ID: unlocked/completed, completion count, best/last result when supported, and legacy-import marker if applicable.
- Last played mission ID, committed attempt receipts, and campaign completion state or a deterministic derivation from current required missions.
- P1: XP/rank and actual performance data only after the policy is approved and connected.

New save: unlock the first available mission only. Every successful completion unlocks the next enabled catalog entry. Completion remains true after a later failed replay. Keep completed records for temporarily removed missions; do not reuse their IDs. When new missions are appended, unlock the first new required mission if its prerequisite is complete. For insertion/reordering, never revoke previously granted unlocks or reinterpret prior completion records. Explicitly document the handling of newly introduced prerequisites.

**Migration:** Inspect historical level-key semantics and the activation of `LevelManager` before treating old flags as confirmed wins. Use a frozen legacy index-to-ID mapping for the known shipped/baseline build; never use current Build Settings order to reinterpret old saves. If historical builds had different orderings and no version is available, do not silently infer the old mapping. Preserve original keys, take a backup, import confidently mapped flags once, and retain legacy accessible missions where confidence permits. If a legacy flag is ambiguous (e.g. may have been written on entry rather than victory), preserve access without manufacturing a verified completion, statistics, XP or currency. Log ambiguous migration cases in development builds. `Campaign.ResumeScene` may seed last-played only, not prove completion. Migration must be idempotent and must not regrant rewards. A failed save must not silently reset progress.

Guest and authenticated data must not leak between accounts. If a reliable authenticated profile ID already exists, scope new records accordingly; otherwise implement guest-local progression and document the limitation. Do not upload guest state or claim cross-device support without an explicit policy.

## 6. Progression authority and mission lifecycle (P0)

The progression service owns campaign eligibility, ordered navigation and committed results. Reuse `GameManager` as the scene-local owner of gameplay terminal state and delegate persistence to the service. Avoid two competing state machines. A session has a unique attempt ID, mission ID, launch mode (campaign or replay), start time and terminal result. Start a new attempt on actual mission entry/retry, not on menu preview.

Suggested interfaces (adapt to actual Unity conventions):

```csharp
bool CanLaunch(string missionId);
MissionDefinition GetContinueMission();
MissionDefinition GetNextMission(string missionId);
MissionState GetMissionState(string missionId);
MissionSession BeginAttempt(string missionId, LaunchMode mode);
CommitResult TryCommitSuccess(MissionResult result);
bool TryCommitFailure(string attemptId, string reason);
```

Rules:

1. Check that the selected mission is in the current catalog, available in the build and unlocked before loading it. Editor direct-play can use an explicitly non-persistent validation mode for unavailable missions; never grant release progress from an unknown scene.
2. A scene may complete only after its existing required objective chain and any extraction gate have succeeded. Map actual scene-specific terminal conditions rather than assuming all missions require kills or extraction.
3. One terminal outcome per attempt. Duplicate or stale callbacks, delayed death events after victory, and objective events after failure cannot change the committed result. Preserve `GameManager.CanProgressInScene` semantics or update all callers consistently.
4. Commit success and unlock the next mission in a single local save transaction. The persisted receipt prevents duplicate progression if a callback is retried. Mark the runtime success state once; if persistence fails, freeze terminal gameplay and provide a safe retry-save path, not a second mission attempt or another reward. Ensure the UI does not imply the result is saved until confirmed.
5. Failure and abandonment do not grant campaign completion, unlocks or mission completion rewards. Retry restarts the same mission with a fresh attempt ID. Do not confiscate separately earned pickup currency unless an approved economy policy explicitly changes it.
6. Replaying any completed mission cannot reduce the campaign frontier or lock missions. Failure on replay does not erase prior completion.
7. Continue chooses the first incomplete unlocked mission in the ordered campaign (normally the current frontier), not the last played scene. If all required missions are complete, show a completed-campaign state and route to mission selection/replay. Last played remains available as separate metadata.
8. Next Mission uses catalog order and only loads a valid unlocked next mission. If none exists, display campaign completion and offer Missions/Main Menu. Remove the hardcoded Memo Meltdown exception.
9. Existing New Game/Play action launches the first mission without resetting persistent campaign or inventory. A destructive reset, if ever required, needs a separate confirmed action and product approval.
10. All menu routes, including Featured Mission, must use the same eligibility checks. Do not bypass unlocks through direct scene-loading buttons. A featured locked/unavailable entry should be disabled or replaced by an explicitly valid choice.

Remove legacy `PlayerPrefs.SetInt("Level_" + ...)` writes from gameplay. Where serialized UnityEvents reference old public methods, retain compatibility wrappers until their bindings have been migrated and verified. `LevelManager.Start()` must not grant completion; update scene wiring so only verified terminal success enters the persistence route. Audit every completion callback across all 12 enabled missions. `OfficeMissionFlow` retains its existing guard, player and proximity gates but calls the common success path without writing progress itself.

## 7. Mission Complete and failure integration (P0)

Follow the established shared Mission Failed integration pattern. Inspect `MissionCompletePrefabBuilder.cs`, `MissionCompleteController.cs` and imported assets. Generate/install a production prefab using the existing builder if needed; do not use the example script as runtime authority. Put the overlay outside any gameplay HUD that is disabled on terminal state. Reuse the existing EventSystem, safe area, layout, fonts and mission snapshots. Ensure a single active completion presentation per attempt and suppress the legacy Animator view without breaking its serialized callbacks.

Supply the real `MissionCompleteController.Result` fields: `attemptId`, `missionName`, objective text, thumbnail, `hasNextMission`, eliminations/detections/elapsed time where measured, and coin/XP reward state. Use existing unknown sentinels and reward status for unavailable or pending data; do not fabricate a zero detection count, an XP grant or a coin payout.

Wire actions:

- **Next:** navigate through catalog/eligibility after a committed success. Hide or disable it for the final mission.
- **Mission Select:** return to `Game_Menu` and open its actual Missions page through a one-shot navigation intent. Clear the intent after consumption; avoid leaving stale menu state.
- **Main Menu:** return to the home page.

Prevent duplicate navigation submissions; restore buttons after a failed load using the existing `NavigationFailed` API. Ensure pause, time scale, camera, guard navigation and player controls cannot resume terminal gameplay. Reuse applicable `GameManagerFailure` cleanup, but do not activate the failure camera on success. Preserve all documented Mission Failed behavior, including Retry and its assigned camera.

## 8. Mission selection integration (P0)

Use the approved minimalist horizontal card design. No chapters, extra bottom panel, crowded statistics grid or redesign of the main menu. Reuse the existing mission thumbnails and typography.

Every release-catalog entry is shown in catalog order with its true mission number, title, image, and concise state: Locked, Available, or Completed. A completed mission is replayable; a locked mission cannot deploy. The current campaign frontier is selected by default when entering the page; refresh after completion or save changes. Use a horizontal scroll/snap or equivalent swipe implementation compatible with mobile touch, mouse and existing EventSystem. Avoid fighting the old global swipe detector. Use actual catalog ordinal, not the position of a filtered unlocked list. Validate empty/missing catalog and missing art fallback. Existing menu back and navigation controls must work.

## 9. Statistics and player XP (P1)

Separate campaign advancement from player progression. The next mission unlocks on successful completion, not an XP threshold. Use one mission session to collect actual data:

| Statistic | Integration source / rule |
| --- | --- |
| Eliminations | Confirmed unique enemy deaths from existing score/kill path; do not count duplicate callbacks. |
| Detections | Define and test a detection episode using confirmed player recognition by enemy perception. Do not count every frame, noise-only investigations or body discovery as player detection. |
| Time | Active mission gameplay elapsed; exclude pause and terminal UI. Decide explicitly whether intro/cinematic time is included and test it. |
| Objectives | Existing required objective completion and optional objectives only where authored. |
| Coins | Report actual confirmed earned amounts; distinguish pickups from completion bonuses. No second grant for already-awarded pickups. |
| XP | Actual committed reward from the progression/reward service, not a view calculation. |

Define a configurable XP/rank policy rather than hardcoding speculative amounts. Product decisions required: base XP, stealth/performance bonuses, rank thresholds, replay XP eligibility/caps, and whether mission completion grants additional coins. Until approved, allow progression to function and show unavailable/not applicable rather than fake values. Once approved, store XP alongside the local committed result or reconcile with a confirmed server receipt. Failure does not award completion XP. Use stable attempt IDs/receipts for idempotency; duplicate requests or retry after app interruption must not grant twice. If repeat XP is allowed, enforce the approved anti-farming limits. Update any existing XP display from the actual player profile; do not add unnecessary UI panels.

## 10. Cloud integration and economy boundaries (P2)

Read `Docs/DailyRewards.md` and `Backend/PlayFab/daily-rewards.js`. Existing authenticated wallet integration is not an account-backed campaign save system. Keep the current server wallet and guest wallet boundaries. Do not alter live PlayFab configuration or deploy CloudScript unless explicitly authorized. Do not implement a production client-trusted `GrantXP(amount)` or arbitrary coin grant endpoint.

If approved, add versioned, account-scoped progression storage and conflict rules (monotonic unlock/completion records, idempotent receipts, no last-write-wins rollback). Define trusted reward/catalog validation and authorization, durable retry/outbox where needed, account switching, offline behavior and reconciliation. Server-side changes, live permissions and actual two-device tests are required before claiming cloud completion. Document any limitations of client-asserted gameplay results. No secrets or account credentials in repository files or logs.

## 11. Implementation sequence for Codex

1. Inspect current branch, working tree and scene references. Report baseline differences and existing validation results. Do not overwrite unrelated user edits.
2. Implement the catalog, save store, profile scoping, legacy migration, unlock/continue logic and pure progression tests.
3. Connect scene sessions and terminal success/failure; migrate all legacy writers and navigation routes. Preserve existing gameplay UnityEvents.
4. Generate/install the shared completion UI and wire committed result/navigation. Integrate horizontal mission selection and menu routes.
5. Validate all P0 paths; repair mission-specific wiring and record any blocked scenarios. Keep scene/prefab changes narrowly scoped.
6. Implement measured statistics; integrate XP only after reward policy is confirmed. Run replay/duplicate/relaunch validation.
7. Implement cloud sync only as a separately approved task. Do not make it a hidden dependency of P0.

Use small reviewable changes. Follow existing `Tools/` and `Assets/Editor/` validation conventions; avoid adding dependencies unnecessarily. Ensure editor tools are idempotent, preserve manual artwork and report changed assets. Do not silently regenerate unrelated fonts, reserialize every scene, change build order, commit caches, or modify existing `.meta` GUIDs. Do not push/merge unless instructed. Keep the audit and implementation notes updated.

## 12. Acceptance tests and validation

Use deterministic edit-mode/pure logic tests where available and the repository's native Unity editor/play-mode harnesses for serialized wiring. Verify test framework availability before adding dependencies. Test saves in isolated storage or a test profile; never reset a real player profile. Inspect and compile in Unity `6000.2.6f2` (or the current project version if changed).

| ID | Scenario | Expected result |
| --- | --- | --- |
| P0-01 | Fresh install | First mission only available; later cards locked. |
| P0-02 | Start/enter Level 1 without completing it | No completion flag or Level 2 unlock. |
| P0-03 | Complete Level 1 via actual objectives | One committed completion, Level 2 unlocked; result view reflects actual mission. |
| P0-04 | Fail Level 2 | Level 3 remains locked; retry loads Level 2 with a new attempt. |
| P0-05 | Complete Memo Meltdown and choose Next | Sinus Secrets loads when eligible; no hardcoded exit. |
| P0-06 | Replay Level 2 after reaching Level 8 | Continue still targets campaign frontier; old completion persists. |
| P0-07 | Fail a previously completed mission | Its completion and all prior unlocks remain intact. |
| P0-08 | Relaunch after success | Committed completion and next unlock restored. |
| P0-09 | Duplicate/stale success or failure callback | One terminal result; no double save, unlock or rewards. |
| P0-10 | Victory and lethal damage in same frame | Only one terminal result; existing terminal guard respected. |
| P0-11 | Build Settings reordered | Stable mission records and catalog order unchanged. |
| P0-12 | Legacy migration, repeated startup, ambiguous flag | Known progress imported once; ambiguous access preserved where possible; no fabricated rewards. |
| P0-13 | Final mission completed | Campaign-complete state; no out-of-range scene load; replay remains possible. |
| P0-14 | Append a new required mission | Existing completion retained; appended mission available after prerequisite. |
| P0-15 | Locked/disabled featured or selected mission | Launch blocked; useful UI feedback. |
| P0-16 | Scene load fails | Navigation buttons recover; no stale transition state. |
| P0-17 | Save fails or app closes during commit | Last good save retained; no falsely confirmed result; safe reconciliation/retry. |
| P0-18 | Mission select from completion | Main menu opens Missions once; correct state and focus. |
| P0-19 | All enabled missions: start, objective completion, terminal result, retry/menu/next | Scene-local callbacks and catalog mapping verified per mission. |
| P0-20 | Mission Failed regression, pause and touch layout | Existing failure camera/overlay and input locks preserved; both result overlays readable at 16:9, 19.5:9 and 4:3. |
| P1-01 | Unknown metric or reward | Not applicable/unavailable, not fabricated zero or grant. |
| P1-02 | Multiple frames of detection/duplicate kill callback | Counts follow documented episode/unique-event rules. |
| P1-03 | Pause then resume | Active-play timer excludes pause. |
| P1-04 | Replay and duplicate/retried reward requests | Exactly the approved XP/coin policy; no duplicate receipt grant. |
| P2-01 | Account switching, offline/reconnect, concurrent devices | No data leak, rollback, duplicate rewards or unverified sync claims. |

Add an editor audit that reports all catalog entries, scene paths, active build availability, missing components, existing completion events, and any remaining legacy progression writers. Produce a per-mission report for all 12 enabled levels, recording pass/fail/not-run rather than treating structural checks as full playthroughs. Physical-device swipes, performance and signed mobile builds are separate QA gates. Never mark tests passed without executing them.

## 13. Required deliverables / handoff

- Runtime code and serialized catalog/save integration with stable IDs.
- Updated affected menu, mission and completion prefabs/scenes; compatibility wrappers where necessary.
- Editor setup/validation tools and automated regression tests following repository conventions.
- `Docs/MissionProgression.md`: actual architecture, state transitions, scene setup, adding a new mission, migration, test commands and known limitations.
- `Docs/MissionProgression-validation.txt` (or existing log convention): date, Unity version, branch/commit, test commands, results, per-mission matrix and device/live-backend tests not run.
- Final change summary: modified files, migrated callbacks, implementation choices, exact test results, unresolved issues and next steps.

### Codex execution directive

Implement P0 as the immediate task. Read this specification and the referenced repository files. Confirm the baseline by inspection; reuse existing systems and approved UI assets. Do not stop at documentation or isolated placeholder scripts: wire the actual runtime, scenes and menu callbacks. Prefer the smallest compatible architecture that satisfies the invariants. Validate the 12 enabled mission entries and preserve existing player behavior. Record each test actually run and distinguish blocked or unrun tests. Leave XP amounts/rank thresholds and cloud deployment as explicit follow-up decisions rather than inventing values or credentials. Do not push changes, alter live backend configuration or reset player data without separate authorization.

---

**Source notes:** [Audited commit](https://github.com/h4sashi/lt_ahmed/commit/2776465532363bdb86b3c14c64dcdd47c021e683) · [Build Settings](https://github.com/h4sashi/lt_ahmed/blob/Solana/ProjectSettings/EditorBuildSettings.asset) · [Scripts](https://github.com/h4sashi/lt_ahmed/tree/Solana/Assets/Scripts) · [Existing Docs](https://github.com/h4sashi/lt_ahmed/tree/Solana/Docs). The baseline was reviewed statically in GitHub; no Unity runtime execution was performed for this specification. Proposed class names, IDs, continuation rules and milestone priorities are implementation recommendations, not claims of already existing code.
