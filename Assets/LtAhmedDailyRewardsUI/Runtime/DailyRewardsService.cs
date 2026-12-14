using System;
using SleepySailor.Economy;
using System.Collections.Generic;
using System.Globalization;
using Newtonsoft.Json;
using PlayFab;
using PlayFab.CloudScriptModels;
using UnityEngine;

namespace SixPathStudios.DailyRewards
{
    [Serializable]
    public sealed class DailyRewardsState
    {
        public string CatalogueVersion;
        public bool Success, CanClaim;
        public string Message, ServerUtc, NextResetUtc, Version;
        public string[] Inventory;
        public int Balance, CurrentDay, ClaimedCount, ClaimedAmount;
        public int[] DailyCoins;
    }

    // One account-scoped service survives page/scene changes; no local clock is used to grant rewards.
    public sealed class DailyRewardsService : MonoBehaviour
    {
        public static DailyRewardsService Instance { get; private set; }
        public event Action Changed;
        public DailyRewardsState State { get; private set; }
        public string AccountId { get; private set; }
        public string Message { get; private set; } = "Sign in to PlayFab to collect daily rewards.";
        public bool IsBusy { get; private set; }
        public bool IsSignedIn => !string.IsNullOrEmpty(AccountId);
        public bool IsReady => IsSignedIn && State != null && string.IsNullOrEmpty(error);
        public bool CanClaim => IsReady && !IsBusy && operations.Count == 0 && retry == null && State.CanClaim && SecondsUntilReset > 0;
        public double SecondsUntilReset => State == null ? 0 : Math.Max(0, (resetUtc - EstimatedServerUtc).TotalSeconds);
        public DateTime EstimatedServerUtc => serverUtc.AddSeconds(Time.realtimeSinceStartupAsDouble - synchronizedAt);

