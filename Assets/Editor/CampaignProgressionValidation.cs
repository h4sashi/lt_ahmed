using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using LtAhmed.Progression;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Native Editor harness: no added test dependency and no real profile/preferences writes.
[InitializeOnLoad]
public static class CampaignProgressionValidation
{
    const string Request = "Library/CampaignProgression-Validate.request";
    public const string Report = "Logs/campaign-progression-validation.txt";
    static readonly StringBuilder report = new StringBuilder();
    static int checks;
    sealed class MemoryStore : ICampaignSaveStore
    {
        public CampaignSaveData saved; public bool fail; public int writes, backups;
        public CampaignSaveData Load() => saved == null ? null : CampaignSaveStore.Clone(saved);
        public void Save(CampaignSaveData data) { if (fail) throw new IOException("Injected disk failure"); saved = CampaignSaveStore.Clone(data); writes++; }
        public void BackupLegacy(string value) { backups++; }
    }
    [Serializable] sealed class TestEnvelope { public string payload, checksum; }
    static CampaignProgressionValidation() { EditorApplication.update += Tick; }
    static void Tick()
    {
        if (!File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        File.Delete(Request); Run();
    }
    static void Check(bool condition, string message)
    {
        checks++; report.AppendLine((condition ? "PASS: " : "FAIL: ") + message);
        if (!condition) throw new Exception(message);
    }
    static MissionCatalog TestCatalog(int count = 3)
    {
        var c = ScriptableObject.CreateInstance<MissionCatalog>();
        for (int i = 1; i <= count; i++) c.missions.Add(new MissionDefinition {
            missionId = "T" + i, displayName = "Mission " + i, scenePath = "Assets/Test" + i + ".unity", description = "Test objective", campaignOrder = i
        });
        return c;
    }
    static MissionResult Result(MissionSession s) => new MissionResult { attemptId = s.AttemptId, missionId = s.MissionId, completedUtc = DateTime.UtcNow.ToString("O"), objective = "Verified test objective" };
    static void Win(CampaignProgression p, string id)
    {
        var s = p.BeginAttempt(id);
        Check(s != null && p.TryCommitSuccess(s, Result(s)) == CommitResult.Committed, "Commit " + id);
    }
    [MenuItem("Tools/Lt. Ahmed/Campaign/Run isolated logic and scene audit")]
    public static void Run()
    {
        checks = 0; report.Clear();
        report.AppendLine("UTC " + DateTime.UtcNow.ToString("O") + " | Unity " + Application.unityVersion);
        try { RunLogic(); Audit(); report.AppendLine("PASS: " + checks + " executed checks. Scene structure does not prove a full playthrough."); }
        catch (Exception error) { report.AppendLine("FAIL: " + error); Debug.LogException(error); }
        Directory.CreateDirectory(Path.GetDirectoryName(Report)); File.WriteAllText(Report, report.ToString());
        Debug.Log(report.ToString());
    }
    // Suitable for a minimal isolated Unity batch project as well as the full Editor.
    public static void RunLogicBatch()
    {
        checks = 0; report.Clear();
        try { RunLogic(); report.AppendLine("PASS: " + checks + " logic checks"); }
        catch (Exception error) { report.AppendLine("FAIL: " + error); File.WriteAllText("logic-results.txt", report.ToString()); EditorApplication.Exit(1); return; }
        File.WriteAllText("logic-results.txt", report.ToString()); EditorApplication.Exit(0);
    }
    public static void RunLogic()
    {
        var c = TestCatalog(); var store = new MemoryStore();
        var p = new CampaignProgression(c, store, "test", m => true);
        Check(p.Ready && p.CanLaunch("T1") && !p.CanLaunch("T2"), "P0-01 fresh profile first mission only");
        var s = p.BeginAttempt("T1");
        Check(s != null && p.GetMissionState("T1") == MissionState.Available && !p.CanLaunch("T2"), "P0-02 entry grants no completion/unlock");
        var r = Result(s);
        Check(p.TryCommitSuccess(s, r) == CommitResult.Committed && p.CanLaunch("T2"), "P0-03 atomic win and next unlock");
        int writes = store.writes;
        Check(p.TryCommitSuccess(s, r) == CommitResult.AlreadyCommitted && !p.TryCommitFailure(s) && store.writes == writes, "P0-09 duplicate success and delayed failure write nothing");
        var exposed = s.Result; exposed.objective = "Tampered";
        Check(s.Result.objective != "Tampered" && p.Snapshot.receipts[0].objective != "Tampered", "Exposed results cannot mutate committed receipts");
        Check(p.Snapshot.missions.Find(m => m.missionId == "T1").completionCount == 1 && p.Snapshot.receipts.Count == 1, "One completion and receipt per attempt");
        var failed = p.BeginAttempt("T2");
        Check(p.TryCommitFailure(failed) && !p.CanLaunch("T3") && p.TryCommitSuccess(failed, Result(failed)) == CommitResult.Rejected, "P0-04 failure blocks victory/unlock");
        var retry = p.BeginAttempt("T2");
        Check(retry.AttemptId != failed.AttemptId, "Retry creates a fresh attempt ID");
        Check(p.TryCommitSuccess(retry, Result(retry)) == CommitResult.Committed, "Retry can complete");
        var replay = p.BeginAttempt("T1");
        Check(replay.Mode == LaunchMode.Replay && p.GetContinueMission().missionId == "T3", "P0-06 replay does not move Continue");
        Check(p.TryCommitFailure(replay) && p.CanLaunch("T3") && p.GetMissionState("T1") == MissionState.Completed, "P0-07 failed replay preserves progress");
        p = new CampaignProgression(c, store, "test", m => true);
        Check(p.CanLaunch("T3") && p.GetMissionState("T2") == MissionState.Completed, "P0-08 relaunch restores commits");
        c.missions.Reverse();
        p = new CampaignProgression(c, store, "test", m => true);
        Check(p.GetContinueMission().missionId == "T3" && p.GetNextMission("T1").missionId == "T2", "P0-11 list/build order does not reinterpret stable records");
        Win(p, "T3");
        Check(p.CampaignCompleted && p.GetContinueMission() == null && p.GetNextMission("T3") == null && p.CanLaunch("T1"), "P0-13 campaign ends with replay available");
        c.missions.Add(new MissionDefinition { missionId = "T4", displayName = "Appended", campaignOrder = 4, scenePath = "Assets/Test4.unity", description = "Appended mission" }); c.catalogVersion++;
        p = new CampaignProgression(c, store, "test", m => true);
        Check(p.CanLaunch("T4") && !p.CampaignCompleted && p.GetContinueMission().missionId == "T4", "P0-14 appended mission unlocks after completed predecessor");
        c.missions.Add(new MissionDefinition { missionId = "INSERT", displayName = "Inserted", campaignOrder = 0, scenePath = "Assets/Insert.unity", description = "New prerequisite" });
        // Insert between T1 and T2 without changing their IDs.
        foreach (var m in c.missions) if (m.missionId != "T1") m.campaignOrder += 1;
        c.missions.Find(m => m.missionId == "INSERT").campaignOrder = 2;
        p = new CampaignProgression(c, store, "test", m => true);
        Check(p.CanLaunch("INSERT") && p.CanLaunch("T4"), "Insertion never revokes previously granted access");
        var partial = p.BeginAttempt("T4"); var partialResult = Result(partial);
        store.fail = true; int receipts = p.Snapshot.receipts.Count;
        Check(p.TryCommitSuccess(partial, partialResult) == CommitResult.SaveFailed && partial.Outcome == AttemptOutcome.SuccessPendingSave && p.Snapshot.receipts.Count == receipts, "P0-17 save failure retains last committed data and pending result");
        Check(!p.TryCommitFailure(partial), "Pending victory cannot become a failure");
        store.fail = false;
        Check(p.TryCommitSuccess(partial, partialResult) == CommitResult.Committed && p.Snapshot.receipts.Count == receipts + 1, "Retry save commits the same result exactly once");
        var abandoned = p.BeginAttempt("T1"); p.Abandon(abandoned);
        Check(p.TryCommitSuccess(abandoned, Result(abandoned)) == CommitResult.Rejected, "Abandoned callback is stale");
        var active = p.BeginAttempt("T1"); var stale = p.BeginAttempt("T1");
        Check(p.TryCommitSuccess(active, Result(active)) == CommitResult.Rejected, "New entry invalidates old playing attempt");
        var mismatch = Result(stale); mismatch.missionId = "T2";
        Check(p.TryCommitSuccess(stale, mismatch) == CommitResult.Rejected, "Mismatched mission result rejected");
        var other = new CampaignProgression(c, new MemoryStore(), "account:other", m => true);
        Check(other.TryCommitSuccess(stale, Result(stale)) == CommitResult.Rejected && !other.CanLaunch("T2"), "Account scopes and attempt ownership are isolated");
        Check(p.Snapshot.receipts.All(x => x.eliminations == -1 && x.detections == -1 && x.elapsedSeconds == -1 && x.collectedCoins == -1), "P1-01 unavailable metrics stay unknown");
        var v = other.BeginAttempt("unknown", true);
        Check(v.Mode == LaunchMode.Validation && other.TryCommitSuccess(v, Result(v)) == CommitResult.ValidationOnly && other.Snapshot.receipts.Count == 0, "Unknown editor mission cannot persist progression");
        Check(other.BeginAttempt("unknown") == null && !other.CanLaunch("T4"), "P0-15 unavailable/locked mission cannot launch");
        var release = TestCatalog(); release.missions[1].availableInRelease = false;
        var q = new CampaignProgression(release, new MemoryStore(), "test", m => true); Win(q, "T1");
        Check(q.GetNextMission("T1").missionId == "T3" && q.CanLaunch("T3") && !q.CanLaunch("T2"), "Disabled entries are skipped without granting access");
        var unavailable = new CampaignProgression(TestCatalog(), new MemoryStore(), "test", m => m.missionId != "T2"); Win(unavailable, "T1");
        Check(unavailable.CanLaunch("T3") && !unavailable.CanLaunch("T2"), "Build availability is validated independently of ordering");
        var legacyCatalog = TestCatalog(12); for (int i = 0; i < 12; i++) legacyCatalog.missions[i].missionId = CampaignLegacyMigration.BaselineIds[i];
        var legacyStore = new MemoryStore();
        var legacy = new CampaignProgression(legacyCatalog, legacyStore, "guest", m => true, i => i == 4, "Assets/Test4.unity");
        Check(legacy.CanLaunch("LTA_004") && legacy.GetMissionState("LTA_004") == MissionState.Available && !legacy.CanLaunch("LTA_005") && legacy.Snapshot.receipts.Count == 0, "P0-12 ambiguous flags preserve access without verified completion");
        Check(legacy.Snapshot.lastPlayedMissionId == "LTA_004" && legacy.GetContinueMission().missionId == "LTA_001", "Legacy resume seeds metadata only, not continuation");
        legacy = new CampaignProgression(legacyCatalog, legacyStore, "guest", m => true, i => true);
        Check(legacyStore.backups == 1 && !legacy.CanLaunch("LTA_005"), "Legacy import is idempotent");
        var account = new CampaignProgression(legacyCatalog, new MemoryStore(), "account:test", m => true, i => true);
        Check(!account.CanLaunch("LTA_002"), "Guest legacy flags never import into authenticated profile");
        var bad = new MemoryStore { saved = new CampaignSaveData { profileScope = "test", schemaVersion = 999 } };
        Check(!new CampaignProgression(TestCatalog(), bad, "test", m => true).Ready && bad.writes == 0, "Unsupported schema blocks without resetting progress");
        var observed = new CampaignProgression(TestCatalog(), new MemoryStore(), "observer-test", m => true);
        var observedAttempt = observed.BeginAttempt("T1");
        observed.Changed += () => { throw new InvalidOperationException("Injected observer failure"); };
        Check(observed.TryCommitSuccess(observedAttempt, Result(observedAttempt)) == CommitResult.Committed && observed.CanLaunch("T2"), "Presentation observer failure cannot undo or hide a committed transaction");
        ProductionCatalogChecks();
        DiskChecks();
        UnityEngine.Object.DestroyImmediate(c); UnityEngine.Object.DestroyImmediate(release); UnityEngine.Object.DestroyImmediate(legacyCatalog);
    }
    static void ProductionCatalogChecks()
    {
        var c = Resources.Load<MissionCatalog>("Progression/MissionCatalog");
        Check(c != null && c.missions.Count == 12, "Production catalog contains all twelve stable identities");
        var p = new CampaignProgression(c, new MemoryStore(), "production-catalog-test", m => true);
        foreach (var mission in p.PlayableMissions)
        {
            Win(p, mission.missionId);
            if (mission.missionId == "LTA_005") Check(p.GetNextMission(mission.missionId)?.missionId == "LTA_006", "P0-05 Memo Meltdown advances to Sinus Secrets");
            if (mission.missionId == "LTA_010") Check(p.GetNextMission(mission.missionId)?.missionId == "LTA_012", "Current release skips disabled Keyboard without reassigning Alveoli identity");
        }
        Check(p.CampaignCompleted && p.GetNextMission("LTA_012") == null && !p.CanLaunch("LTA_011"), "Production release ends at Alveoli with disabled scene still excluded");
    }
    static void DiskChecks()
    {
        string dir = Path.Combine(Path.GetTempPath(), "lt-ahmed-campaign-tests-" + Guid.NewGuid().ToString("N"));
        try
        {
            var store = new CampaignSaveStore(dir, "test");
            var c = TestCatalog(); var p = new CampaignProgression(c, store, "test", m => true); Win(p, "T1");
            var restored = new CampaignProgression(c, new CampaignSaveStore(dir, "test"), "test", m => true);
            Check(restored.CanLaunch("T2") && restored.Snapshot.receipts.Count == 1, "Disk save reload validates committed receipt and unlock");
            string file = Path.Combine(dir, CampaignSaveStore.Hash("test") + ".json");
            File.Copy(file, file + ".pending", true); File.WriteAllText(file, "interrupted/corrupt");
            restored = new CampaignProgression(c, store, "test", m => true);
            Check(restored.CanLaunch("T2"), "Flushed pending transaction recovers after interrupted replacement");
            File.Delete(file + ".pending");
            restored = new CampaignProgression(c, store, "test", m => true);
            Check(restored.Ready, "Valid backup recovers when the main file is corrupt");
            var future = new CampaignSaveData { profileScope = "test", schemaVersion = 999, revision = 999 };
            string futurePayload = JsonUtility.ToJson(future);
            File.WriteAllText(file, JsonUtility.ToJson(new TestEnvelope { payload = futurePayload, checksum = CampaignSaveStore.Hash(futurePayload) }));
            restored = new CampaignProgression(c, store, "test", m => true);
            Check(!restored.Ready, "Future disk schema blocks instead of rolling back to an older backup");
            File.WriteAllText(file, "interrupted/corrupt");
            File.WriteAllText(file + ".bak", "corrupt backup");
            restored = new CampaignProgression(c, store, "test", m => true);
            Check(!restored.Ready && File.ReadAllText(file) == "interrupted/corrupt", "All-corrupt saves block; original evidence retained");
            UnityEngine.Object.DestroyImmediate(c);
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }
    public static void Audit()
    {
        var catalog = AssetDatabase.LoadAssetAtPath<MissionCatalog>(CampaignProgressionSetup.CatalogPath);
        Check(catalog != null, "Serialized production catalog exists"); catalog.Validate();
        int enabled = 0;
        foreach (var m in catalog.Ordered)
        {
            bool inBuild = EditorBuildSettings.scenes.Any(s => s.enabled && s.path == m.scenePath);
            Check(File.Exists(m.scenePath), m.missionId + " scene exists: " + m.scenePath);
            Check(!m.availableInRelease || inBuild, m.missionId + " release/build availability agrees");
            if (inBuild) enabled++;
            var scene = EditorSceneManager.OpenPreviewScene(m.scenePath);
            try
            {
                var roots = scene.GetRootGameObjects();
                var managers = roots.SelectMany(g => g.GetComponentsInChildren<GameManager>(true)).ToArray();
                Check(managers.Length == 1, m.missionId + " has one GameManager including inactive objects");
                var manager = managers[0];
                var office = roots.SelectMany(g => g.GetComponentsInChildren<OfficeMissionFlow>(true)).FirstOrDefault();
                var arrows = roots.SelectMany(g => g.GetComponentsInChildren<ArrowTrigger>(true)).ToArray();
                int terminals = arrows.Sum(a => Enumerable.Range(0, a.onTrigger.GetPersistentEventCount()).Count(i => a.onTrigger.GetPersistentMethodName(i) == "MissionComplete" && a.onTrigger.GetPersistentTarget(i) == manager));
                Check(terminals > 0 || office != null, m.missionId + " scene-authored completion route found");
                Check(manager.requiredObjectives.All(o => o != null && o.gameObject.scene == scene), m.missionId + " required objective references are local");
                if (m.missionId != "LTA_009" && m.missionId != "LTA_010") Check(manager.requiredObjectives.Length > 0, m.missionId + " required objective chain bound");
                Check(m.Thumbnail != null, m.missionId + " exact-name mission artwork resolves");
                report.AppendLine("MISSION " + m.missionId + " | " + m.scenePath + " | enabled=" + inBuild + " | terminalCallbacks=" + terminals + " | office=" + (office != null) + " | STRUCTURE PASS | PLAYTHROUGH NOT RUN");
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
        report.AppendLine("Enabled catalog missions: " + enabled + "; disabled LTA_011 remains outside this release.");
        foreach (string file in Directory.GetFiles("Assets/Scripts", "*.cs", SearchOption.AllDirectories))
        {
            string source = File.ReadAllText(file);
            Check(!System.Text.RegularExpressions.Regex.IsMatch(source, @"PlayerPrefs\.SetInt\s*\(\s*""Level_"), "No legacy completion writer: " + file);
        }
        Check(Resources.Load<GameObject>(GameManager.MissionCompleteResource) != null, "Production completion prefab resolves");
        Check(Resources.Load<GameObject>(MissionSelectScreen.Resource) != null, "Production mission selector prefab resolves");
    }
}
