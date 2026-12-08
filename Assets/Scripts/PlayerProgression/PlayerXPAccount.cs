using System;
using Newtonsoft.Json.Linq;

namespace LtAhmed.Progression
{
    public interface IPlayerXPTransport
    {
        // null means the key is absent; an empty/malformed value is an error, never a new profile.
        void Read(Action<string> succeeded, Action<string> failed);
        void Initialize(Action<string> succeeded, Action<string> failed);
    }

    // Account-bound asynchronous state, independent of scenes, menus and local campaign saves.
    public sealed class PlayerXPAccount
    {
        public const string DataKey = "PlayerProgressionV1";
        public string PlayerId { get; private set; }
        public int? XP { get; private set; }
        public string Error { get; private set; }
        public bool IsBusy { get; private set; }
        public bool IsReady => XP.HasValue && string.IsNullOrEmpty(Error);
        public event Action Changed;

        IPlayerXPTransport transport;
        Func<bool> credentialsCurrent;
        int generation;

        public void Bind(string playerId, IPlayerXPTransport accountTransport, Func<bool> stillAuthenticated)
        {
            generation++;
            PlayerId = playerId;
            transport = accountTransport;
            credentialsCurrent = stillAuthenticated;
            XP = null;
            Error = null;
            IsBusy = false;
            Notify();
        }

        public void Refresh()
        {
            if (string.IsNullOrEmpty(PlayerId) || transport == null || IsBusy || !Authenticated()) return;
            int requestGeneration = generation;
            var accountTransport = transport;
            IsBusy = true;
            Notify();
            // An observer may sign out while reacting to the loading state.
            if (!Current(requestGeneration)) return;
            try
            {
                accountTransport.Read(value => {
                    if (!Current(requestGeneration)) return;
                    if (value != null) { Accept(requestGeneration, value); return; }
                    try { accountTransport.Initialize(record => Accept(requestGeneration, record),
                        error => Fail(requestGeneration, error)); }
                    catch (Exception error) { Fail(requestGeneration, error.Message); }
                }, error => Fail(requestGeneration, error));
            }
            catch (Exception error) { Fail(requestGeneration, error.Message); }
        }

        bool Authenticated() => credentialsCurrent != null && credentialsCurrent();
        public void AcceptConfirmedProfile(string json) => Accept(generation, json);
        bool Current(int requestGeneration) => generation == requestGeneration && Authenticated();

        void Accept(int requestGeneration, string json)
        {
            if (!Current(requestGeneration)) return;
            try
            {
                var record = JObject.Parse(json ?? "");
                if (record["schemaVersion"]?.Type != JTokenType.Integer || (long)record["schemaVersion"] != 1 ||
                    record["playerId"]?.Type != JTokenType.String || (string)record["playerId"] != PlayerId ||
                    record["xp"]?.Type != JTokenType.Integer || (long)record["xp"] < 0 || (long)record["xp"] > int.MaxValue)
                    throw new InvalidOperationException("Invalid or unsupported player XP data. Progress was not reset.");
                XP = (int)record["xp"];
                Error = null;
                IsBusy = false;
                Notify();
            }
            catch (Exception error) { Fail(requestGeneration, error.Message); }
        }

        void Fail(int requestGeneration, string error)
        {
            if (!Current(requestGeneration)) return;
            IsBusy = false;
            Error = string.IsNullOrEmpty(error) ? "Unable to load player XP." : error;
            Notify();
        }

        void Notify()
        {
            if (Changed == null) return;
            foreach (Action listener in Changed.GetInvocationList())
                try { listener(); } catch { /* A view cannot invalidate a confirmed server response. */ }
        }
    }
}
