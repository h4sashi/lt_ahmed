using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using LtAhmed.Progression;
using UnityEditor;

// Injected transports only: no real accounts, credentials, preferences, or player saves are touched.
public static class PlayerXPValidation
{
    sealed class Transport : IPlayerXPTransport
    {
        public int Reads, Initializations;
        public Action<string> ReadOK, ReadError, InitOK, InitError;
        public bool ThrowOnRead, ThrowOnInitialize;
        public void Read(Action<string> ok, Action<string> fail)
        {
            Reads++; ReadOK = ok; ReadError = fail;
            if (ThrowOnRead) throw new IOException("Injected read failure");
        }
        public void Initialize(Action<string> ok, Action<string> fail)
        {
            Initializations++; InitOK = ok; InitError = fail;
            if (ThrowOnInitialize) throw new IOException("Injected initialization failure");
        }
    }
    static int checks;
    static readonly StringBuilder report = new StringBuilder();
    static void Check(bool condition, string label)
    {
        checks++; report.AppendLine((condition ? "PASS: " : "FAIL: ") + label);
        if (!condition) throw new Exception(label);
    }
    static string Record(int xp, string player = "A") => "{\"schemaVersion\":1,\"playerId\":\"" + player + "\",\"xp\":" + xp + "}";

    [MenuItem("Tools/Lt. Ahmed/Player XP/Run isolated account tests")]
    public static void Run()
    {
        bool passed = Execute();
        Directory.CreateDirectory("Logs");
        File.WriteAllText("Logs/player-xp-validation.txt", report.ToString());
        if (!passed) UnityEngine.Debug.LogError(report.ToString());
        else UnityEngine.Debug.Log(report.ToString());
    }
    public static void RunBatch()
    {
        bool passed = Execute();
        File.WriteAllText("player-xp-results.txt", report.ToString());
        EditorApplication.Exit(passed ? 0 : 1);
    }
    static bool Execute()
    {
        checks = 0; report.Clear();
        report.AppendLine("UTC " + DateTime.UtcNow.ToString("O") + " | Unity " + UnityEngine.Application.unityVersion);
        try { Tests(); OutboxTests(); report.AppendLine("PASS: " + checks + " checks. No live PlayFab requests made."); return true; }
        catch (Exception error) { report.AppendLine("FAIL: " + error); return false; }
    }
    static void Tests()
    {
        var account = new PlayerXPAccount();
        account.Refresh();
        Check(!account.IsReady && account.XP == null && !account.IsBusy, "Signed out has unknown XP and performs no request");
        var a = new Transport();
        account.Bind("A", a, () => true); account.Refresh(); account.Refresh();
        Check(a.Reads == 1 && account.IsBusy && !account.IsReady, "Loading suppresses duplicate requests");
        a.ReadOK(Record(125));
        Check(account.IsReady && account.XP == 125 && !account.IsBusy && a.Initializations == 0, "Existing server XP loads without initialization");
        account.Refresh(); a.ReadError("offline");
        Check(!account.IsReady && account.XP == 125 && a.Initializations == 0 && !account.IsBusy, "Read failure preserves last value but marks it unavailable; no overwrite");
        account.Refresh(); a.ReadOK(Record(150));
        Check(account.IsReady && account.XP == 150 && account.Error == null, "Refresh recovers and updates from server");

        var b = new Transport(); account.Bind("B", b, () => true);
        Check(!account.IsReady && account.XP == null && account.Error == null, "Switching accounts clears prior XP immediately");
        account.Refresh(); b.ReadOK(null);
        Check(b.Initializations == 1 && account.IsBusy && account.XP == null, "Missing key waits for authenticated server initialization");
        b.InitOK(Record(0, "B"));
        Check(account.IsReady && account.XP == 0, "Zero is shown only after server confirmation");

        a = new Transport(); account.Bind("A", a, () => true); account.Refresh();
        b = new Transport(); account.Bind("B", b, () => true); account.Refresh();
        a.ReadOK(Record(999)); a.ReadError("stale");
        Check(account.PlayerId == "B" && account.XP == null && account.IsBusy && account.Error == null, "Late success and error from another account are ignored");
        b.ReadOK(null);
        account.Bind(null, null, null); b.InitOK(Record(0, "B")); b.InitError("late");
        Check(account.PlayerId == null && account.XP == null && !account.IsBusy && account.Error == null, "Logout invalidates pending initialization callbacks");

        bool authenticated = true;
        a = new Transport(); account.Bind("A", a, () => authenticated); account.Refresh();
        authenticated = false; a.ReadOK(null);
        Check(a.Initializations == 0 && account.XP == null, "Changed credentials block initialization even before the next frame rebinds");
        authenticated = true;
        a = new Transport(); account.Bind("A", a, () => authenticated); account.Refresh();
        authenticated = false; a.ReadOK(Record(999));
        Check(account.XP == null, "Changed credentials block an old authenticated response");

        foreach (string invalid in new[] { "", "{broken", "null", "{}", Record(-1), Record(1, "B"),
            "{\"schemaVersion\":2,\"playerId\":\"A\",\"xp\":100}",
            "{\"schemaVersion\":1,\"playerId\":\"A\",\"xp\":1.5}",
            "{\"schemaVersion\":1,\"playerId\":\"A\",\"xp\":\"20\"}",
            "{\"schemaVersion\":1,\"playerId\":\"A\",\"xp\":2147483648}" })
        {
            a = new Transport(); account.Bind("A", a, () => true); account.Refresh(); a.ReadOK(invalid);
            Check(!account.IsReady && account.XP == null && account.Error != null && !account.IsBusy && a.Initializations == 0,
                "Malformed/foreign/future XP blocks load without resetting: " + invalid);
        }
        a = new Transport(); account.Bind("A", a, () => true); account.Refresh(); a.ReadOK(Record(int.MaxValue));
        Check(account.IsReady && account.XP == int.MaxValue, "Maximum supported XP is exact");
        a = new Transport(); account.Bind("A", a, () => true); account.Refresh(); a.ReadOK(null); a.InitError("not deployed");
        Check(!account.IsReady && account.XP == null && !account.IsBusy, "Undeployed CloudScript never fabricates a zero profile");
        account.Refresh(); a.ReadOK(null); a.InitOK(null);
        Check(!account.IsReady && account.Error != null && account.XP == null, "Missing initialization response stays unconfirmed");
        account.Refresh(); a.ReadOK(Record(12));
        Check(account.IsReady && account.XP == 12, "Retry after uncertain initialization fetches actual server state");
        a = new Transport { ThrowOnRead = true }; account.Bind("A", a, () => true); account.Refresh();
        Check(!account.IsBusy && account.Error != null && a.Initializations == 0, "Synchronous transport errors recover the loading state");
        a = new Transport { ThrowOnInitialize = true }; account.Bind("A", a, () => true); account.Refresh(); a.ReadOK(null);
        Check(!account.IsBusy && account.Error != null && account.XP == null, "Synchronous initialization errors stay unconfirmed");
        account.Changed += () => throw new Exception("Injected observer failure");
        a = new Transport(); account.Bind("A", a, () => true); account.Refresh(); a.ReadOK(Record(33));
        Check(account.IsReady && account.XP == 33, "A view exception cannot hide a confirmed server profile");
    }

