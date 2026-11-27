using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using Newtonsoft.Json.Linq;
using SixPathStudios.DailyRewards;
using PlayFab;
using PlayFab.CloudScriptModels;
using PlayFab.Internal;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class DailyRewardsValidation
{
    static readonly List<string> report = new List<string>();
    static DailyRewardsValidation()
    {
        EditorApplication.update += () => {
            if (!EditorApplication.isPlaying || DailyRewardsService.Instance == null || !SessionState.GetBool("DailyRewards.Validation", false)) return;
            SessionState.SetBool("DailyRewards.Validation", false);
            Run();
        };
    }
    static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
        report.Add("PASS: " + message);
    }
    static void Tick(DailyRewardsService service) => typeof(DailyRewardsService).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(service, null);
    static void Login(string account)
    {
        PlayFabSettings.staticPlayer.ClientSessionTicket = "fixture-session";
        PlayFabSettings.staticPlayer.EntityToken = "fixture-entity";
        PlayFabSettings.staticPlayer.EntityId = account;
        PlayFabSettings.staticPlayer.EntityType = "title_player_account";
    }
    static DailyRewardsState State(int balance = 400, bool canClaim = true, int day = 1, int claimed = 0) => new DailyRewardsState {
        Success = true, Balance = balance, CanClaim = canClaim, CurrentDay = day, ClaimedCount = claimed,
        DailyCoins = new[] { 20, 25, 30, 35, 40, 50, 100 },
        ServerUtc = "2026-11-27T12:00:00Z", NextResetUtc = "2026-11-28T00:00:00Z"
    };

    public static void Run()
    {
        if (!EditorApplication.isPlaying)
        {
            DailyRewardsSetup.BuildPrefab();
            SessionState.SetBool("DailyRewards.Validation", true);
            EditorApplication.isPlaying = true;
            return;
        }
        try
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(DailyRewardsSetup.PrefabPath);
            Check(prefab != null && prefab.GetComponent<DailyRewardsView>() != null, "Native reward prefab builds with real sprites and fonts");
            typeof(PlayFabSettings).GetField("_playFabShared", BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(null, ScriptableObject.CreateInstance<PlayFabSharedSettings>());
            PlayFabSettings.TitleId = "FIXTURE";
            PlayFabSettings.staticPlayer.ForgetAllCredentials();
            var transport = new Transport(); PluginManager.SetPlugin(transport, PluginContract.PlayFab_Transport);
            var service = DailyRewardsService.Instance;
            var wallet = new GameObject("Wallet", typeof(CurrencyManager)).GetComponent<CurrencyManager>();
            var canvasObject = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasObject.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceCamera;
            var camera = new GameObject("UI Camera", typeof(Camera)).GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Color.black;
            canvas.worldCamera = camera; canvas.planeDistance = 1;
            var page = (GameObject)PrefabUtility.InstantiatePrefab(prefab, canvas.transform);
            NewMenuManager.Stretch((RectTransform)page.transform);
            var view = page.GetComponent<DailyRewardsView>();
            Tick(service); view.Render();
            Check(!view.claimButton.interactable && view.balance.text == "—", "Signed-out panel disables claims and hides example balances");
            Login("account-a"); Tick(service);
            Check(service.IsBusy && transport.Pending.Count == 1, "Existing PlayFab login automatically loads reward state");
            transport.Success(State()); view.Render();
            Check(service.CanClaim && view.claimButton.interactable && view.amounts[6].text == "100", "Server schedule and availability bind to all seven cards");
            Check(wallet.CurrentCurrency == 400, "Cloud balance updates the existing CurrencyManager");
            Check(view.states[0].text == "AVAILABLE" && view.states[1].text == "UPCOMING", "Only today's card is available");
            Check(view.dayLabels[2].color.r > .9f && view.dayLabels[0].color.r < .1f, "Card text contrast follows the active reward instead of the day-3 mock artwork");
            view.claimButton.onClick.Invoke(); view.claimButton.onClick.Invoke(); Tick(service);
            Check(transport.Pending.Count == 1 && !service.CanClaim, "Repeated taps queue only one claim");
            var first = JObject.Parse(Encoding.UTF8.GetString(transport.Pending.Peek().Payload));
            Check((string)first["FunctionName"] == "ClaimDailyReward", "Claim button sends the daily claim handler through the real PlayFab serializer: " + first);
            string firstId = (string)first["FunctionParameter"]["requestId"];
            transport.Fail(); view.Render();
            Check(!service.IsReady && view.claimButton.interactable && view.claimLabel.text == "RETRY CONNECTION", "Network errors expose Retry without granting coins locally");
            Check(wallet.CurrentCurrency == 400, "Failed claim does not change the wallet");
            service.Refresh();
            var retried = JObject.Parse(Encoding.UTF8.GetString(transport.Pending.Peek().Payload));
            Check(firstId == (string)retried["FunctionParameter"]["requestId"], "Uncertain claims retry with the same idempotency key");
            var claimed = State(420, false, 1, 1); claimed.Message = "20 coins claimed.";
            transport.Success(claimed); view.Render();
            Check(wallet.CurrentCurrency == 420 && view.balance.text == "420" && !view.claimButton.interactable, "Confirmed claim updates wallet and disables further claims");
            Check(view.states[0].text == "CLAIMED" && view.checks[0].activeSelf && view.claimLabel.text.StartsWith("NEXT IN "), "Claimed cards and reset countdown render from server state");
            bool purchased = false;
            wallet.Purchase(100, (success, message) => purchased = success); Tick(service);
            Check(!purchased && wallet.CurrentCurrency == 420, "Purchase waits for server confirmation");
            transport.Success(State(320, false, 1, 1));
            Check(purchased && wallet.CurrentCurrency == 320, "Cloud purchase commits the returned account balance");
            wallet.AddCurrency(25); wallet.AddCurrency(25); Tick(service);
            Check(transport.Pending.Count == 1, "Gameplay wallet operations are serialized");
            transport.Success(State(345, false, 1, 1)); Tick(service);
            Check(transport.Pending.Count == 1, "Queued cash pickups run immediately after the previous confirmation");
            transport.Success(State(370, false, 1, 1));
            service.Refresh(); var stale = transport.Pending.Dequeue();
            Login("account-b"); Tick(service);
            Check(service.State == null && !service.CanClaim, "Account switching immediately clears old reward progress");
            transport.Success(State(400));
            Transport.Complete(stale, State(9999));
            Check(service.State.Balance == 400 && wallet.CurrentCurrency == 400, "Late responses from the previous account are ignored");
            transport.SuccessIfPending(State());
            view.Render(); Capture(camera, canvas, "available", 1672, 941);
            Capture(camera, canvas, "wide", 2340, 1080);
            Capture(camera, canvas, "tablet", 1024, 768);
            Check(view.GetComponentsInChildren<Image>().Length > 30, "Panel preserves imported artwork");
            Check(!view.balance.raycastTarget && !view.currentAmount.raycastTarget, "Decorative labels do not intercept reward button input");
            Object.DestroyImmediate(canvasObject); Object.DestroyImmediate(camera.gameObject);
            Object.DestroyImmediate(service.gameObject); Object.DestroyImmediate(wallet.gameObject);
            PlayFabSettings.staticPlayer.ForgetAllCredentials();
            File.WriteAllLines("/private/tmp/lt-ahmed-rewards-result.txt", report);
            EditorApplication.Exit(0);
        }
        catch (Exception error)
        {
            report.Add("FAIL: " + error); File.WriteAllLines("/private/tmp/lt-ahmed-rewards-result.txt", report);
            Debug.LogException(error); EditorApplication.Exit(1);
        }
    }

    static void Capture(Camera camera, Canvas canvas, string name, int width, int height)
    {
        var texture = new RenderTexture(width, height, 24); camera.targetTexture = texture;
        canvas.renderMode = RenderMode.WorldSpace;
        var canvasRect = (RectTransform)canvas.transform;
        canvasRect.sizeDelta = new Vector2(width, height);
        canvasRect.position = Vector3.zero;
        canvasRect.localScale = Vector3.one;
        canvasRect.rotation = Quaternion.identity;
        camera.orthographic = true; camera.orthographicSize = height / 2f;
        camera.transform.position = new Vector3(0, 0, -10);
        canvas.GetComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
        Canvas.ForceUpdateCanvases();
        foreach (var fit in canvas.GetComponentsInChildren<SixPathStudios.MainMenuUI.MainMenuSafeArea>())
            fit.SendMessage("Update");
        Canvas.ForceUpdateCanvases(); camera.Render();
        RenderTexture.active = texture;
        var png = new Texture2D(width, height, TextureFormat.RGBA32, false);
        png.ReadPixels(new Rect(0, 0, width, height), 0, 0); png.Apply();
        File.WriteAllBytes("/private/tmp/lt-ahmed-rewards-" + name + ".png", png.EncodeToPNG());
        RenderTexture.active = null; camera.targetTexture = null; Object.DestroyImmediate(png); Object.DestroyImmediate(texture);
    }

    sealed class Transport : ITransportPlugin
    {
        public readonly Queue<CallRequestContainer> Pending = new Queue<CallRequestContainer>();
        public bool IsInitialized => true;
        public void Initialize() { }
        public void Update() { }
        public void OnDestroy() { }
        public void MakeApiCall(object request) { Pending.Enqueue((CallRequestContainer)request); }
        public int GetPendingMessages() => Pending.Count;
        public void SimpleGetCall(string url, Action<byte[]> success, Action<string> error) => throw new NotSupportedException();
        public void SimplePutCall(string url, byte[] bytes, Action<byte[]> success, Action<string> error) => throw new NotSupportedException();
        public void SimplePostCall(string url, byte[] bytes, Action<byte[]> success, Action<string> error) => throw new NotSupportedException();
        public void Fail() => Pending.Dequeue().ErrorCallback(new PlayFabError { ErrorMessage = "Fixture lost response" });
        public void Success(DailyRewardsState state) => Complete(Pending.Dequeue(), state);
        public void SuccessIfPending(DailyRewardsState state) { if (Pending.Count > 0) Success(state); }
        public static void Complete(CallRequestContainer request, DailyRewardsState state)
        {
            request.ApiResult = new ExecuteCloudScriptResult { FunctionResult = state };
            request.InvokeSuccessCallback();
        }
    }
}
