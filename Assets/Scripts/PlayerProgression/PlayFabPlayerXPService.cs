using System;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using PlayFab;
using PlayFab.ClientModels;
using UnityEngine;

namespace LtAhmed.Progression
{
    // Uses the existing login. There is no client API for assigning an XP amount or uploading guest XP.
    public sealed class PlayFabPlayerXPService : MonoBehaviour
    {
        public static PlayFabPlayerXPService Instance { get; private set; }
        public event Action Changed;
        readonly PlayerXPAccount account = new PlayerXPAccount();
        string sessionTicket;
        double nextRefresh;
        PlayFabClientInstanceAPI client;
        bool awarding;
        int generation;
        public string RewardError { get; private set; }

        public string PlayerId { get { SynchronizeAccount(); return account.PlayerId; } }
        public int? XP { get { SynchronizeAccount(); return account.IsReady ? account.XP : null; } }
        public bool IsSignedIn => !string.IsNullOrEmpty(PlayerId);
        public bool IsReady { get { SynchronizeAccount(); return account.IsReady; } }
        public string Message => !IsSignedIn ? "SIGN IN FOR PLAYER XP"
            : IsReady ? account.XP.Value.ToString("N0") + " XP"
            : string.IsNullOrEmpty(account.Error) ? "SYNCING XP" : "XP UNAVAILABLE";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Bootstrap() => Ensure();

        public static PlayFabPlayerXPService Ensure()
        {
            if (Instance == null) new GameObject("PlayFab Player XP", typeof(PlayFabPlayerXPService));
            return Instance;
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            account.Changed += Notify;
        }

        void Update()
        {
            SynchronizeAccount();
            if (!IsSignedIn || awarding || account.IsBusy || Time.realtimeSinceStartupAsDouble < nextRefresh) return;
            var campaign = RewardCampaign();
            var pending = campaign?.GetPendingXP(account.PlayerId);
            if (pending != null) Claim(campaign, pending);
            else Refresh();
        }

        void SynchronizeAccount()
        {
            var credentials = PlayFabSettings.staticPlayer;
            string playerId = PlayFabClientAPI.IsClientLoggedIn() ? credentials.PlayFabId : null;
#if UNITY_EDITOR
            if (!string.IsNullOrEmpty(UnityEditor.SessionState.GetString("CampaignProgression.TestProfile", ""))) playerId = null;
#endif
            string ticket = string.IsNullOrEmpty(playerId) ? null : credentials.ClientSessionTicket;
            if (account.PlayerId == playerId && sessionTicket == ticket) return;
            sessionTicket = ticket;
            generation++;
            awarding = false;
            RewardError = null;
            client = null;
            nextRefresh = 0;
            if (string.IsNullOrEmpty(playerId)) { account.Bind(null, null, null); return; }
            // Snapshot credentials: a delayed request must never execute under a later account's session.
            var captured = new PlayFabAuthenticationContext();
            captured.CopyFrom(credentials);
            client = new PlayFabClientInstanceAPI(captured);
            account.Bind(playerId, new Transport(client), () =>
                this != null && PlayFabClientAPI.IsClientLoggedIn() &&
                PlayFabSettings.staticPlayer.PlayFabId == playerId &&
                PlayFabSettings.staticPlayer.ClientSessionTicket == ticket);
        }

        public void Refresh()
        {
            SynchronizeAccount();
            if (string.IsNullOrEmpty(account.PlayerId) || account.IsBusy || awarding) return;
            nextRefresh = Time.realtimeSinceStartupAsDouble + 60;
            account.Refresh();
        }

        public void RefreshRewards() { SynchronizeAccount(); nextRefresh = 0; }

        CampaignProgression RewardCampaign()
        {
            string entityId = PlayFabSettings.staticPlayer.EntityId;
            if (string.IsNullOrEmpty(entityId) || !PlayFabSettings.staticPlayer.IsEntityLoggedIn()) return null;
            var campaign = CampaignProgressionManager.Current;
            return campaign.ProfileScope == "account:" + CampaignSaveStore.Hash(entityId) ? campaign : null;
        }

