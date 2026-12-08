using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace LtAhmed.Progression
{
    // Deterministic progression authority. Scene-local gameplay owns the win condition.
    public sealed class CampaignProgression
    {
        readonly MissionCatalog catalog;
        readonly ICampaignSaveStore store;
        readonly Func<MissionDefinition, bool> inBuild;
        CampaignSaveData data;
        readonly Dictionary<string, MissionSession> sessions = new Dictionary<string, MissionSession>();
        public string Error { get; private set; }
        public bool Ready => data != null;
        public string ProfileScope { get; }
        public event Action Changed;
        public IEnumerable<MissionDefinition> ReleaseMissions => catalog == null ? Enumerable.Empty<MissionDefinition>() : catalog.Ordered.Where(m => m.availableInRelease);
        public IEnumerable<MissionDefinition> PlayableMissions => ReleaseMissions.Where(inBuild);
        public CampaignSaveData Snapshot => data == null ? null : CampaignSaveStore.Clone(data);
        public bool CampaignCompleted => Ready && PlayableMissions.Any() && PlayableMissions.All(m => Record(m.missionId).completed);

        public CampaignProgression(MissionCatalog catalog, ICampaignSaveStore store, string profileScope,
            Func<MissionDefinition, bool> inBuild, Func<int, bool> legacyFlag = null, string legacyResume = null)
        {
            this.catalog = catalog; this.store = store; this.inBuild = inBuild; ProfileScope = profileScope;
            try
            {
                catalog.Validate();
                var loaded = store.Load();
                if (loaded != null) CampaignSaveStore.Validate(loaded, profileScope);
                var candidate = loaded == null ? new CampaignSaveData { profileScope = profileScope } : CampaignSaveStore.Clone(loaded);
                if (!candidate.legacyImported)
                {
                    if (profileScope == "guest" && legacyFlag != null)
                        CampaignLegacyMigration.Import(candidate, catalog, legacyFlag, legacyResume, store);
                    candidate.legacyImported = true;
                }
                Reconcile(candidate);
                // Persist schema/migration/unlock adjustments before exposing them as saved progress.
                if (loaded == null || JsonUtility.ToJson(loaded) != JsonUtility.ToJson(candidate))
                { candidate.revision++; store.Save(candidate); }
                data = candidate;
            }
            catch (Exception error) { Error = error.Message; }
        }

        static MissionRecord Record(CampaignSaveData save, string id)
        {
            var record = save.missions.Find(m => m.missionId == id);
            if (record == null) { record = new MissionRecord { missionId = id }; save.missions.Add(record); }
            return record;
        }
        MissionRecord Record(string id) => Record(data, id);
        void Reconcile(CampaignSaveData save)
        {
            if (save.xpReceipts == null) save.xpReceipts = new List<MissionXPReceipt>();
            save.catalogVersion = catalog.catalogVersion;
            var required = PlayableMissions.ToList();
            foreach (var mission in catalog.Ordered) Record(save, mission.missionId);
            if (required.Count > 0) Record(save, required[0].missionId).unlocked = true;
            // Added prerequisites never revoke existing grants. A new inserted mission
            // unlocks when its current predecessor is complete, as does an appended one.
            for (int i = 1; i < required.Count; i++)
                if (Record(save, required[i - 1].missionId).completed) Record(save, required[i].missionId).unlocked = true;
        }
        public MissionState GetMissionState(string id)
        {
            var record = data?.missions.Find(m => m.missionId == id);
            return record != null && record.completed ? MissionState.Completed :
                record != null && record.unlocked ? MissionState.Available : MissionState.Locked;
        }
        public bool CanLaunch(string id)
        {
            var mission = catalog.Find(id);
            return Ready && mission != null && mission.availableInRelease && inBuild(mission) && GetMissionState(id) != MissionState.Locked;
        }
        public MissionDefinition GetContinueMission() => Ready ? PlayableMissions.FirstOrDefault(m => CanLaunch(m.missionId) && !Record(m.missionId).completed) : null;
        public MissionDefinition GetNextMission(string id)
        {
            var missions = PlayableMissions.ToList();
            int index = missions.FindIndex(m => m.missionId == id);
            return index >= 0 && index + 1 < missions.Count ? missions[index + 1] : null;
        }
        public MissionSession BeginAttempt(string id, bool allowValidation = false)
        {
            bool persistent = CanLaunch(id);
            if (!persistent && !allowValidation) return null;
            foreach (var old in sessions.Values)
                if (old.Outcome == AttemptOutcome.Playing) old.Outcome = AttemptOutcome.Abandoned;
            var session = new MissionSession {
                AttemptId = Guid.NewGuid().ToString("N"), MissionId = id, ProfileScope = ProfileScope,
                Mode = !persistent ? LaunchMode.Validation : GetMissionState(id) == MissionState.Completed ? LaunchMode.Replay : LaunchMode.Campaign,
                StartedUtc = DateTime.UtcNow, Outcome = AttemptOutcome.Playing
            };
            sessions.Add(session.AttemptId, session);
            if (persistent)
            {
                var candidate = CampaignSaveStore.Clone(data);
                candidate.lastPlayedMissionId = id;
                Save(candidate); // A failed last-played update does not manufacture completion.
            }
            return session;
        }
        bool Owns(MissionSession session) => session != null && session.ProfileScope == ProfileScope &&
            sessions.TryGetValue(session.AttemptId, out var current) && ReferenceEquals(session, current);
        public CommitResult TryCommitSuccess(MissionSession session, MissionResult result)
        {
            if (!Owns(session)) return CommitResult.Rejected;
            if (session.Outcome == AttemptOutcome.Success) return CommitResult.AlreadyCommitted;
            if (session.Outcome != AttemptOutcome.Playing && session.Outcome != AttemptOutcome.SuccessPendingSave) return CommitResult.Rejected;
            if (result == null || result.attemptId != session.AttemptId || result.missionId != session.MissionId) return CommitResult.Rejected;
            if (session.Result == null)
                session.Result = JsonUtility.FromJson<MissionResult>(JsonUtility.ToJson(result));
            session.Outcome = AttemptOutcome.SuccessPendingSave;
            if (session.Mode == LaunchMode.Validation) { session.Outcome = AttemptOutcome.Success; return CommitResult.ValidationOnly; }
            if (!Ready || !CanLaunch(session.MissionId)) return CommitResult.Rejected;
            if (data.receipts.Any(r => r.attemptId == session.AttemptId)) { session.Outcome = AttemptOutcome.Success; return CommitResult.AlreadyCommitted; }
            var candidate = CampaignSaveStore.Clone(data);
            var record = Record(candidate, session.MissionId);
            record.unlocked = record.completed = true;
            record.completionCount++;
            var committed = session.Result;
            if (!ProfileScope.StartsWith("account:", StringComparison.Ordinal))
            { committed.xpPolicyVersion = 0; committed.xpPlayerId = committed.xpStreamId = null; committed.xpSequence = 0; }
            if (committed.xpPolicyVersion == 1 && !string.IsNullOrEmpty(committed.xpPlayerId))
            {
                if (string.IsNullOrEmpty(candidate.xpStreamId)) candidate.xpStreamId = Guid.NewGuid().ToString("N");
                if (candidate.xpSequence >= 9007199254740991L) { Error = "XP sequence limit reached."; return CommitResult.SaveFailed; }
                committed.xpStreamId = candidate.xpStreamId;
                committed.xpSequence = ++candidate.xpSequence;
            }
            record.lastResult = committed;
            candidate.receipts.Add(committed);
            candidate.lastPlayedMissionId = session.MissionId;
            Reconcile(candidate);
            if (!Save(candidate)) return CommitResult.SaveFailed;
            session.Result = committed;
            session.Outcome = AttemptOutcome.Success;
            return CommitResult.Committed;
        }
        public MissionResult GetPendingXP(string playerId)
        {
            if (data == null) return null;
            var acknowledged = new HashSet<string>(data.xpReceipts.Select(r => r.attemptId));
            var pending = data?.receipts.FirstOrDefault(r => r.xpPolicyVersion == 1 && r.xpPlayerId == playerId && r.xpSequence > 0 &&
                !acknowledged.Contains(r.attemptId));
            return pending == null ? null : JsonUtility.FromJson<MissionResult>(JsonUtility.ToJson(pending));
        }

        public MissionXPReceipt GetXPReceipt(string attemptId)
        {
            var receipt = data?.xpReceipts.Find(r => r.attemptId == attemptId);
            return receipt == null ? null : JsonUtility.FromJson<MissionXPReceipt>(JsonUtility.ToJson(receipt));
        }

        public bool RecordXPReceipt(MissionXPReceipt receipt)
        {
            var result = data?.receipts.Find(r => r.attemptId == receipt?.attemptId);
            if (result == null || result.xpPolicyVersion != 1 || result.xpPlayerId != receipt.playerId ||
                result.missionId != receipt.missionId || result.xpStreamId != receipt.streamId || result.xpSequence != receipt.sequence ||
                (receipt.confirmed ? receipt.xpAwarded <= 0 : receipt.xpAwarded != -1)) return false;
            if (data.xpReceipts.Any(r => r.attemptId == receipt.attemptId)) return true;
            var candidate = CampaignSaveStore.Clone(data);
            candidate.xpReceipts.Add(JsonUtility.FromJson<MissionXPReceipt>(JsonUtility.ToJson(receipt)));
            return Save(candidate);
        }
        public bool TryCommitFailure(MissionSession session)
        {
            if (!Owns(session) || session.Outcome != AttemptOutcome.Playing) return false;
            session.Outcome = AttemptOutcome.Failure;
            return true;
        }
        public void Abandon(MissionSession session)
        {
            if (Owns(session) && session.Outcome == AttemptOutcome.Playing) session.Outcome = AttemptOutcome.Abandoned;
        }
        bool Save(CampaignSaveData candidate)
        {
            try
            {
                candidate.revision = data == null ? 1 : data.revision + 1;
                store.Save(candidate); data = candidate; Error = null;
            }
            catch (Exception error) { Error = error.Message; return false; }
            var listeners = Changed;
            if (listeners != null)
                foreach (Action listener in listeners.GetInvocationList())
                    try { listener(); } catch (Exception error) { Debug.LogException(error); }
            return true;
        }
    }
}
