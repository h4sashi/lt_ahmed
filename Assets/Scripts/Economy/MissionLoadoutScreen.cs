using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using LtAhmed.Progression;
using SixPathStudios.TakedownsUI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SleepySailor.Economy
{
    /// <summary>Shared Shop presentation, with draft equipment committed only when deploying.</summary>
    public sealed class MissionLoadoutScreen : MonoBehaviour
    {
        enum Page { Operatives, Weapons, Takedowns }
        static MissionLoadoutScreen current;
        static readonly Color Accent = new Color(1, .824f, .102f), Cream = new Color(.96f, .94f, .89f), Muted = new Color(.64f, .64f, .59f);
        readonly List<GameObject> rows = new List<GameObject>();
        readonly List<Button> tabs = new List<Button>();
        List<int> selected;
        int primary;
        string scene, account, characterId, weaponId, previewKey;
        Action cancelled;
        float previousScale, refreshAt, openedAt;
        bool loading, editedMoves, editedEquipment, portrait;
        Page page = Page.Takedowns;
        DeploymentCatalog catalog;
        TakedownShopCatalog takedowns;
        RectTransform safe, hero, panel, cards, slots;
        GridLayoutGroup grid;
        CanvasScaler scaler;
        TMP_Text status, insight, section, heroName, heroDetail, missionName;
        Button deploy, back;
        EconomyClient economy;
        DeploymentPreview preview;
        static readonly string[] Tips = {
            "Default Stab and Sleeper Choke are included. Paid moves are optional.",
            "Tap an equipped takedown to make it your starting move.",
            "Choose an owned operative and weapon before each operation."
        };
        public static void Show(string scenePath, Action onCancelled = null)
        {
            if (current != null) return;
            var go = new GameObject("Pre-Mission Loadout"); DontDestroyOnLoad(go);
            current = go.AddComponent<MissionLoadoutScreen>();
            current.scene = scenePath; current.cancelled = onCancelled;
            current.previousScale = Time.timeScale; Time.timeScale = 0;
            current.account = TakedownLoadout.Scope; current.openedAt = Time.unscaledTime;
            current.catalog = Resources.Load<DeploymentCatalog>(DeploymentCatalog.ResourcePath);
            current.takedowns = Resources.Load<TakedownShopCatalog>("TakedownShopCatalog");
            if (EconomyClient.Enabled) current.economy = EconomyClient.Ensure();
            current.Build(); current.Refresh();
            if (current.economy != null) { current.economy.Changed += current.Refresh; current.economy.Refresh(); }
            EventSystem.current?.SetSelectedGameObject(current.tabs[(int)current.page].gameObject);
        }
        void Build()
        {
            var canvas = gameObject.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 32000;
            scaler = gameObject.AddComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.matchWidthOrHeight = .5f;
            gameObject.AddComponent<GraphicRaycaster>();
            Image("Backdrop", transform, Vector2.zero, Vector2.one, null, new Color(.035f, .034f, .031f)).raycastTarget = true;
            var cinema = Rect("Outpost Preview", transform, Vector2.zero, Vector2.one).gameObject.AddComponent<RawImage>(); cinema.raycastTarget = true;
            Image("Environment Shade", transform, Vector2.zero, Vector2.one, null, new Color(.025f, .035f, .04f, .12f));
            Image("Header Shade", transform, new Vector2(0, .92f), Vector2.one, null, new Color(.025f, .03f, .035f, .30f));
            Image("Footer Shade", transform, Vector2.zero, new Vector2(1, .10f), null, new Color(.025f, .03f, .035f, .35f));
            Image("Top Rule", transform, new Vector2(0, .996f), Vector2.one, null, Accent);
            safe = Rect("Safe Area", transform, Vector2.zero, Vector2.one);
            if (EventSystem.current == null) new GameObject("Loadout Events", typeof(EventSystem), typeof(StandaloneInputModule)).transform.SetParent(transform);
            back = Button("BACK", safe, new Vector2(.03f, .93f), new Vector2(.19f, .985f), Cancel);
            missionName = Text("", safe, new Vector2(.23f, .93f), new Vector2(.97f, .985f), 34, Cream);
            hero = Rect("Equipment Preview", safe, Vector2.zero, Vector2.one);
            if (catalog != null)
            {
                preview = gameObject.AddComponent<DeploymentPreview>(); preview.Initialize(catalog, cinema, hero);
                cinema.gameObject.AddComponent<DeploymentPreviewGesture>().Initialize(preview, hero);
            }
            Text("SWIPE TO ROTATE", hero, new Vector2(.03f, .94f), new Vector2(.65f, 1), 20, Muted);
            heroName = Text("", safe, new Vector2(.055f, .08f), new Vector2(.95f, .18f), 40, Cream);
            heroDetail = Text("", safe, new Vector2(.055f, .015f), new Vector2(.95f, .08f), 25, Muted);
            panel = Rect("Loadout Panel", safe, Vector2.zero, Vector2.one);
            Image("Equipment Shade", panel, new Vector2(-.015f, -.02f), new Vector2(1.015f, 1.02f), null, new Color(.025f, .03f, .035f, .55f));
            string[] names = { "OPERATIVE", "WEAPON", "TAKEDOWNS" };
            for (int i = 0; i < names.Length; i++)
            {
                Page target = (Page)i;
                var tab = Button(names[i], panel, new Vector2(.025f + i * .32f, .88f), new Vector2(.335f + i * .32f, .975f), () => { page = target; Refresh(); });
                tabs.Add(tab);
            }
            section = Text("", panel, new Vector2(.035f, .81f), new Vector2(.965f, .87f), 23, Muted);
            var scrollRoot = Rect("Owned Equipment", panel, new Vector2(.025f, .34f), new Vector2(.975f, .80f));
            var scroll = scrollRoot.gameObject.AddComponent<ScrollRect>(); scroll.horizontal = false; scroll.scrollSensitivity = 35; scroll.movementType = ScrollRect.MovementType.Clamped;
            var viewport = Rect("Viewport", scrollRoot, Vector2.zero, Vector2.one); viewport.gameObject.AddComponent<RectMask2D>();
            Image("Drag Surface", viewport, Vector2.zero, Vector2.one, null, new Color(0, 0, 0, .005f)).raycastTarget = true;
            cards = Rect("Equipment Cards", viewport, Vector2.zero, Vector2.one); cards.pivot = new Vector2(.5f, 1); cards.anchorMin = new Vector2(0, 1); cards.anchorMax = Vector2.one;
            grid = cards.gameObject.AddComponent<GridLayoutGroup>(); grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount; grid.constraintCount = 2; grid.spacing = new Vector2(10, 10); grid.padding = new RectOffset(2, 2, 2, 2);
            cards.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = viewport; scroll.content = cards;
            Image("Slot Rule", panel, new Vector2(.005f, .19f), new Vector2(.995f, .192f), null, new Color(.46f, .44f, .38f));
            Text("STARTING MOVE / TAP TO CHANGE", panel, new Vector2(.005f, .125f), new Vector2(.995f, .18f), 20, Muted);
            slots = Rect("Equipped Slots", panel, new Vector2(0, 0), new Vector2(1, .115f));
            status = Text("", safe, new Vector2(.41f, .235f), new Vector2(.92f, .275f), 20, Muted);
            insight = Text(Tips[0], safe, new Vector2(.08f, .15f), new Vector2(.72f, .21f), 20, Muted);
            deploy = Button("DEPLOY  >", safe, new Vector2(.77f, .15f), new Vector2(.92f, .21f), BeginLoading, true);
            Layout();
        }
        void Refresh()
        {
            if (loading || cards == null) return;
            if (account != TakedownLoadout.Scope) { account = TakedownLoadout.Scope; editedMoves = editedEquipment = false; }
            if (!editedMoves) { selected = TakedownLoadout.Equipped.ToList(); primary = TakedownLoadout.Primary; }
            if (!editedEquipment) { characterId = EquipmentLoadout.CharacterId; weaponId = EquipmentLoadout.WeaponId; }
            selected = TakedownLoadout.Normalize(selected, TakedownLoadout.Owns).ToList();
            if (!selected.Contains(primary)) primary = 0;
            if (!EquipmentLoadout.CanEquip("character", characterId)) characterId = EquipmentLoadout.DefaultCharacter;
            if (!EquipmentLoadout.CanEquip("weapon", weaponId)) weaponId = EquipmentLoadout.DefaultWeapon;
            foreach (var row in rows) { row.SetActive(false); Destroy(row); } rows.Clear();
            for (int i = 0; i < tabs.Count; i++)
            {
                bool active = i == (int)page;
                tabs[i].GetComponent<Image>().sprite = active ? catalog?.tabActive : catalog?.tabInactive;
                tabs[i].GetComponent<Image>().color = Color.white;
                tabs[i].GetComponentInChildren<TMP_Text>().color = active ? new Color(.08f, .08f, .07f) : Cream;
            }
            if (page == Page.Operatives) DrawCharacters();
            else if (page == Page.Weapons) DrawWeapons();
            else DrawTakedowns();
            for (int i = 0; i < TakedownLoadout.Capacity; i++)
            {
                int id = i < selected.Count ? selected[i] : -1;
                string label = id < 0 ? "+ EMPTY" : (id == primary ? "• " : "") + TakedownLoadout.Find(id).Name;
                var button = Button(label, slots, new Vector2(i / 3f + .004f, 0), new Vector2((i + 1) / 3f - .004f, 1), () => { if (id >= 0) { editedMoves = true; primary = id; Refresh(); } });
                var labelText = button.GetComponentInChildren<TMP_Text>();
                labelText.fontSizeMax = portrait ? 23 : 20; labelText.fontSizeMin = labelText.fontSizeMax * .8f;
                button.GetComponent<Image>().sprite = catalog?.card;
                button.GetComponent<Image>().color = id == primary ? new Color(.9f, .82f, .5f) : new Color(.55f, .55f, .52f);
                button.GetComponentInChildren<TMP_Text>().color = id == primary ? Accent : Muted;
                button.interactable = id >= 0; rows.Add(button.gameObject);
            }
            var mission = CampaignProgressionManager.Catalog?.ForScene(scene);
            missionName.text = "DEPLOY / " + (mission?.displayName ?? System.IO.Path.GetFileNameWithoutExtension(scene)).ToUpperInvariant();
            status.text = economy != null && !economy.IsReady ? "Sign in to sync purchases. Included gear is ready." : "Ready / Changes saved on deploy";
            if (catalog == null) { status.text = "Equipment presentation is unavailable. Go back and try again."; deploy.interactable = false; }
            UpdatePreview();
        }
        void DrawCharacters()
        {
            var entries = catalog?.characters?.characters ?? Array.Empty<PlayableCharacterCatalog.Entry>();
            int count = 0;
            foreach (var entry in entries)
            {
                if (!EquipmentLoadout.CanEquip("character", entry.id)) continue;
                count++;
                Card(entry.displayName, entry.id == characterId ? "EQUIPPED" : "SELECT OPERATIVE", entry.id == characterId,
                    entry.portrait, null, "C" + count.ToString("00"), () => { editedEquipment = true; characterId = entry.id; Refresh(); });
            }
            section.text = "OPERATIVES / " + count + " OWNED";
        }
        void DrawWeapons()
        {
            int count = 0;
            foreach (var entry in catalog?.weapons ?? Array.Empty<WeaponDetails>())
            {
                if (!EquipmentLoadout.CanEquip("weapon", entry.id)) continue;
                count++;
                Card(entry.name, entry.id == weaponId ? "EQUIPPED" : "SELECT WEAPON", entry.id == weaponId,
                    null, null, "W" + count.ToString("00"), () => { editedEquipment = true; weaponId = entry.id; Refresh(); });
            }
            section.text = "ARMORY / " + count + " OWNED";
        }
        void DrawTakedowns()
        {
            foreach (var move in TakedownLoadout.Moves)
            {
                bool owned = TakedownLoadout.Owns(move.Id), equipped = selected.Contains(move.Id);
                var art = move.Id == 0 ? catalog?.defaultStabArt : move.Id == 7 ? catalog?.chokeArt : takedowns?.packs?.Where(pack => pack.moves != null).SelectMany(pack => pack.moves).FirstOrDefault(item => item.animatorId == move.Id)?.thumbnail;
                string action = equipped ? (move.Id == 0 ? "INCLUDED / EQUIPPED" : "EQUIPPED / REMOVE") : owned ? "EQUIP" : GameShop.Price("takedown:" + move.Pack);
                var button = Card(move.Name, action, equipped, null, art, move.Id.ToString("00"), () => Choose(move.Id));
                button.interactable = move.Id != 0 && (owned || GameShop.WebsiteLinksAllowed);
                if (!owned && catalog?.lockIcon != null) Image("Locked", button.transform, new Vector2(.88f, .73f), new Vector2(.96f, .94f), catalog.lockIcon, Muted).preserveAspect = true;
            }
            section.text = "TAKEDOWNS / " + selected.Count + " OF 3 EQUIPPED";
        }
        Button Card(string name, string action, bool equipped, Texture portraitTexture, Sprite sprite, string number, Action click)
        {
            var rect = Rect(name, cards, Vector2.zero, Vector2.one);
            var art = rect.gameObject.AddComponent<Image>(); art.sprite = catalog?.card; art.type = UnityEngine.UI.Image.Type.Sliced; art.color = new Color(.65f, .65f, .62f);
            var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = art; button.onClick.AddListener(() => click());
            if (equipped) Image("Selection", rect, new Vector2(0, .12f), new Vector2(.008f, .88f), null, Accent);
            var thumb = Rect("Thumbnail", rect, new Vector2(.025f, .16f), new Vector2(.20f, .84f));
            if (portraitTexture != null)
            {
                thumb.gameObject.AddComponent<RectMask2D>();
                var raw = Rect("Portrait", thumb, Vector2.zero, Vector2.one).gameObject.AddComponent<RawImage>(); raw.texture = portraitTexture; raw.raycastTarget = false;
                var fit = raw.gameObject.AddComponent<AspectRatioFitter>(); fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; fit.aspectRatio = portraitTexture.width / (float)portraitTexture.height;
            }
            else if (sprite != null) Image("Move Art", thumb, Vector2.zero, Vector2.one, sprite, Cream).preserveAspect = true;
            else Text(number, thumb, Vector2.zero, Vector2.one, 42, equipped ? Accent : Muted).alignment = TextAlignmentOptions.Center;
            Text(name.ToUpperInvariant(), rect, new Vector2(.24f, .52f), new Vector2(.88f, .93f), portrait ? 25 : 24, Cream);
            Text(action, rect, new Vector2(.24f, .10f), new Vector2(.97f, .50f), 21, equipped ? Accent : Muted);
            rows.Add(rect.gameObject); return button;
        }
        void Choose(int id)
        {
            var move = TakedownLoadout.Find(id);
            if (!TakedownLoadout.Owns(id))
            {
                if (GameShop.OpenWebsite("takedown:" + move.Pack)) status.text = "Finish checkout on the website. Return here to sync ownership.";
                return;
            }
            editedMoves = true;
            if (selected.Contains(id)) selected.Remove(id);
            else if (selected.Count < TakedownLoadout.Capacity) selected.Add(id);
            else { status.text = "Three moves equipped. Remove an optional takedown first."; return; }
            Refresh();
        }
        void UpdatePreview()
        {
            var character = catalog?.characters?.characters?.FirstOrDefault(entry => entry.id == characterId);
            var weapon = catalog?.weapons?.FirstOrDefault(entry => entry.id == weaponId);
            bool showWeapon = page == Page.Weapons;
            heroName.text = showWeapon ? (weapon?.name ?? "WEAPON").ToUpperInvariant() : character?.displayName ?? "OPERATIVE";
            heroDetail.text = showWeapon ? "OPERATIVE / " + (character?.displayName ?? "") : "WEAPON / " + (weapon?.name ?? "").ToUpperInvariant();
            string key = (showWeapon ? "weapon/" + weaponId : "character/" + characterId);
            if (previewKey == key) return;
            previewKey = key; preview?.Show(showWeapon ? weapon?.weapon : character?.model, showWeapon);
        }
        void Update()
        {
            if (safe == null || Screen.width <= 0 || Screen.height <= 0) return;
            var area = Screen.safeArea; safe.anchorMin = new Vector2(area.xMin / Screen.width, area.yMin / Screen.height); safe.anchorMax = new Vector2(area.xMax / Screen.width, area.yMax / Screen.height);
            bool changed = portrait != (Screen.width < Screen.height);
            if (changed) { Layout(); Refresh(); }
            grid.cellSize = new Vector2(Mathf.Max(100, (cards.rect.width - 4 - grid.spacing.x * (grid.constraintCount - 1)) / grid.constraintCount), portrait ? 104 : 82);
            if (loading) return;
            if (Input.GetKeyDown(KeyCode.Escape)) { Cancel(); return; }
            if (Time.unscaledTime >= refreshAt)
            {
                refreshAt = Time.unscaledTime + 1;
                if (account != TakedownLoadout.Scope) Refresh();
                insight.text = Tips[(int)((Time.unscaledTime - openedAt) / 10) % Tips.Length];
            }
        }
        void Layout()
        {
            portrait = Screen.width < Screen.height;
            scaler.referenceResolution = portrait ? new Vector2(900, 1600) : new Vector2(1600, 900);
            Place(hero, portrait ? new Vector2(.03f, .49f) : new Vector2(.12f, .18f), portrait ? new Vector2(.97f, .92f) : new Vector2(.66f, .91f));
            Place(panel, portrait ? new Vector2(.03f, .15f) : new Vector2(.69f, .24f), portrait ? new Vector2(.97f, .39f) : new Vector2(.97f, .89f));
            grid.constraintCount = portrait ? 2 : 1;
            foreach (var tab in tabs) { var label = tab.GetComponentInChildren<TMP_Text>(); label.fontSizeMax = portrait ? 27 : 24; label.fontSizeMin = label.fontSizeMax * .8f; }
            heroName.alignment = heroDetail.alignment = TextAlignmentOptions.Center;
            Place(heroName.rectTransform, portrait ? new Vector2(.15f, .44f) : new Vector2(.19f, .115f), portrait ? new Vector2(.85f, .48f) : new Vector2(.59f, .17f));
            Place(heroDetail.rectTransform, portrait ? new Vector2(.10f, .41f) : new Vector2(.13f, .08f), portrait ? new Vector2(.90f, .44f) : new Vector2(.65f, .115f));
            for (int i = 0; i < tabs.Count; i++)
                Place((RectTransform)tabs[i].transform, new Vector2(i / 3f + .004f, .90f), new Vector2((i + 1) / 3f - .004f, 1));
            Place(section.rectTransform, new Vector2(.005f, .82f), new Vector2(.995f, .88f));
            Place((RectTransform)panel.Find("Owned Equipment"), new Vector2(0, .22f), new Vector2(1, .80f));
            Place(status.rectTransform, portrait ? new Vector2(.03f, .105f) : new Vector2(.69f, .15f), portrait ? new Vector2(.97f, .14f) : new Vector2(.97f, .225f));
            Place(insight.rectTransform, new Vector2(.03f, .02f), new Vector2(.65f, .07f));
            Place((RectTransform)deploy.transform, new Vector2(portrait ? .69f : .78f, .025f), new Vector2(.97f, portrait ? .095f : .115f));
        }
        void Cancel()
        {
            if (loading) return;
            Time.timeScale = previousScale;
            var callback = cancelled; cancelled = null; Destroy(gameObject); callback?.Invoke();
        }
        void BeginLoading()
        {
            if (loading || catalog == null) return;
            if (account != TakedownLoadout.Scope) { Refresh(); status.text = "Account changed. Review your loadout before deploying."; return; }
            if (!CampaignProgressionManager.CanLaunchScene(scene)) { status.text = "This mission is locked or unavailable."; return; }
            int character = Array.FindIndex(catalog.characters.characters, entry => entry.id == characterId);
            int weapon = Array.FindIndex(catalog.weapons, entry => entry.id == weaponId);
            if (character < 0 || weapon < 0 || !EquipmentLoadout.Save(characterId, weaponId, character, weapon)) { Refresh(); status.text = "Ownership changed. Choose available equipment before deploying."; return; }
            TakedownLoadout.Save(selected, primary);
            loading = true;
            foreach (var button in GetComponentsInChildren<Button>()) button.interactable = false;
            StartCoroutine(Load());
        }
        IEnumerator Load()
        {
            status.text = "LOADING OPERATION..."; yield return null;
            AsyncOperation operation = null;
            try { operation = SceneManager.LoadSceneAsync(scene); } catch (Exception error) { Debug.LogException(error); }
            if (operation == null)
            {
                loading = false; back.interactable = deploy.interactable = true; foreach (var tab in tabs) tab.interactable = true;
                Refresh(); status.text = "Unable to load. Go back or try again."; yield break;
            }
            while (!operation.isDone) { status.text = "LOADING OPERATION / " + Mathf.RoundToInt(Mathf.Clamp01(operation.progress / .9f) * 100) + "%"; yield return null; }
            Time.timeScale = 1; Destroy(gameObject);
        }
        void OnDestroy() { if (economy != null) economy.Changed -= Refresh; if (current == this) current = null; }
        static void Place(RectTransform rect, Vector2 min, Vector2 max) { rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = rect.offsetMax = Vector2.zero; }
        static RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); rect.SetParent(parent, false); Place(rect, min, max); return rect;
        }
        static Image Image(string name, Transform parent, Vector2 min, Vector2 max, Sprite sprite, Color color)
        {
            var image = Rect(name, parent, min, max).gameObject.AddComponent<Image>(); image.sprite = sprite; image.color = color; image.raycastTarget = false;
            if (sprite != null && sprite.border != Vector4.zero) image.type = UnityEngine.UI.Image.Type.Sliced;
            return image;
        }
        static TMP_Text Text(string value, Transform parent, Vector2 min, Vector2 max, float size, Color color)
        {
            var label = Rect("Label", parent, min, max).gameObject.AddComponent<TextMeshProUGUI>();
            label.text = value; label.fontSize = size; label.enableAutoSizing = true; label.fontSizeMin = size * .75f; label.fontSizeMax = size;
            label.color = color; label.raycastTarget = false; label.font = Resources.Load<TMP_FontAsset>("BarlowCondensed-Bold SDF") ?? TMP_Settings.defaultFontAsset;
            label.alignment = TextAlignmentOptions.MidlineLeft; return label;
        }
        Button Button(string label, Transform parent, Vector2 min, Vector2 max, Action action, bool primaryButton = false)
        {
            var rect = Rect(label, parent, min, max); var art = rect.gameObject.AddComponent<Image>(); art.sprite = primaryButton ? catalog?.primaryButton : catalog?.secondaryButton;
            art.type = UnityEngine.UI.Image.Type.Sliced; art.color = art.sprite != null ? Color.white : primaryButton ? Accent : Cream;
            var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = art; button.onClick.AddListener(() => action());
            var text = Text(label, rect, new Vector2(.045f, .06f), new Vector2(.955f, .94f), 34, primaryButton ? new Color(.08f, .08f, .07f) : Cream); text.alignment = TextAlignmentOptions.Center;
            return button;
        }
    }
}