        void Claim(CampaignProgression campaign, MissionResult pending)
        {
            awarding = true;
            RewardError = null;
            int requestGeneration = generation;
            string player = account.PlayerId, ticket = sessionTicket;
            bool Current() => this != null && generation == requestGeneration && PlayFabClientAPI.IsClientLoggedIn() &&
                PlayFabSettings.staticPlayer.PlayFabId == player && PlayFabSettings.staticPlayer.ClientSessionTicket == ticket;
            void Failed(string detail)
            {
                if (!Current()) return;
                awarding = false;
                RewardError = detail ?? "Unable to confirm mission XP.";
                nextRefresh = Time.realtimeSinceStartupAsDouble + 15;
                Notify();
            }
            try
            {
                client.ExecuteCloudScript(new ExecuteCloudScriptRequest {
                    FunctionName = "ClaimMissionXP", RevisionSelection = CloudScriptRevisionOption.Live,
                    GeneratePlayStreamEvent = false,
                    FunctionParameter = new { streamId = pending.xpStreamId, sequence = pending.xpSequence,
                        attemptId = pending.attemptId, missionId = pending.missionId }
                }, result => {
                    if (!Current()) return;
                    if (result.Error != null) { Failed(result.Error.Message); return; }
                    try
                    {
                        var response = JObject.Parse(JsonConvert.SerializeObject(result.FunctionResult));
                        var token = response["receipt"];
                        if (token?["sequence"]?.Type != JTokenType.Integer || token["xpAwarded"]?.Type != JTokenType.Integer ||
                            token["confirmed"]?.Type != JTokenType.Boolean)
                            throw new InvalidOperationException("Invalid mission XP receipt.");
                        var receipt = token.ToObject<MissionXPReceipt>();
                        if (!campaign.RecordXPReceipt(receipt))
                            throw new InvalidOperationException(campaign.Error ?? "XP receipt did not match the committed attempt.");
                        awarding = false;
                        RewardError = null;
                        nextRefresh = 0;
                        account.AcceptConfirmedProfile(response["profile"]?.ToString());
                        Notify();
                    }
                    catch (Exception error) { Failed(error.Message); }
                }, error => Failed(error.ErrorMessage));
            }
            catch (Exception error) { Failed(error.Message); }
        }

        void Notify()
        {
            // Failed requests are retried without ever substituting local XP or overwriting server data.
            if (!string.IsNullOrEmpty(account.Error)) nextRefresh = Time.realtimeSinceStartupAsDouble + 15;
            if (Changed == null) return;
            foreach (Action listener in Changed.GetInvocationList())
                try { listener(); } catch (Exception error) { Debug.LogException(error); }
        }

        void OnApplicationFocus(bool focused) { if (focused) nextRefresh = 0; }
        void OnApplicationPause(bool paused) { if (!paused) nextRefresh = 0; }
        void OnDestroy()
        {
            account.Bind(null, null, null); // Invalidate callbacks holding this instance.
            account.Changed -= Notify;
            if (Instance == this) Instance = null;
        }

        sealed class Transport : IPlayerXPTransport
        {
            readonly PlayFabClientInstanceAPI client;
            public Transport(PlayFabClientInstanceAPI client) { this.client = client; }
            public void Read(Action<string> succeeded, Action<string> failed)
            {
                Execute("GetPlayerXP", succeeded, failed);
            }
            public void Initialize(Action<string> succeeded, Action<string> failed)
            {
                Execute("InitializePlayerXP", succeeded, failed);
            }
            void Execute(string function, Action<string> succeeded, Action<string> failed)
            {
                client.ExecuteCloudScript(new ExecuteCloudScriptRequest {
                    FunctionName = function, RevisionSelection = CloudScriptRevisionOption.Live,
                    GeneratePlayStreamEvent = false
                }, result => {
                    if (result.Error != null) { failed(result.Error.Message); return; }
                    if (result.FunctionResult == null) { failed("Player XP initialization returned no data."); return; }
                    succeeded(JsonConvert.SerializeObject(result.FunctionResult));
                }, error => failed(error.ErrorMessage));
            }
        }
    }
}