        DateTime serverUtc, resetUtc;
        double synchronizedAt, nextRefresh;
        int generation;
        string error;
        readonly Queue<Operation> operations = new Queue<Operation>();
        Operation retry, active;
        sealed class Operation
        {
            public string Function, Id, IssuedUtc;
            public int Amount;
            public Action<bool, string> Completed;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Bootstrap()
        {
            if (Instance == null) new GameObject("PlayFab Daily Rewards", typeof(DailyRewardsService));
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        void Update()
        {
            string account = CurrentAccount();
            if (account != AccountId) BindAccount(account);
            if (!IsSignedIn || IsBusy) return;
            if (Time.realtimeSinceStartupAsDouble < nextRefresh) return;
            if (retry != null) Refresh();
            else if (operations.Count > 0) Execute(operations.Dequeue());
            else Refresh();
        }

        static string CurrentAccount()
        {
            if (!PlayFabClientAPI.IsClientLoggedIn()) return null;
            if (EconomyClient.Enabled) return PlayFabSettings.staticPlayer.PlayFabId;
            return PlayFabSettings.staticPlayer.IsEntityLoggedIn() ? PlayFabSettings.staticPlayer.EntityId : null;
        }

        void BindAccount(string account)
        {
            generation++;
            var abandoned = active ?? retry;
            active = null;
            AccountId = account; State = null; error = null; retry = null; IsBusy = false;
            abandoned?.Completed?.Invoke(false, "Account changed.");
            while (operations.Count > 0) operations.Dequeue().Completed?.Invoke(false, "Account changed.");
            Message = IsSignedIn ? "Connecting to your PlayFab account…" : "Sign in to PlayFab to collect daily rewards.";
            nextRefresh = 0;
            Changed?.Invoke();
        }

        public void Refresh()
        {
            if (!IsSignedIn || IsBusy) return;
            // An uncertain mutation is retried with its original ID before another action is accepted.
            Execute(retry ?? (operations.Count > 0 ? operations.Dequeue() : new Operation { Function = "GetDailyRewards" }));
        }

        public void Claim()
        {
            if (CanClaim) Enqueue("ClaimDailyReward", 0, null);
        }

        public void Spend(int amount, Action<bool, string> completed)
        {
            if (!IsReady || IsBusy || operations.Count > 0 || retry != null || amount < 0)
            { completed?.Invoke(false, IsBusy || operations.Count > 0 || retry != null ? "Please wait for your balance to sync." : Message); return; }
            if (amount == 0) { completed?.Invoke(true, ""); return; }
            Enqueue("SpendPlayerCoins", amount, completed);
        }

        public void AddGameplayCash(int amount)
        {
            if (amount <= 0) return;
            if (!IsReady || amount != 25)
            { Debug.LogWarning("Account cash pickups require a synced wallet and a configured 25-coin pickup."); return; }
            Enqueue("GrantGameplayCash", 0, null);
        }

        void Enqueue(string function, int amount, Action<bool, string> completed)
        {
            var operation = new Operation { Function = function, Amount = amount,
                Id = Guid.NewGuid().ToString("N"),
                IssuedUtc = EstimatedServerUtc.ToString("O", CultureInfo.InvariantCulture), Completed = completed };
            operations.Enqueue(operation);
            nextRefresh = 0;
        }

        void Execute(Operation operation)
        {
            active = operation;
            IsBusy = true;
            int requestGeneration = generation;
            Message = operation.Function == "ClaimDailyReward" ? "Claiming your reward…" : "Syncing your account…";
            Changed?.Invoke();
            if (EconomyClient.Enabled)
            {
                EconomyClient.Ensure().Legacy(operation.Function, operation.Id, (state, failure) => {
                    if (this == null || generation != requestGeneration || AccountId != CurrentAccount()) return;
                    if (state == null) { Failed(operation, failure, EconomyClient.Instance.FailureMayHaveCommitted); return; }
                    try { ReceiveState(operation, state); }
                    catch (Exception exception) { Failed(operation, exception.Message, true); }
                });
                return;
            }
            try { PlayFabCloudScriptAPI.ExecuteEntityCloudScript(new ExecuteEntityCloudScriptRequest {
                FunctionName = operation.Function, RevisionSelection = CloudScriptRevisionOption.Live,
                FunctionParameter = new { requestId = operation.Id, issuedUtc = operation.IssuedUtc, amount = operation.Amount }
            }, result => {
                if (this == null || generation != requestGeneration || AccountId != CurrentAccount()) return;
                if (result.Error != null) { Failed(operation, result.Error.Message, false); return; }
                try
                {
                    var state = JsonConvert.DeserializeObject<DailyRewardsState>(JsonConvert.SerializeObject(result.FunctionResult));
                    ReceiveState(operation, state);
                }
                catch (Exception exception) { Failed(operation, exception.Message, true); }
            }, failure => {
                if (this == null || generation != requestGeneration || AccountId != CurrentAccount()) return;
                Failed(operation, failure.ErrorMessage, true);
            }); }
            catch (Exception exception) { Failed(operation, exception.Message, false); }
        }

        void ReceiveState(Operation operation, DailyRewardsState state)
        {
            if (state == null || state.DailyCoins == null || state.DailyCoins.Length != 7 ||
                state.CurrentDay < 1 || state.CurrentDay > 7 || state.ClaimedCount < 0 || state.ClaimedCount > 7 ||
                state.Balance < 0 || !DateTime.TryParse(state.ServerUtc, CultureInfo.InvariantCulture,
                    DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var now) ||
                !DateTime.TryParse(state.NextResetUtc, CultureInfo.InvariantCulture,
                    DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var reset))
                throw new InvalidOperationException("Invalid daily rewards response.");
            State = state; serverUtc = now; resetUtc = reset;
            synchronizedAt = Time.realtimeSinceStartupAsDouble;
            IsBusy = false; retry = null; active = null; error = null;
            Message = state.Message;
            nextRefresh = operations.Count > 0 ? synchronizedAt
                : synchronizedAt + Math.Min(60, Math.Max(1, SecondsUntilReset));
            CurrencyManager.Instance?.SetAccountBalance(EconomyClient.Enabled ? EconomyClient.Instance?.AccountId : AccountId, state.Balance);
            operation.Completed?.Invoke(state.Success, state.Message);
            Changed?.Invoke();
        }

        void Failed(Operation operation, string detail, bool uncertain)
        {
            Debug.LogWarning("[Daily Rewards] " + detail);
            IsBusy = false;
            active = null;
            error = detail;
            Message = "Unable to sync rewards. Check your connection and retry.";
            // Retain the ID on transport/parse failures: a response may have been lost after commit.
            retry = uncertain && operation.Id != null ? operation : null;
            if (retry == null) operation.Completed?.Invoke(false, Message);
            nextRefresh = Time.realtimeSinceStartupAsDouble + 15;
            Changed?.Invoke();
        }

        void OnApplicationFocus(bool focused) { if (focused) nextRefresh = 0; }
        void OnApplicationPause(bool paused) { if (!paused) nextRefresh = 0; }
        void OnDestroy() { if (Instance == this) Instance = null; }
    }
}
