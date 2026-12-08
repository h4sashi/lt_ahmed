# Mission progression

P0 runtime integration uses the existing gameplay, horizontal mission cards, and shared result/failure prefabs. The catalog is `Assets/Resources/Progression/MissionCatalog.asset`. Its permanent IDs LTA_001–LTA_012 are independent of scene/build indexes. `campaignOrder` controls ordering; explicit release availability and actual build inclusion both control launch eligibility.

The checkout remains on `Solana`, audited commit `2776465532363bdb86b3c14c64dcdd47c021e683`, Unity **6000.2.6f2**. There were extensive uncommitted scene/UI changes before this implementation. In particular, current Build Settings disables **KEYBOARD KAMIKAZE 1** and places Alveoli at enabled build index 11. This implementation preserves that change: LTA_011 is retained, excluded from the current release, and LTA_012 remains Alveoli. There are **11 enabled release missions**, not 12. No disabled scene has been enabled and no build order has been changed by this work. Full campaign playthrough/device acceptance remains a release QA gate; consult the validation record for executed checks.

## Runtime authority

`CampaignProgression` implements eligibility, ordered continuation, unlocks, attempt receipts, and transactions. It takes a catalog, an `ICampaignSaveStore`, and an availability predicate. `CampaignProgressionManager` supplies the production catalog, build checks, and the current profile. It retains a separate service per profile during the application session. Menu scene loads, Featured Mission, Play/New Game, the legacy selector, and Next all check this same authority immediately before loading.

`GameManager` remains the scene's terminal owner. Its `Start` begins a unique attempt; retry reloads the scene and creates a fresh ID. Menu previews create no attempts. A success result has that same attempt ID throughout persistence and presentation. `GameManager.MissionComplete()` remains available to serialized UnityEvents but requires authorization from the actual terminal path and the scene's authored prerequisite references. `LevelManager.CompleteLevel()` is a compatibility wrapper through this guarded path; there is no completion-granting `Start()`.

The scene bindings are deliberately small:

- Nine standard kill/package missions bind their first authored `MissionObjective` as a prerequisite, then finish through their existing extraction `ArrowTrigger.onTrigger` UnityEvent.
- Silent Whirlwind and Arcane Breeze retain their traversal-trigger conditions. They do not acquire an invented kill requirement.
- Keyboard Kamikaze retains `OfficeMissionFlow`: all guards, living/unpaused player, extraction readiness, and player proximity. It calls `CompleteOfficeExtraction` after its extraction objective succeeds. The retained legacy arrow cannot bypass this gate.

All 12 managers have explicit serialized prerequisite arrays. Existing objective text, timers, presentation, `onStart`, `onComplete`, extraction events, and failure cameras are preserved. `ArrowTrigger` is single-fire and refuses terminal callbacks before prerequisites or after death/failure. `ScoreSystem` dispatches its completion event once. Late dialogue/camera/trigger callbacks are gated after either terminal outcome. Existing player cleanup and guard/pause/input locks apply to success as well as failure; success never activates the failure camera.

A playing attempt can become failure, abandonment, or a pending success. Failure and abandonment do not write a win or unlock. After pending success, failure cannot replace the result. A successful transaction marks completion, increments its count, appends its receipt, records last played, and unlocks the next eligible entry together. A repeated successful callback performs no additional write. Stale/mismatched/foreign-profile attempts cannot commit.

## Persistence and recovery

Files live under `Application.persistentDataPath/CampaignV1/<SHA256(profileScope)>.json`. Schema 1 stores catalog version, revision, profile scope, per-ID access/completion/count/last result, last played, migration markers, and committed attempt receipts. Results and snapshots are copied when exposed. Removed/temporarily disabled mission records are retained.

The default scope is `guest`. Authenticated scope uses a hash of the existing logged-in PlayFab title-player entity ID, following the wallet's identity check; account IDs are not printed or stored as filenames. Guest state never imports into an authenticated scope. These are **local account-separated files**, with no account sync or cross-device claim. Switching profiles never authorizes the previous profile's attempt to commit to the newly selected profile. Returning to the original profile allows its pending result to retry while that session still exists.

`CampaignSaveStore` writes a checksummed JSON envelope to a same-directory `.pending` file and flushes it to disk, then uses atomic file replacement with `.bak`. On load it validates the main, pending, and backup envelopes and selects the highest valid revision. A fully flushed pending transaction can reconcile after interruption. If no existing candidate is valid, or schema/profile validation fails, the service blocks instead of creating a fresh profile. Original files remain for recovery. The checksum detects corruption; it is not an anti-cheat signature.