    sealed class Store : ICampaignSaveStore
    {
        public CampaignSaveData Data;
        public bool Fail;
        public int Writes;
        public CampaignSaveData Load() => Data == null ? null : CampaignSaveStore.Clone(Data);
        public void Save(CampaignSaveData data) { if (Fail) throw new IOException("Injected save failure"); Data = CampaignSaveStore.Clone(data); Writes++; }
        public void BackupLegacy(string value) { }
    }
    static MissionResult WinResult(MissionSession session, string player = "A") => new MissionResult {
        attemptId = session.AttemptId, missionId = session.MissionId, xpPlayerId = player,
        xpPolicyVersion = string.IsNullOrEmpty(player) ? 0 : 1, objective = "Controlled success"
    };
    static MissionXPReceipt Ack(MissionResult result, int amount = 50) => new MissionXPReceipt {
        attemptId = result.attemptId, missionId = result.missionId, playerId = result.xpPlayerId,
        streamId = result.xpStreamId, sequence = result.xpSequence, confirmed = amount > 0, xpAwarded = amount
    };
    static void OutboxTests()
    {
        var catalog = UnityEngine.ScriptableObject.CreateInstance<MissionCatalog>();
        catalog.missions.Add(new MissionDefinition { missionId = "LTA_001", displayName = "Test mission", campaignOrder = 1,
            scenePath = "Assets/Test.unity", description = "Test objectives" });
        var store = new Store();
        var campaign = new CampaignProgression(catalog, store, "account:test", m => true);
        var session = campaign.BeginAttempt("LTA_001");
        Check(campaign.GetPendingXP("A") == null, "Entry alone has no XP pending");
        store.Fail = true;
        Check(campaign.TryCommitSuccess(session, WinResult(session)) == CommitResult.SaveFailed && campaign.GetPendingXP("A") == null,
            "A failed mission save creates no deliverable reward");
        store.Fail = false;
        Check(campaign.TryCommitSuccess(session, WinResult(session)) == CommitResult.Committed, "Retry saves completion and XP metadata together");
        var first = campaign.GetPendingXP("A");
        Check(first != null && first.xpSequence == 1 && first.xpStreamId.Length == 32 && first.attemptId == session.AttemptId,
            "Committed completion receives a persistent stream/sequence identity");
        Check(campaign.GetPendingXP("B") == null, "Another account cannot obtain the pending reward");
        int writes = store.Writes;
        campaign.TryCommitSuccess(session, WinResult(session));
        Check(store.Writes == writes && campaign.Snapshot.xpSequence == 1, "Duplicate success creates no new XP sequence");
        campaign = new CampaignProgression(catalog, store, "account:test", m => true);
        Check(campaign.GetPendingXP("A").xpStreamId == first.xpStreamId && campaign.GetPendingXP("A").xpSequence == 1,
            "App restart recovers pending reward with the same identity");
        var wrong = Ack(first); wrong.playerId = "B";
        Check(!campaign.RecordXPReceipt(wrong), "A receipt from another player is rejected");
        wrong = Ack(first); wrong.sequence++;
        Check(!campaign.RecordXPReceipt(wrong), "A receipt from another operation is rejected");
        wrong = Ack(first); wrong.missionId = "LTA_002";
        Check(!campaign.RecordXPReceipt(wrong), "A receipt from another mission is rejected");
        store.Fail = true;
        Check(!campaign.RecordXPReceipt(Ack(first)) && campaign.GetPendingXP("A") != null && campaign.GetXPReceipt(first.attemptId) == null,
            "Receipt save failure keeps original operation pending for an idempotent server retry");
        store.Fail = false;
        Check(campaign.RecordXPReceipt(Ack(first)) && campaign.GetPendingXP("A") == null, "Confirmed receipt durably acknowledges pending XP");
        writes = store.Writes;
        Check(campaign.RecordXPReceipt(Ack(first)) && store.Writes == writes, "Duplicate receipt is acknowledged without another save");
        var returned = campaign.GetXPReceipt(first.attemptId); returned.xpAwarded = 999;
        Check(campaign.GetXPReceipt(first.attemptId).xpAwarded == 50, "Exposed XP receipts are immutable copies");
        campaign = new CampaignProgression(catalog, store, "account:test", m => true);
        Check(campaign.GetPendingXP("A") == null && campaign.GetXPReceipt(first.attemptId).xpAwarded == 50, "Relaunch retains acknowledged receipt");
        var replay = campaign.BeginAttempt("LTA_001"); campaign.TryCommitSuccess(replay, WinResult(replay));
        var second = campaign.GetPendingXP("A");
        Check(second.xpSequence == 2 && second.xpStreamId == first.xpStreamId, "Replay uses a fresh attempt and monotonic sequence on the same stream");
        campaign.RecordXPReceipt(Ack(second, 15));
        Check(campaign.GetXPReceipt(second.attemptId).xpAwarded == 15 && campaign.Snapshot.missions[0].completionCount == 2,
            "Confirmed replay reward does not create another completion");
        var failed = campaign.BeginAttempt("LTA_001"); campaign.TryCommitFailure(failed);
        Check(campaign.GetPendingXP("A") == null && campaign.Snapshot.xpSequence == 2, "Failure creates no completion XP request");
        var old = campaign.BeginAttempt("LTA_001"); campaign.TryCommitSuccess(old, WinResult(old, null));
        Check(campaign.GetPendingXP("A") == null && campaign.Snapshot.xpSequence == 2, "Unmarked older results are not paid retroactively");
        var stale = campaign.BeginAttempt("LTA_001"); campaign.TryCommitSuccess(stale, WinResult(stale));
        var third = campaign.GetPendingXP("A"); campaign.RecordXPReceipt(Ack(third, -1));
        Check(campaign.GetPendingXP("A") == null && !campaign.GetXPReceipt(third.attemptId).confirmed,
            "An old server watermark can acknowledge processing without inventing an unavailable historical amount");
        var guest = new CampaignProgression(catalog, new Store(), "guest", m => true);
        var guestSession = guest.BeginAttempt("LTA_001"); guest.TryCommitSuccess(guestSession, WinResult(guestSession));
        Check(guest.GetPendingXP("A") == null && guest.Snapshot.xpSequence == 0, "Guest completion cannot be uploaded into an account");
        var validation = guest.BeginAttempt("unknown", true); guest.TryCommitSuccess(validation, WinResult(validation));
        Check(guest.GetPendingXP("A") == null, "Editor validation cannot grant XP");
        string directory = Path.Combine(Path.GetTempPath(), "ltahmed-xp-" + Guid.NewGuid().ToString("N"));
        try {
            var disk = new CampaignSaveStore(directory, "account:test"); disk.Save(campaign.Snapshot);
            var restored = new CampaignProgression(catalog, disk, "account:test", m => true);
            Check(restored.Ready && restored.GetXPReceipt(second.attemptId).xpAwarded == 15 && restored.Snapshot.xpSequence == 3,
                "Atomic disk store round-trips XP outbox, stream and reward receipts");
        } finally { if (Directory.Exists(directory)) Directory.Delete(directory, true); }
        var corrupt = campaign.Snapshot; corrupt.xpSequence = 0;
        bool rejected = false;
        try { CampaignSaveStore.Validate(corrupt, "account:test"); } catch (InvalidDataException) { rejected = true; }
        Check(rejected, "A rollback of the local XP sequence counter is rejected before it can reuse an operation ID");
        UnityEngine.Object.DestroyImmediate(catalog);
    }
}
