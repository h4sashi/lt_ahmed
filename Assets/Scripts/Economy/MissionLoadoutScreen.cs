using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using LtAhmed.Progression;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SleepySailor.Economy
{
    /// <summary>Pre-mission preparation only. No inventory panel is added to gameplay.</summary>
    public sealed class MissionLoadoutScreen : MonoBehaviour
    {
        static MissionLoadoutScreen current;
        readonly List<GameObject> rows = new List<GameObject>();
        List<int> selected;
        int primary;
        string scene, account;
        Action cancelled;
        float previousScale, refreshAt;
        bool loading, edited;
        RectTransform safe, cards, slots;
        TMP_Text status, insight;
        Button deploy, back;
        EconomyClient economy;
        static readonly Color Gold = new Color(0.85f, 0.69f, 0.36f);
        static readonly string[] Tips = {
            "Default Stab and Sleeper Choke are included. Every mission can be played with them.",
            "Your loadout holds three moves. Tap an equipped slot to choose your starting move.",
            "Optional packs add animation choices. They do not add health or weapon damage."
        };
        public static void Show(string scenePath, Action onCancelled = null)
        {
            if (current != null) return;
            var go = new GameObject("Pre-Mission Loadout");
            DontDestroyOnLoad(go);
            current = go.AddComponent<MissionLoadoutScreen>();
            current.scene = scenePath; current.cancelled = onCancelled;
            current.previousScale = Time.timeScale; Time.timeScale = 0;
            current.account = TakedownLoadout.Scope;
            current.selected = TakedownLoadout.Equipped.ToList(); current.primary = TakedownLoadout.Primary;
            current.Build();
            if (EconomyClient.Enabled)
            {
                current.economy = EconomyClient.Ensure();
                current.economy.Changed += current.Refresh;
                current.economy.Refresh();
            }
            current.Refresh();
        }
        void Build()
        {
            var canvas = gameObject.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 32000;
            var scaler = gameObject.AddComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 800); scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();
            var background = Rect("Background", transform, Vector2.zero, Vector2.one);
            background.gameObject.AddComponent<Image>().color = new Color(0.035f, 0.05f, 0.045f, 1);
            safe = Rect("Safe Area", transform, Vector2.zero, Vector2.one);
            if (EventSystem.current == null) new GameObject("Loadout Events", typeof(EventSystem), typeof(StandaloneInputModule)).transform.SetParent(transform);
            Text("PREPARE FOR DEPLOYMENT", safe, new Vector2(.035f, .90f), new Vector2(.8f, .98f), 34, Gold);
            Text("Choose up to three takedowns. Default Stab always stays equipped.", safe, new Vector2(.035f, .85f), new Vector2(.95f, .90f), 20, Color.white);
            slots = Rect("Equipped Slots", safe, new Vector2(.035f, .71f), new Vector2(.965f, .83f));
            var scrollFrame = Rect("Move List", safe, new Vector2(.035f, .21f), new Vector2(.965f, .69f));
            var scroll = scrollFrame.gameObject.AddComponent<ScrollRect>(); scroll.horizontal = false; scroll.movementType = ScrollRect.MovementType.Clamped;
            var viewport = Rect("Viewport", scrollFrame, Vector2.zero, Vector2.one); viewport.gameObject.AddComponent<RectMask2D>();
            viewport.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, .05f);
            cards = Rect("Moves", viewport, Vector2.zero, Vector2.one); cards.pivot = new Vector2(.5f, 1);
            cards.anchorMin = new Vector2(0, 1); cards.anchorMax = Vector2.one;
            var grid = cards.gameObject.AddComponent<GridLayoutGroup>(); grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount; grid.constraintCount = 3;
            grid.spacing = new Vector2(12, 12); grid.padding = new RectOffset(2, 2, 2, 2);
            var fit = cards.gameObject.AddComponent<ContentSizeFitter>(); fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = viewport; scroll.content = cards;
            insight = Text(Tips[0], safe, new Vector2(.035f, .125f), new Vector2(.965f, .20f), 19, Gold);
            status = Text("", safe, new Vector2(.24f, .025f), new Vector2(.72f, .115f), 17, Color.white);
            back = Button("BACK", safe, new Vector2(.035f, .03f), new Vector2(.20f, .105f), Cancel);
            deploy = Button("DEPLOY", safe, new Vector2(.76f, .03f), new Vector2(.965f, .105f), BeginLoading);
        }
        void Refresh()
        {
            if (loading || cards == null) return;
            bool sameAccount = account == TakedownLoadout.Scope;
            if (!sameAccount) { account = TakedownLoadout.Scope; edited = false; }
            if (!edited) { selected = TakedownLoadout.Equipped.ToList(); primary = TakedownLoadout.Primary; }
            selected = TakedownLoadout.Normalize(selected, TakedownLoadout.Owns).ToList();
            if (!selected.Contains(primary)) primary = 0;
            foreach (var row in rows) { row.SetActive(false); Destroy(row); } rows.Clear();
            for (int i = 0; i < TakedownLoadout.Capacity; i++)
            {
                int id = i < selected.Count ? selected[i] : -1;
                var button = Button(id < 0 ? "EMPTY SLOT" : (primary == id ? "START / " : "") + TakedownLoadout.Find(id).Name,
                    slots, new Vector2(i / 3f + .004f, 0), new Vector2((i + 1) / 3f - .004f, 1), () => { if (id >= 0) { edited = true; primary = id; Refresh(); } });
                button.interactable = id >= 0; rows.Add(button.gameObject);
            }
            foreach (var move in TakedownLoadout.Moves)
            {
                bool owned = TakedownLoadout.Owns(move.Id), equipped = selected.Contains(move.Id);
                string detail = equipped ? (move.Id == 0 ? "INCLUDED / ALWAYS EQUIPPED" : "EQUIPPED / TAP TO REMOVE") : owned ? "OWNED / TAP TO EQUIP" : "LOCKED";
                if (!owned) detail += (GameShop.WebsiteLinksAllowed ? " / VIEW PACK" : "") + "\n" + GameShop.Price("takedown:" + move.Pack);
                var button = Button(move.Name + "\n" + detail, cards, Vector2.zero, Vector2.one, () => Choose(move.Id));
                button.GetComponentInChildren<TMP_Text>().fontSize = 19;
                button.interactable = move.Id != 0 && (owned || GameShop.WebsiteLinksAllowed);
                button.GetComponent<Image>().color = equipped ? new Color(.22f, .27f, .19f) : new Color(.10f, .13f, .12f);
                rows.Add(button.gameObject);
            }
            status.text = selected.Count + "/3 EQUIPPED" + (EconomyClient.Enabled && !economy.IsReady ? "\nSign in and sync to use purchased moves." : "\nTap a slot to set the starting move.");
        }
        void Choose(int id)
        {
            var move = TakedownLoadout.Find(id);
            if (!TakedownLoadout.Owns(id))
            {
                if (GameShop.OpenWebsite("takedown:" + move.Pack)) status.text = "Finish checkout on the website. Return here to sync ownership.";
                return;
            }
            edited = true;
            if (selected.Contains(id)) selected.Remove(id);
            else if (selected.Count < TakedownLoadout.Capacity) selected.Add(id);
            else { status.text = "Three moves equipped. Remove an optional move first."; return; }
            Refresh();
        }
        void Update()
        {
            if (safe != null)
            {
                var area = Screen.safeArea;
                safe.anchorMin = new Vector2(area.xMin / Screen.width, area.yMin / Screen.height);
                safe.anchorMax = new Vector2(area.xMax / Screen.width, area.yMax / Screen.height);
                var grid = cards.GetComponent<GridLayoutGroup>();
                grid.cellSize = new Vector2(Mathf.Max(100, (cards.rect.width - 28) / 3), 112);
            }
            if (loading) return;
            if (Input.GetKeyDown(KeyCode.Escape)) Cancel();
            if (Time.unscaledTime >= refreshAt)
            {
                refreshAt = Time.unscaledTime + 1f;
                if (account != TakedownLoadout.Scope) Refresh();
                int index = (int)(Time.unscaledTime / 9) % Tips.Length;
                insight.text = Tips[index];
                if (index == 2 && GameShop.WebsiteLinksAllowed) insight.text += " Tap a locked move to view its pack on the website.";
            }
        }
        void Cancel()
        {
            if (loading) return;
            Time.timeScale = previousScale;
            var callback = cancelled; cancelled = null;
            Destroy(gameObject); callback?.Invoke();
        }
        void BeginLoading()
        {
            if (loading) return;
            if (account != TakedownLoadout.Scope) { Refresh(); status.text = "Account changed. Review your loadout before deploying."; return; }
            if (!CampaignProgressionManager.CanLaunchScene(scene)) { status.text = "This mission is locked or unavailable."; return; }
            TakedownLoadout.Save(selected, primary);
            loading = true; back.interactable = deploy.interactable = false;
            foreach (var button in GetComponentsInChildren<Button>()) button.interactable = false;
            StartCoroutine(Load());
        }
        IEnumerator Load()
        {
            status.text = "LOADING MISSION...";
            // Render feedback before scene loading starts. No fake timed delay or checkout dependency.
            yield return null;
            AsyncOperation operation = null;
            try { operation = SceneManager.LoadSceneAsync(scene); }
            catch (Exception error) { Debug.LogException(error); }
            if (operation == null)
            {
                loading = false; back.interactable = deploy.interactable = true; Refresh(); status.text = "Unable to load. Go back or try again."; yield break;
            }
            while (!operation.isDone) { status.text = "LOADING MISSION / " + Mathf.RoundToInt(Mathf.Clamp01(operation.progress / .9f) * 100) + "%"; yield return null; }
            Time.timeScale = 1; Destroy(gameObject);
        }
        void OnDestroy()
        {
            if (economy != null) economy.Changed -= Refresh;
            if (current == this) current = null;
        }
        static RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); rect.SetParent(parent, false);
            rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = rect.offsetMax = Vector2.zero; return rect;
        }
        static TMP_Text Text(string value, Transform parent, Vector2 min, Vector2 max, float size, Color color)
        {
            var label = Rect("Label", parent, min, max).gameObject.AddComponent<TextMeshProUGUI>();
            label.text = value; label.fontSize = size; label.color = color; label.raycastTarget = false;
            label.font = Resources.Load<TMP_FontAsset>("BarlowCondensed-Bold SDF") ?? TMP_Settings.defaultFontAsset;
            label.alignment = TextAlignmentOptions.MidlineLeft; label.enableWordWrapping = true; return label;
        }
        static Button Button(string label, Transform parent, Vector2 min, Vector2 max, Action action)
        {
            var rect = Rect(label, parent, min, max); var image = rect.gameObject.AddComponent<Image>(); image.color = new Color(.16f, .20f, .17f);
            var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = image; button.onClick.AddListener(() => action());
            Text(label, rect, new Vector2(.04f, .04f), new Vector2(.96f, .96f), 21, Color.white).alignment = TextAlignmentOptions.Center;
            return button;
        }
    }
}