A failed success save leaves the previous committed state in memory, freezes the terminal attempt, and shows **RESULT NOT SAVED** with **RETRY SAVE**. The shared view does not fire its committed-completion event while pending, and Next/Missions cannot advance it. Retry commits the same frozen result/ID; it does not create another attempt. Main Menu remains available to leave the unsaved result. A complete flushed pending file may recover on the next startup; a write that never reached disk cannot recover an in-scene win. No pickups are confiscated or granted again.

There is no destructive reset attached to New Game. App-level reset/profile deletion is outside this change. Disk-full/permission errors surface through the menu/result error paths. Atomic replacement and signed mobile builds still need device validation on the target OS.

## Legacy migration

The frozen index-to-ID table is the audited baseline's 1–12 mapping in `CampaignLegacyMigration`. It never reads today's build order to reinterpret old flags. `LevelManager.Start()` historically wrote `Level_` on entry (active instances were found in multiple scenes), so none of these unversioned flags is sufficient proof of victory. Present flags preserve access to the baseline-mapped mission with `legacyAccess=true`; they import no completion, count, statistics, XP, coins, or receipt. They do not unlock the following mission as if a win had occurred. Development builds log these ambiguous cases.

`Campaign.ResumeScene` can initialize **last played only**. It neither proves completion nor overrides Continue. Before migration the known raw flag indexes and resume value are copied to `<save>.legacy.json`; original PlayerPrefs remain untouched. The new record's migration marker is committed with the import. Repeated startup does not import again. Failure to back up/save blocks initialization rather than losing existing progress.

The repository does not provide version tags for other historical build orders. This migration is an access-only compatibility policy for the known baseline, not a claim that every historical ordering can be identified. In particular, an unversioned Level_11 cannot distinguish the old Keyboard slot from a later Alveoli index; it is not upgraded into a verified completion. Other historical layouts require a separately identified mapping/policy.

## Navigation and presentation

Continue chooses the first incomplete, unlocked, build-available release entry in catalog order, independent of the last replayed scene. A completed mission stays completed after failure. Completing a replay cannot reduce access. Next uses catalog order, skipping entries outside the current release/build; Memo Meltdown can advance to Sinus Secrets. The last mission hides Next, announces campaign completion, and offers Missions/Main Menu. Completed-campaign Continue opens Missions for replay.

Featured Mission resolves to an eligible catalog entry, falling back to the frontier or first available mission when its older serialized scene is disabled/locked. New Game starts the first mission and preserves campaign/inventory. Actual menu load exceptions restore interaction, the transition veil, and carousel navigation. Result navigation accepts one pending submission and restores buttons through `NavigationFailed` on failure.

Mission Select after success uses the existing one-shot `GameManager.ConsumeMissionSelectionRequest()` and loads the real Game_Menu Missions page. Main Menu opens Home. The intent clears on consumption or failed navigation. The existing carousel uses stable IDs, actual catalog ordinals, thumbnails, and Locked/Available/Completed state. It selects the frontier on entry, refreshes from committed changes/profile switches, and reuses the existing touch/mouse ScrollRect/EventSystem. The older global swipe selector is disabled while the imported carousel is active.

Production prefabs are the pre-existing Resources prefabs under `LtAhmedMissionCompleteUI` and `LtAhmedMissionSelectUI`. Their existing runtime instantiation/menu bindings are reused. No example component owns progression; the imported artwork/fonts are not regenerated. Missing art leaves the image hidden through the existing view fallback.

Performance values remain unknown (`-1`); guest and validation rewards remain NotApplicable. Authenticated completion XP uses the separate confirmed-receipt integration below. Earlier uncommitted UI code displayed scene scans and `totalCash`; these are not yet verified committed statistics or confirmed account-wallet earnings. The separate [player XP integration](PlayerXP.md) now implements the approved first-win policy (50 × permanent mission number) and 15 XP per successful replay, with a durable local outbox, transactional server ledger and confirmed-receipt presentation. Backend publication and live validation are pending. Rank thresholds and completion coins remain undefined. P1 remains incomplete pending measured statistics, rank policy and real account/gameplay validation; campaign records are not cloud synchronized. P2 needs approved campaign server storage/reconciliation and real multi-device testing.

## Adding or changing a mission

