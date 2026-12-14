using System;
using System.Collections;
using System.IO;
using System.Text;
using Newtonsoft.Json;
using PlayFab;
using SixPathStudios.DailyRewards;
using UnityEngine;
using UnityEngine.Networking;

namespace SleepySailor.Economy
{
    /// <summary>Optional authenticated economy transport. No Supabase, PlayFab server or payment secret is stored in Unity.</summary>
    public sealed class EconomyClient : MonoBehaviour
    {
        static EconomySettings settings;
        public static EconomyClient Instance { get; private set; }
        public static bool Enabled
        {
            get
            {
                if (settings == null) settings = Resources.Load<EconomySettings>(EconomySettings.ResourcePath);
                // A broken enabled configuration fails closed; it must never fall back to the legacy writer.
                return settings != null && settings.useSupabaseEconomy;
            }
        }
        public string AccountId { get; private set; }
        public DailyRewardsState State { get; private set; }
        public bool IsBusy { get; private set; }
        public bool FailureMayHaveCommitted { get; private set; }
        public bool IsReady => State != null && AccountId == CurrentPlayer();
        public event Action Changed;
        [Serializable] sealed class Pending { public string account, id, kind, sku; }
        Pending pending;
        int generation;
        double refreshAt;
        bool pendingCorrupt, refreshRequested;
        Action<DailyRewardsState, string> callback;
        string RequestPath => Path.Combine(Application.persistentDataPath, "SleepyEconomyPending", AccountHash(AccountId) + ".json");
        static string CurrentPlayer() => PlayFabClientAPI.IsClientLoggedIn() ? PlayFabSettings.staticPlayer.PlayFabId : null;
        static string AccountHash(string value)
        {
            using (var sha = System.Security.Cryptography.SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(value ?? ""))).Replace("-", "");
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Bootstrap() { if (Enabled) Ensure(); }
        public static EconomyClient Ensure()
        {
            if (Instance == null && Enabled) new GameObject("Sleepy Sailor Economy", typeof(EconomyClient));
            return Instance;
        }
        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this; DontDestroyOnLoad(gameObject);
        }
        void OnDestroy() { if (Instance == this) Instance = null; }
        void Update()
        {
            if (!Enabled) return;
            if (AccountId != CurrentPlayer()) Bind();
            if (AccountId == null || IsBusy || Time.realtimeSinceStartupAsDouble < refreshAt) return;
            StartCoroutine(Request(pending));
        }
        void Bind()
        {
            generation++;
            var previous = callback; callback = null;
            AccountId = CurrentPlayer(); State = null; pending = null; IsBusy = false; pendingCorrupt = false;
            previous?.Invoke(null, "Account changed.");
            if (AccountId != null && File.Exists(RequestPath))
            {
                try
                {
                    pending = JsonConvert.DeserializeObject<Pending>(File.ReadAllText(RequestPath));
                    if (pending == null || pending.account != AccountId || string.IsNullOrEmpty(pending.id) ||
                        (pending.kind != "daily" && pending.kind != "spend")) throw new FormatException();
                }
                catch { pendingCorrupt = true; pending = null; }
            }
            refreshAt = 0; Changed?.Invoke();
        }
        public bool Owns(string item) => GameShop.Included(item) || (IsReady && State.Inventory != null && Array.IndexOf(State.Inventory, item) >= 0);
        public void Refresh() { refreshRequested = true; refreshAt = 0; }
        public void Legacy(string function, string operation, Action<DailyRewardsState, string> completed)
        {
            if (function == "GetDailyRewards") Send(null, null, null, completed);
            else if (function == "ClaimDailyReward") Send("daily", operation, null, completed);
            else { FailureMayHaveCommitted = false; completed(null, "This action is not available yet."); }
        }
        public void Purchase(string sku, Action<bool, string> completed)
        {
            Send("spend", Guid.NewGuid().ToString("N"), sku, (state, error) => completed?.Invoke(state != null, error ?? ""));
        }
        void Send(string kind, string id, string sku, Action<DailyRewardsState, string> completed)
        {
            if (AccountId != CurrentPlayer()) Bind();
            if (AccountId == null || pendingCorrupt) { completed(null, "Your account needs synchronization or support."); return; }
            if (IsBusy) { FailureMayHaveCommitted = true; completed(null, "Please wait for your account to sync."); return; }
            if (pending != null && (id != pending.id || kind != pending.kind || sku != pending.sku))
            { FailureMayHaveCommitted = true; completed(null, "A previous purchase or reward is still syncing."); return; }
            if (kind != null && pending == null)
            {
                pending = new Pending { account = AccountId, id = id, kind = kind, sku = sku };
                try { PersistPending(); }
                catch { pendingCorrupt = true; completed(null, "Could not save the pending action. Please retry after checking storage."); return; }
            }
            callback = completed;
            StartCoroutine(Request(pending));
        }
        void PersistPending()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(RequestPath));
            string temporary = RequestPath + ".tmp";
            File.WriteAllText(temporary, JsonConvert.SerializeObject(pending));
            if (File.Exists(RequestPath)) File.Replace(temporary, RequestPath, null);
            else File.Move(temporary, RequestPath);
        }
        IEnumerator Request(Pending command)
        {
            IsBusy = true;
            refreshRequested = false;
            int attempt = generation;
            string player = AccountId, ticket = PlayFabSettings.staticPlayer.ClientSessionTicket;
            if (!Uri.TryCreate(settings.apiBaseUrl, UriKind.Absolute, out var endpoint) || endpoint.Scheme != Uri.UriSchemeHttps ||
                !string.IsNullOrEmpty(endpoint.UserInfo) || settings.playFabTitleId != PlayFabSettings.TitleId)
            { Finish(null, "Economy configuration is unavailable.", false); yield break; }
            string route = command == null ? "/api/economy/state" : command.kind == "daily" ? "/api/economy/reward" : "/api/economy/spend";
            using (var request = new UnityWebRequest(settings.apiBaseUrl.TrimEnd('/') + route, command == null ? "GET" : "POST"))
            {
                request.downloadHandler = new DownloadHandlerBuffer(); request.timeout = 15;
                request.SetRequestHeader("Authorization", "Bearer " + ticket);
                if (command != null)
                {
                    request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(new { kind = command.kind, operationId = command.id, sku = command.sku })));
                    request.SetRequestHeader("Content-Type", "application/json");
                }
                yield return request.SendWebRequest();
                if (this == null || generation != attempt || CurrentPlayer() != player) yield break;
                DailyRewardsState state = null;
                if (request.result == UnityWebRequest.Result.Success)
                {
                    try
                    {
                        state = JsonConvert.DeserializeObject<DailyRewardsState>(request.downloadHandler.text);
                        if (!Valid(state)) state = null;
                    }
                    catch { state = null; }
                    if (state != null) { Finish(state, null, true); yield break; }
                }
                bool terminal = request.responseCode >= 400 && request.responseCode < 500 && request.responseCode != 408 && request.responseCode != 429;
                Finish(null, terminal ? "This action is unavailable. Refresh your account or contact support." : "Unable to sync your account. The action will retry safely.", terminal);
            }
        }
        public static bool Valid(DailyRewardsState state) => state != null && state.Success && state.Balance >= 0 &&
            long.TryParse(state.Version, out var version) && version >= 0 && state.Inventory != null &&
            state.DailyCoins != null && state.DailyCoins.Length == 7 && state.CurrentDay >= 1 && state.CurrentDay <= 7 &&
            state.ClaimedCount >= 0 && state.ClaimedCount <= 7 && DateTime.TryParse(state.ServerUtc, out _) && DateTime.TryParse(state.NextResetUtc, out _);
        void Finish(DailyRewardsState state, string error, bool acknowledged)
        {
            IsBusy = false;
            FailureMayHaveCommitted = error != null && !acknowledged;
            if (state != null && State != null && long.Parse(state.Version) < long.Parse(State.Version)) state = State;
            if (state != null && (State == null || long.Parse(state.Version) >= long.Parse(State.Version)))
            {
                State = state;
                CurrencyManager.Instance?.SetAccountBalance(AccountId, state.Balance);
            }
            if (acknowledged && pending != null)
            {
                try { if (File.Exists(RequestPath)) File.Delete(RequestPath); pending = null; }
                catch { error = "Your action is confirmed; its saved receipt will sync again safely."; }
            }
            refreshAt = Time.realtimeSinceStartupAsDouble + (refreshRequested ? 0 : error == null ? 60 : 15);
            var completed = callback; callback = null;
            completed?.Invoke(state, error);
            Changed?.Invoke();
        }
        void OnApplicationFocus(bool focus) { if (focus) Refresh(); }
        void OnApplicationPause(bool paused) { if (!paused) Refresh(); }
    }
}
