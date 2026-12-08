using System;
using System.Collections.Generic;

namespace LtAhmed.Progression
{
    [Serializable]
    public sealed class CampaignSaveData
    {
        public int schemaVersion = 1;
        public int catalogVersion;
        public long revision;
        public string profileScope;
        public bool legacyImported;
        public string lastPlayedMissionId;
        public List<MissionRecord> missions = new List<MissionRecord>();
        public List<MissionResult> receipts = new List<MissionResult>();
        public string xpStreamId;
        public long xpSequence;
        public List<MissionXPReceipt> xpReceipts = new List<MissionXPReceipt>();
    }

    [Serializable]
    public sealed class MissionRecord
    {
        public string missionId;
        public bool unlocked, completed, legacyAccess;
        public int completionCount;
        public MissionResult lastResult;
    }

    public enum MissionState { Locked, Available, Completed }
    public enum LaunchMode { Campaign, Replay, Validation }
    public enum AttemptOutcome { Playing, SuccessPendingSave, Success, Failure, Abandoned }
    public enum CommitResult { Committed, AlreadyCommitted, SaveFailed, Rejected, ValidationOnly }

    [Serializable]
    public sealed class MissionResult
    {
        public string attemptId, missionId, completedUtc, objective;
        // P1 metrics and rewards stay unknown until their collection/policy is verified.
        public int eliminations = -1, detections = -1, elapsedSeconds = -1, collectedCoins = -1;
        // Stamped atomically with a new authenticated completion. Older/guest results stay ineligible.
        public string xpPlayerId, xpStreamId;
        public int xpPolicyVersion;
        public long xpSequence;
    }

    [Serializable]
    public sealed class MissionXPReceipt
    {
        public string playerId, attemptId, missionId, streamId;
        public long sequence;
        public bool confirmed;
        public int xpAwarded = -1;
    }

    public sealed class MissionSession
    {
        public string AttemptId { get; internal set; }
        public string MissionId { get; internal set; }
        public string ProfileScope { get; internal set; }
        public LaunchMode Mode { get; internal set; }
        public DateTime StartedUtc { get; internal set; }
        public AttemptOutcome Outcome { get; internal set; }
        MissionResult result;
        public MissionResult Result
        {
            get => result == null ? null : UnityEngine.JsonUtility.FromJson<MissionResult>(UnityEngine.JsonUtility.ToJson(result));
            internal set => result = value == null ? null : UnityEngine.JsonUtility.FromJson<MissionResult>(UnityEngine.JsonUtility.ToJson(value));
        }
    }
}
