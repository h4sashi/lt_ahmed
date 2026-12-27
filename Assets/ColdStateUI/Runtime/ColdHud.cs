using System.Collections.Generic;
using System.Linq;
using LtAhmed.Missions;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SleepySailor.ColdStateUI
{
    /// <summary>Gives a mission's existing controls the new look and positions when it starts, so every mission scene
    /// matches without being edited. The controls keep their own scripts, and a player's saved layout still wins.</summary>
    [DefaultExecutionOrder(150)]
    public sealed class ColdHud : MonoBehaviour
    {
        const string PageName = "Cold HUD Page";
        static readonly List<ColdHud> made = new List<ColdHud>();
        CameraZoom zoom;
        TMP_Text zoomLabel, kills;
        readonly List<NPCController> guards = new List<NPCController>();
        float nextLook; int most;
        /// <summary>What the takedown wheel hides while it is open: everything but the map.</summary>
        public readonly List<GameObject> Others = new List<GameObject>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget() { made.Clear(); SceneManager.sceneLoaded -= Loaded; SceneManager.sceneLoaded += Loaded; }
        /// <summary>Every mission gets the new HUD, whichever controls its scene happens to hold.</summary>
        static void Loaded(Scene scene, LoadSceneMode mode) { if (scene.GetRootGameObjects().Any(root => root.GetComponentInChildren<PlayerScript>(true) != null)) For(scene); }

        // The mission's own message screens. Pause, results and the wheel have their own new pages and are left alone.
        static readonly string[] Messages = { "subtitles", "evidence", "clue notes", "messages", "readout", "clock", "warnings", "network state", "tutorial", "dialogue", "recovered", "overheard", "watching", "alert" };
        /// <summary>Runs after every script of the mission has made its screens.</summary>
        void Start()
        {
            if (ColdUI.Kit == null) return;
            foreach (var canvas in gameObject.scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Canvas>(true)))
                if (canvas.renderMode != RenderMode.WorldSpace && Messages.Any(word => canvas.name.ToLowerInvariant().Contains(word))) Redress(canvas);
        }
        static void Redress(Canvas canvas)
        {
            var kit = ColdUI.Kit;
            foreach (var label in canvas.GetComponentsInChildren<TMP_Text>(true))
            {
                bool button = label.GetComponentInParent<Button>(true) != null; label.font = button ? kit.Font(800, true) : kit.Font(600); label.fontStyle &= ~(FontStyles.Bold | FontStyles.Italic);
                if (label.color.maxColorComponent > .8f && label.color.r - label.color.b < .1f) { var pale = ColdTheme.Text; pale.a = label.color.a; label.color = pale; }
            }
            foreach (var button in canvas.GetComponentsInChildren<Button>(true))
            {
                if (button.GetComponentInChildren<ColdShape>(true) != null || !button.TryGetComponent(out Image face) || face.color.a < .05f) continue;
                Plate((RectTransform)button.transform, ColdShape.Kind.Slant, 14, Dark(.78f));
            }
            // Plain boxes behind words take the shared dark panel; the film bars and pictures stay as they are.
            foreach (var image in canvas.GetComponentsInChildren<Image>(true))
                if (image.sprite == null && image.color.a > .05f && image.color.maxColorComponent < .45f && image.GetComponent<Button>() == null && image.GetComponentInChildren<TMP_Text>(true) != null) image.color = Dark(Mathf.Max(.72f, image.color.a));
        }

        /// <summary>The mission's HUD, dressed on first use. Safe to call from several scripts in any order.</summary>
        public static ColdHud For(Scene scene)
        {
            made.RemoveAll(item => item == null);
            foreach (var item in made) if (item.gameObject.scene == scene) return item;
            var root = new GameObject("Cold State HUD"); if (scene.IsValid() && scene.isLoaded) SceneManager.MoveGameObjectToScene(root, scene);
            var hud = root.AddComponent<ColdHud>(); made.Add(hud); hud.Dress(); return hud;
        }

        /// <summary>A full-screen page inside one of the old HUD groups, measured like the menus and clear of the notch.</summary>
        public static RectTransform PageIn(Transform group)
        {
            var old = group.Find(PageName); if (old != null) return (RectTransform)old.GetChild(0);
            var back = ColdUI.Fill(group, PageName); back.gameObject.AddComponent<ColdBleed>(); return ColdUI.Frame(back, true);
        }

        /// <summary>Moves a control to its place on the 1688 by 780 page. It holds on to the nearer side of the screen.</summary>
        public static void Put(RectTransform rect, RectTransform page, float x, float y, float w, float h)
        {
            rect.SetParent(page, false); float middle = (x + w * .5f) / ColdTheme.Reference.x, edge = middle < .42f ? 0 : middle > .58f ? 1 : .5f;
            rect.anchorMin = rect.anchorMax = new Vector2(edge, 1); rect.pivot = Vector2.one * .5f; rect.localScale = Vector3.one; rect.localRotation = Quaternion.identity;
            rect.sizeDelta = new Vector2(w, h); rect.anchoredPosition = new Vector2(x + w * .5f - edge * ColdTheme.Reference.x, -y - h * .5f);
        }

        /// <summary>Swaps a control's old picture for one of the plain plates. The control still catches the same touches.</summary>
        public static ColdShape Plate(RectTransform rect, ColdShape.Kind kind, float inset, Color color, float margin = 0)
        {
            if (rect.TryGetComponent(out Image old)) { old.sprite = null; old.color = Color.clear; }
            var fill = ColdUI.Fill(rect, "Plate"); fill.offsetMin = Vector2.one * margin; fill.offsetMax = Vector2.one * -margin; fill.SetAsFirstSibling();
            var plate = ColdUI.Shape(fill, kind, inset, color);
            if (rect.TryGetComponent(out Button button)) { button.transition = Selectable.Transition.ColorTint; button.targetGraphic = plate; ColdUI.Dim(button); }
            return plate;
        }
        public static ColdArt Centre(Transform parent, string name, Texture picture, float w, float h)
        {
            var art = ColdUI.Art(parent, name, picture, 0, 0, w, h, true); var rect = art.rectTransform; rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * .5f; rect.anchoredPosition = Vector2.zero; return art;
        }
        static Color Dark(float alpha) { var color = ColdTheme.Ink; color.a = alpha; return color; }
        static void Hide(Transform parent, params string[] names) { foreach (Transform child in parent) if (names.Contains(child.name)) child.gameObject.SetActive(false); }
        static Transform Group(Transform control) { for (var item = control.parent; item != null; item = item.parent) if (item.name == "TopContainer" || item.name == "BottomContainer") return item; return control.parent; }

        GameObject[] previewed;
        /// <summary>Editor only: dresses copies of the HUD canvases, so an open level shows the new look before Play.</summary>
        public static void Preview(GameObject[] copies, int guardCount)
        {
            var made = new GameObject("Preview dresser") { hideFlags = HideFlags.HideAndDontSave }; var hud = made.AddComponent<ColdHud>(); hud.previewed = copies; hud.previewGuards = guardCount;
            try { hud.Dress(); if (hud.kills != null) hud.kills.text = "0 / " + guardCount; foreach (var copy in copies) foreach (var canvas in copy.GetComponentsInChildren<Canvas>(true)) if (Messages.Any(word => canvas.name.ToLowerInvariant().Contains(word))) Redress(canvas); }
            finally { DestroyImmediate(made); }
        }
        int previewGuards;

        void Dress()
        {
            if (ColdUI.Kit == null) return; // The shared pictures were never built: leave the old HUD alone.
            var roots = previewed ?? gameObject.scene.GetRootGameObjects(); IEnumerable<T> All<T>() where T : Component => roots.SelectMany(root => root.GetComponentsInChildren<T>(true));
            var buttons = All<Button>().ToArray(); var kit = ColdUI.Kit;
            Button Calls<T>(string method) => buttons.FirstOrDefault(button => Enumerable.Range(0, button.onClick.GetPersistentEventCount()).Any(i => button.onClick.GetPersistentTarget(i) is T && button.onClick.GetPersistentMethodName(i) == method));
            foreach (var item in All<RectTransform>().Where(item => item.name == "BottomContainer")) if (item.TryGetComponent(out Image shade)) shade.enabled = false;

            foreach (var stick in All<PlayerJoystick>())
            {
                var rect = (RectTransform)stick.transform; Put(rect, PageIn(Group(rect)), 64, 528, 200, 200); Plate(rect, ColdShape.Kind.Circle, 0, Dark(.34f)); Others.Add(rect.gameObject);
                if (rect.Find("Knob") is RectTransform knob) { knob.sizeDelta = Vector2.one * 84; knob.localScale = Vector3.one; var pale = ColdTheme.Text; pale.a = .62f; Plate(knob, ColdShape.Kind.Circle, 0, pale); }
            }
            foreach (var wheel in All<TakedownRadialWheel>())
            {
                var rect = (RectTransform)wheel.transform; Put(rect, PageIn(Group(rect)), 1460, 560, 172, 172); Plate(rect, ColdShape.Kind.Circle, 0, Dark(.72f)); Hide(rect, "Text (TMP)");
                if (rect.Find("_ico") is Transform old && old.TryGetComponent(out Image image)) image.enabled = false;
            }
            foreach (var button in buttons.Where(item => item.name == "StoneBtn"))
            {
                var rect = (RectTransform)button.transform; Put(rect, PageIn(Group(rect)), 1316, 612, 116, 116); Plate(rect, ColdShape.Kind.Circle, 0, Dark(.72f)); Hide(rect, "Text (TMP)"); Others.Add(rect.gameObject);
                if (!(rect.Find("_ico") is RectTransform icon)) continue;
                if (icon.TryGetComponent(out Image image)) image.enabled = false;
                icon.anchorMin = icon.anchorMax = icon.pivot = Vector2.one * .5f; icon.anchoredPosition = Vector2.zero; icon.localScale = Vector3.one; icon.sizeDelta = new Vector2(74, 41); Centre(icon, "Stone", kit.stone, 74, 41);
            }
            var lens = Calls<CameraZoom>(nameof(CameraZoom.ExecuteZoom));
            if (lens != null)
            {
                zoom = Enumerable.Range(0, lens.onClick.GetPersistentEventCount()).Select(i => lens.onClick.GetPersistentTarget(i)).OfType<CameraZoom>().First();
                var rect = (RectTransform)lens.transform; foreach (Transform child in rect) child.gameObject.SetActive(false);
                Put(rect, PageIn(Group(rect)), 1494, 430, 104, 104); Plate(rect, ColdShape.Kind.Circle, 0, Dark(.72f)); Others.Add(rect.gameObject);
                zoomLabel = ColdUI.Text(rect, "Zoom", "1×", 0, 29, 104, 46, 38, 700, ColdTheme.Text, false, TextAlignmentOptions.Midline);
            }
            var pause = buttons.FirstOrDefault(item => item.name == "PauseButton") ?? Calls<PauseScript>("Pause");
            if (pause != null)
            {
                var rect = (RectTransform)pause.transform; foreach (Transform child in rect) child.gameObject.SetActive(false);
                Put(rect, PageIn(Group(rect)), 1560, 36, 88, 88); Plate(rect, ColdShape.Kind.Circle, 0, Dark(.72f), 8); Others.Add(rect.gameObject);
                foreach (float x in new[] { 32f, 49f }) ColdUI.Shape(ColdUI.Rect(rect, "Bar", x, 30, 8, 28), ColdShape.Kind.Box, 0, ColdTheme.Text);
            }
            guards.AddRange(All<NPCController>());
            foreach (var guard in guards)
            {
                bool calm = guard.minimapIcon != null && guard.minimapIcon.color == guard.aliveColor; guard.aliveColor = ColdTheme.Text; guard.alertColor = ColdTheme.Alert; if (calm) guard.minimapIcon.color = ColdTheme.Text;
            }
            var count = All<RectTransform>().FirstOrDefault(item => item.name == "KillContainer");
            if (count != null && guards.Count + previewGuards > 0)
            {
                foreach (Transform child in count) child.gameObject.SetActive(false);
                Put(count, PageIn(Group(count)), 1362, 44, 174, 72); Plate(count, ColdShape.Kind.Slant, 24, Dark(.72f)); count.gameObject.SetActive(true); Others.Add(count.gameObject);
                ColdUI.Art(count, "Guards", kit.guards, 34, 17, 38, 38, true); kills = ColdUI.Text(count, "Enemies Down", "", 82, 16, 84, 41, 34, 700, ColdTheme.Text);
            }
            foreach (var map in All<RectTransform>().Where(item => item.name == "m_Window" && item.GetComponentInChildren<RawImage>(true) != null).ToArray())
            {
                Put(map, PageIn(map.parent), 44, 36, 156, 156); Hide(map, "N", "Boundary");
                if (!(map.Find("Image") is RectTransform window)) continue;
                float shrink = 156 / Mathf.Max(1, Mathf.Max(window.rect.width, window.sizeDelta.x)); window.anchorMin = window.anchorMax = window.pivot = Vector2.one * .5f; window.anchoredPosition = Vector2.zero; window.localScale = Vector3.one * shrink;
            }
            health = All<PlayerHealth>().FirstOrDefault();
            var strip = All<Canvas>().FirstOrDefault(item => item.renderMode == RenderMode.WorldSpace && item.name.StartsWith("Bar Canvas"));
            if (health != null && strip != null && strip.transform.Find("Health Bar (World)") is RectTransform before)
            {
                // A thin red strip over the player, only once they are hurt.
                foreach (Transform child in strip.transform) { if (!child.TryGetComponent(out CanvasGroup hidden)) hidden = child.gameObject.AddComponent<CanvasGroup>(); hidden.alpha = 0; hidden.blocksRaycasts = false; }
                var bar = new GameObject("Hurt Bar", typeof(RectTransform)); bar.layer = strip.gameObject.layer; var rect = (RectTransform)bar.transform; rect.SetParent(strip.transform, false);
                rect.anchorMin = before.anchorMin; rect.anchorMax = before.anchorMax; rect.pivot = before.pivot; rect.anchoredPosition = before.anchoredPosition; rect.sizeDelta = before.sizeDelta; rect.localScale = Vector3.Scale(before.localScale, new Vector3(1, .42f, 1)); rect.localRotation = before.localRotation;
                ColdUI.Shape(ColdUI.Fill(rect, "Track"), ColdShape.Kind.Box, 0, Dark(.7f)); hurtFill = ColdUI.Fill(rect, "Health"); ColdUI.Shape(hurtFill, ColdShape.Kind.Box, 0, ColdTheme.Alert); hurt = bar; hurt.SetActive(false);
            }
            Look();
        }
        PlayerHealth health; GameObject hurt; RectTransform hurtFill;
        void ShowHealth()
        {
            if (hurt == null || health == null) return;
            float left = Mathf.Clamp01(health.health / Mathf.Max(1, health.maxHealth)); bool show = left < .999f && left > 0 && !health.isDead;
            if (hurt.activeSelf != show) hurt.SetActive(show); if (show) hurtFill.anchorMax = new Vector2(left, 1);
        }

        void Look()
        {
            if (kills == null) return;
            int down = 0, all = 0; foreach (var guard in guards) if (guard != null) { if (guard.isDead) down++; if (guard.isDead || guard.gameObject.activeInHierarchy) all++; }
            most = Mathf.Max(most, all); string text = down + " / " + most; if (kills.text != text) kills.text = text;
        }
        void LateUpdate()
        {
            ShowHealth();
            if (zoomLabel != null && zoom != null) { string text = zoom.IsZoomedIn ? "2×" : "1×"; if (zoomLabel.text != text) zoomLabel.text = text; }
            if (Time.unscaledTime < nextLook) return;
            nextLook = Time.unscaledTime + .25f; Look();
        }
    }
}