1. Add a definition to the existing catalog with a new permanent ID. Never recycle a removed ID. Author exact scene path, explicit order, display name, description, optional sprite override, and release availability.
2. Include approved release scenes in Build Settings through the normal release process. The installer does not enable them. Supply `Resources/MissionSnapshots/<exact scene name>` or a thumbnail override.
3. Keep the scene's real objective chain; bind only its required prerequisite stages to `GameManager.requiredObjectives`. Use the existing extraction terminal event, or explicitly integrate a new authored terminal gate rather than calling the view directly.
4. Increment the catalog version and run the editor audit and native tests. The setup tool preserves the existing catalog and refuses to regenerate permanent IDs.

Existing unlocks are monotonic. An appended mission unlocks when its preceding current required mission is complete. For an insertion/reorder, previously granted access is never revoked; a new inserted mission becomes available once its current predecessor is complete (or immediately if it is now first). Players may therefore retain access beyond a newly inserted incomplete prerequisite. This grandfathering policy is intentional; old completion records keep their original IDs. Disabled/non-build entries are not current prerequisites. Re-enabling an entry preserves its record and applies the current predecessor rule.

## Validation tools

Run the serialized audit:

```sh
python3 Tools/audit_campaign_progression.py
```

Run the production logic/store tests in an isolated native Unity project, with no extra package dependencies:

```sh
python3 Tools/prepare_campaign_progression_validation.py
/Applications/Unity/Hub/Editor/6000.2.6f2/Unity.app/Contents/MacOS/Unity \
  -batchmode -nographics -projectPath /private/tmp/lt-ahmed-campaign-validation \
  -executeMethod CampaignProgressionValidation.RunLogicBatch \
  -logFile /private/tmp/lt-ahmed-campaign-unity.log
```

Results: `/private/tmp/lt-ahmed-campaign-validation/logic-results.txt`. All disk tests use unique temporary directories.

The independent presentation fixture exercises the real completion/carousel runtime scripts and prefab/font/sprite dependencies. Only the menu/gameplay bridge is removed from the fixture copy of the carousel prefab, allowing controlled view data with no player-profile or world access:

```sh
python3 Tools/prepare_campaign_presentation_validation.py
/Applications/Unity/Hub/Editor/6000.2.6f2/Unity.app/Contents/MacOS/Unity \
  -batchmode -projectPath /private/tmp/lt-ahmed-campaign-presentation \
  -executeMethod CampaignPresentationValidation.Run \
  -logFile /private/tmp/lt-ahmed-campaign-presentation.log
```

Results/screenshots: `/private/tmp/lt-ahmed-campaign-presentation/presentation-results.txt`, `completion-*.png`, `missions-*.png`. This fixture tests both missing-art fallback and three access states; actual scene artwork is separately verified by the production scene audit.

In the main editor, **Tools > Lt. Ahmed > Campaign > Run isolated logic and scene audit** performs native catalog/scene/prefab checks, including inactive objects. Alternatively create `Library/CampaignProgression-Validate.request` after compilation. It opens preview scenes without saving them and writes `Logs/campaign-progression-validation.txt`. **Verify or install integration** updates only differing required-objective bindings, refuses dirty scenes, preserves existing production UI/art, and logs changed assets to `Logs/campaign-install.txt`. The supplied catalog and scene references are already installed.

After the updated scripts have compiled, native UI regression requests are:

```sh
touch Library/MissionCompleteProgression-Validate.request
# After completion validation has left Play mode:
touch Library/MissionSelectProgression-Validate.request
```

These updated harnesses use unique temporary campaign profiles across domain reloads and clear their editor-only override on exit. The new request names distinguish them from the old pre-progression compiled harness. They inject controlled authored objective/terminal callbacks to test the integration and real UI/navigation/layout; this is not a full enemy/package gameplay playthrough. Layout/screenshot checks cover 1920×1080, 2340×1080, and 1440×1080. Do not queue multiple Play-mode harnesses at once.

The Mission Failed harness also uses an isolated profile; with a gameplay scene open outside Play mode, create `Library/MissionFailedProgression-Validate.request` after compilation for native failure-camera/retry testing. The canonical `Tools/MissionFailedValidation.cs` and Editor copy share this updated entry point. Full gameplay walkthroughs for every enabled mission, physical-device swipes/notches/performance, signed mobile builds, and live account/backend tests remain separate gates. Neither structural auditing nor callback injection establishes those passes.
