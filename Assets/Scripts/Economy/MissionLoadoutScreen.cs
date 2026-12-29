using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using LtAhmed.Progression;
using SixPathStudios.TakedownsUI;
using SleepySailor.ColdStateUI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SleepySailor.Economy
{
    /// <summary>Opens on the mission and the last gear used. Every change is saved as it is made.</summary>
    public sealed class MissionLoadoutScreen : MonoBehaviour
    {
        enum Page { Overview, Operatives, Weapons, Takedowns }
        const float RowStep = 98, ListTop = 132, ListHeight = 480, SyncWait = 3;
        static MissionLoadoutScreen current;
        List<int> selected;
        int primary, watched = -1;
        string scene, account, characterId, weaponId;
        Action cancelled;
        float previousScale, refreshAt;
        bool loading, editorAttempt;
        Page page = Page.Overview;
        DeploymentCatalog catalog;
        TakedownShopCatalog takedowns;
        EconomyClient economy;
        ColdLane lane;
        DeploymentPreview preview;
        TakedownShopPreview moves;
        CanvasGroup controls;
        RectTransform frame, overview, cards, tiles;
        ScrollRect list;
        TMP_Text heading, status, operativeName, weaponName;
        ColdArt operativeArt, weaponArt;
        RectTransform takedownCard;
        Button deploy, back;
        GameObject startWith;

        /// <param name="editorAttempt">The level is being tried out in the editor, so it may be locked or not in the build list.</param>
        public static void Show(string scenePath, Action onCancelled = null, bool editorAttempt = false)
        {
            if (current != null) return;
            var go = new GameObject("Pre-Mission Loadout"); DontDestroyOnLoad(go);
            current = go.AddComponent<MissionLoadoutScreen>();
            current.scene = scenePath; current.cancelled = onCancelled; current.editorAttempt = editorAttempt && Application.isEditor;
            current.previousScale = Time.timeScale; Time.timeScale = 0;
            current.account = TakedownLoadout.Scope;
            current.catalog = Resources.Load<DeploymentCatalog>(DeploymentCatalog.ResourcePath);
            current.takedowns = Resources.Load<TakedownShopCatalog>("TakedownShopCatalog");
            if (EconomyClient.Enabled) current.economy = EconomyClient.Ensure();
            current.Build(); current.Refresh();
            if (current.economy != null) { current.economy.Changed += current.Refresh; current.economy.Refresh(); }
            EventSystem.current?.SetSelectedGameObject(current.deploy.gameObject);
        }

        void Build()
        {
            var canvas = gameObject.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 32000;
            UICanvasScaling.Configure(gameObject.AddComponent<CanvasScaler>()); gameObject.AddComponent<GraphicRaycaster>();
            if (EventSystem.current == null) new GameObject("Loadout Events", typeof(EventSystem), typeof(StandaloneInputModule)).transform.SetParent(transform);
            lane = ColdLane.Build(transform); lane.ReducedMotion = CalmMotion; lane.room = new Vector2(76, 496);
            preview = gameObject.AddComponent<DeploymentPreview>(); preview.Initialize(catalog, lane);
            lane.output.gameObject.AddComponent<DeploymentPreviewGesture>().Initialize(lane.Rotate);
            var shop = Resources.Load<GameObject>("LtAhmedTakedownShop")?.GetComponent<TakedownShopPreview>();
            if (shop != null)
            {
                moves = gameObject.AddComponent<TakedownShopPreview>(); moves.attackerPrefab = shop.attackerPrefab; moves.victimPrefab = shop.victimPrefab; moves.Initialize(lane);
            }
            frame = ColdUI.Frame(transform, true); controls = frame.gameObject.AddComponent<CanvasGroup>();
            var kit = ColdUI.Kit;
            back = ColdUI.Icon(frame, "BACK", kit?.back, 40, 24, Cancel);
            heading = ColdUI.Text(frame, "Heading", "DEPLOY", 136, 37, 500, 62, 52, 800, ColdTheme.Text, true);

            overview = ColdUI.Rect(frame, "Overview", 1216, 0, 408, 780);
            Gear("OPERATIVE", "Operative", 164, Page.Operatives, false, out operativeName, out operativeArt);
            Gear("WEAPON", "Weapon", 286, Page.Weapons, true, out weaponName, out weaponArt);
            var plate = ColdUI.Plate(overview, "TAKEDOWNS", 0, 408, 408, 190, ColdTheme.Panel); takedownCard = plate.rectTransform;
            ColdUI.Text(plate.transform, "Kind", "Takedowns", 20, 21, 260, 34, 28, 500, ColdTheme.Muted);
            ColdUI.Art(plate.transform, "Open", kit?.chevron, 358, 23, 30, 30, true).color = ColdTheme.Muted;
            ColdUI.Control(plate, () => Open(Page.Takedowns));

            cards = ColdList.Build(frame, "Owned Equipment", 1216, ListTop, 408, ListHeight, out list);
            tiles = ColdUI.Rect(frame, "Equipped Slots", 76, 628, 640, 104);
            var hint = ColdUI.Text(frame, "Start With", "Tap the one to start with", 76, 584, 420, 34, 28, 500, ColdTheme.Text); startWith = hint.gameObject;
            status = ColdUI.Text(frame, "Status", "", 76, 740, 1080, 34, 28, 500, ColdTheme.Text);
            deploy = ColdUI.Button(frame, "DEPLOY", 1216, 628, 408, 104, 48, true, BeginLoading);
        }

        static bool CalmMotion { get { var menu = FindFirstObjectByType<NewMenuManager>(); return menu != null && menu.ReducedMotion; } }

        void Gear(string name, string kind, float y, Page target, bool whole, out TMP_Text label, out ColdArt art)
        {
            var plate = ColdUI.Plate(overview, name, 0, y, 408, 108, ColdTheme.Panel);
            art = ColdUI.Art(plate.transform, "Picture", null, 8, 0, 104, 108, whole);
            ColdUI.Text(plate.transform, "Kind", kind, 128, 18, 220, 34, 28, 500, ColdTheme.Muted);
            label = ColdUI.Text(plate.transform, "Name", "", 128, 51, 226, 38, 32, 700, ColdTheme.Text);
            ColdUI.Art(plate.transform, "Open", ColdUI.Kit?.chevron, 358, 39, 30, 30, true).color = ColdTheme.Muted;
            ColdUI.Control(plate, () => Open(target));
        }

        void Refresh()
        {
            if (loading || cards == null) return;
            account = TakedownLoadout.Scope;
            selected = TakedownLoadout.Equipped.ToList(); primary = TakedownLoadout.Primary;
            characterId = EquipmentLoadout.CharacterId; weaponId = EquipmentLoadout.WeaponId;
            if (!selected.Contains(primary)) primary = 0;
            if (!EquipmentLoadout.CanEquip("character", characterId)) characterId = EquipmentLoadout.DefaultCharacter;
            if (!EquipmentLoadout.CanEquip("weapon", weaponId)) weaponId = EquipmentLoadout.DefaultWeapon;
            ColdList.Clear(cards); ColdList.Clear(tiles);
            heading.text = page == Page.Overview ? "DEPLOY" : page == Page.Operatives ? "OPERATIVE" : page == Page.Weapons ? "WEAPON" : "TAKEDOWNS";
            overview.gameObject.SetActive(page == Page.Overview); list.gameObject.SetActive(page != Page.Overview);
            tiles.gameObject.SetActive(page == Page.Takedowns); startWith.SetActive(page == Page.Takedowns);
            var character = catalog?.characters?.characters?.FirstOrDefault(entry => entry.id == characterId);
            var weapon = catalog?.weapons?.FirstOrDefault(entry => entry.id == weaponId);
            status.text = economy != null && !economy.IsReady && TakedownLoadout.Scope == "guest" ? "Playing as a guest. Sign in to use gear you bought." : "";
            if (page == Page.Overview) DrawOverview(character, weapon);
            else if (page == Page.Operatives) DrawCharacters();
            else if (page == Page.Weapons) DrawWeapons();
            else DrawTakedowns();
            if (catalog == null) { status.text = "Your gear could not be loaded. Go back and try again."; deploy.interactable = false; }
            DrawStage(character, weapon);
        }

        void DrawOverview(PlayableCharacterCatalog.Entry character, WeaponDetails weapon)
        {
            operativeName.text = PersonName(character); operativeArt.Set(ColdKit.Portrait(character));
            weaponName.text = weapon?.name ?? "Weapon"; weaponArt.Set(ColdUI.Kit?.Weapon(weaponId));
            for (int i = takedownCard.childCount - 1; i >= 0; i--) if (takedownCard.GetChild(i).name == "Move") Destroy(takedownCard.GetChild(i).gameObject);
            for (int i = 0; i < selected.Count; i++)
            {
                var cell = ColdUI.Rect(takedownCard, "Move", 20 + i * 126, 62, 122, 118);
                Picture(ColdUI.Art(cell, "Picture", null, 0, 0, 116, 76, true), selected[i]);
                ColdUI.Text(cell, "Name", ShortName(selected[i]), 0, 82, 116, 31, 26, 500, ColdTheme.Text);
            }
        }

        /// <summary>The move's drawn icon where the pack has one, or its shop thumbnail.</summary>
        void Picture(ColdArt art, int id)
        {
            var drawn = ColdUI.Kit?.Move(id);
            if (drawn != null) { art.Set(drawn); return; }
            art.Set(FindMove(id)?.thumbnail ?? (id == 0 ? catalog?.defaultStabArt : id == 7 ? catalog?.chokeArt : null));
        }
        TakedownShopMove FindMove(int id) => takedowns?.packs?.Where(pack => pack.moves != null).SelectMany(pack => pack.moves).FirstOrDefault(item => item.animatorId == id);
        static string PersonName(PlayableCharacterCatalog.Entry entry) => entry == null ? "Operative" : ColdUI.Title(entry.displayName.Replace("LT. ", ""));
        static string MoveName(int id) => ColdUI.Title(TakedownLoadout.Find(id)?.Name);
        static string ShortName(int id) => id == 0 ? "Stab" : id == 7 ? "Choke" : id == 6 ? "Karate Chop" : id == 1 ? "Flip Stab" : MoveName(id);
        /// <summary>How the move is done and how long it takes, read from its own animation.</summary>
        public static string MoveDetail(TakedownShopMove move, int id) => id == 0 ? "Always equipped" :
            (id == 1 || id == 4 || id == 8 ? "Blade" : "Bare hands") + (move?.attackerClip != null ? ", " + move.attackerClip.length.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " s" : "");

        void Open(Page target)
        {
            if (loading) return;
            page = target; watched = -1; list.content.anchoredPosition = Vector2.zero; Refresh();
        }
        // Saves one choice at a time, so an item that has not synced yet is never written over.
        void Change(Action save)
        {
            if (loading) return;
            if (account != TakedownLoadout.Scope) { Refresh(); status.text = "You are signed in to a different account now. Check your gear."; return; }
            save(); Refresh();
        }
        void SaveMoves(Action edit)
        {
            if (economy != null && !economy.IsReady && TakedownLoadout.Scope != "guest") { status.text = "Still syncing your takedowns. Try again in a moment."; return; }
            Change(() => { edit(); TakedownLoadout.Save(selected, primary); });
        }

        void DrawCharacters()
        {
            var entries = catalog?.characters?.characters ?? Array.Empty<PlayableCharacterCatalog.Entry>();
            float y = 0;
            foreach (var entry in entries)
            {
                if (!EquipmentLoadout.CanEquip("character", entry.id)) continue;
                ColdUI.Card(cards, PersonName(entry), ColdUI.Sentence(entry.alias), ColdKit.Portrait(entry), 0, y, 408, 90, entry.id == characterId,
                    () => Change(() => EquipmentLoadout.SelectCharacter(entry.id, Array.IndexOf(entries, entry)))).button.name = entry.displayName;
                y += RowStep;
            }
            Finish(y, "See all operatives", "Character");
        }
        void DrawWeapons()
        {
            float y = 0;
            foreach (var entry in catalog?.weapons ?? Array.Empty<WeaponDetails>())
            {
                if (!EquipmentLoadout.CanEquip("weapon", entry.id)) continue;
                ColdUI.Card(cards, entry.name, entry.alias, ColdUI.Kit?.Weapon(entry.id), 0, y, 408, 90, entry.id == weaponId,
                    () => Change(() => EquipmentLoadout.SelectWeapon(entry.id, Array.IndexOf(catalog.weapons, entry))), true);
                y += RowStep;
            }
            Finish(y, "More in the shop", "ShopWeapons");
        }
        void DrawTakedowns()
        {
            if (watched < 0) watched = primary != 0 ? primary : selected.LastOrDefault(id => id != 0);
            float y = 0;
            foreach (var move in TakedownLoadout.Moves)
            {
                if (!TakedownLoadout.Owns(move.Id)) continue;
                var row = ColdUI.Card(cards, MoveName(move.Id), MoveDetail(FindMove(move.Id), move.Id), null, 0, y, 408, 90, selected.Contains(move.Id), () => Choose(move.Id), true);
                Picture(row.art, move.Id); y += RowStep;
            }
            Finish(y, "More in the shop", "Shop");
            for (int i = 0; i < selected.Count; i++)
            {
                int id = selected[i];
                var tile = ColdUI.Tile(tiles, id == 0 ? "STAB" : MoveName(id).ToUpperInvariant(), null, i * 216, 0, id == primary, () => { watched = id; SaveMoves(() => primary = id); }, true);
                Picture(tile.art, id);
            }
        }
        void Finish(float height, string link, string action)
        {
            // From a mission there is no menu to open, so the link only shows when it can work.
            if (FindFirstObjectByType<NewMenuManager>() != null) { ColdUI.Link(cards, link, 0, height - 8, 408, () => Leave(action)); height += 80; }
            ColdList.Fit(list, height);
        }
        void Choose(int id)
        {
            watched = id;
            if (id == 0) { Refresh(); status.text = "The stab is always with you."; return; }
            string note = null;
            SaveMoves(() =>
            {
                if (selected.Remove(id)) return;
                if (selected.Count >= TakedownLoadout.Capacity)
                {
                    // Full: swap out the move that is neither the free stab nor the starting one.
                    int swapped = selected.Last(other => other != 0 && other != primary);
                    selected.Remove(swapped); note = MoveName(id) + " replaced " + MoveName(swapped) + ".";
                }
                selected.Add(id);
            });
            if (note != null) status.text = note;
        }

        void DrawStage(PlayableCharacterCatalog.Entry character, WeaponDetails weapon)
        {
            if (catalog == null) return;
            lane.most = page == Page.Takedowns ? .86f : 1; lane.floor = page == Page.Takedowns ? 575 : 0;
            var mission = CampaignProgressionManager.Catalog?.ForScene(scene);
            if (page == Page.Overview) lane.Title(mission?.displayName ?? System.IO.Path.GetFileNameWithoutExtension(scene), mission?.description);
            else if (page == Page.Operatives) lane.Title(PersonName(character), ColdUI.Sentence(character?.alias));
            else if (page == Page.Weapons) lane.Title(weapon?.name, weapon?.alias);
            else lane.Title(MoveName(watched), "");
            var move = page == Page.Takedowns ? FindMove(watched) : null;
            if (move != null && moves != null && moves.Available) { if (showing != watched) { showing = watched; moves.Show(move); } return; }
            showing = -1; if (moves != null) moves.Stop();
            // The stab and any move without a paired clip show the operative instead.
            preview.Show(page == Page.Weapons ? weapon?.weapon : character?.model, page == Page.Weapons);
            var stage = lane.Stage; if (stage != null) stage.SetShot(new Vector3(0, 1.35f, 6.9f), Vector3.up, 22, stage.centre);
        }
        int showing = -1;

        void Update()
        {
            if (loading || cards == null) return;
            if (Input.GetKeyDown(KeyCode.Escape)) { Cancel(); return; }
            if (Time.unscaledTime < refreshAt) return;
            refreshAt = Time.unscaledTime + 1;
            if (account != TakedownLoadout.Scope) Refresh();
        }

        void Cancel()
        {
            if (loading) return;
            if (page != Page.Overview) { Open(Page.Overview); return; }
            Close();
        }
        // The shop and the roster come back here, to the same mission.
        void Leave(string action)
        {
            if (loading) return;
            var menu = FindFirstObjectByType<NewMenuManager>(); string mission = System.IO.Path.GetFileNameWithoutExtension(scene);
            Close(); if (menu != null) menu.OpenFromDeploy(action, mission);
        }
        void Close()
        {
            Time.timeScale = previousScale;
            var callback = cancelled; cancelled = null; Destroy(gameObject); callback?.Invoke();
        }

        void BeginLoading()
        {
            if (loading || catalog == null) return;
            if (account != TakedownLoadout.Scope) { Refresh(); status.text = "You are signed in to a different account now. Check your gear."; return; }
            if (!editorAttempt && !CampaignProgressionManager.CanLaunchScene(scene)) { status.text = "This mission is locked."; return; }
            loading = true; controls.interactable = false; StartCoroutine(Load());
        }

        IEnumerator Load()
        {
            // Purchases may still be on their way. Wait a moment for them, then go: the saved choice is never replaced
            // by a free one just because the shop was slow.
            bool Syncing() => economy != null && !economy.IsReady && TakedownLoadout.Scope != "guest";
            if (Syncing())
            {
                status.text = "Getting your gear";
                float until = Time.unscaledTime + SyncWait; while (Syncing() && Time.unscaledTime < until) yield return null;
            }
            if (!Syncing())
            {
                string operative = EquipmentLoadout.CharacterId, blade = EquipmentLoadout.WeaponId;
                EquipmentLoadout.Save(operative, blade, Array.FindIndex(catalog.characters.characters, entry => entry.id == operative), Array.FindIndex(catalog.weapons, entry => entry.id == blade));
            }
            var screen = LoadingScreen(out var bar, out var soft); yield return null;
            AsyncOperation operation = null;
            try
            {
#if UNITY_EDITOR
                if (editorAttempt) operation = UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(scene, new LoadSceneParameters(LoadSceneMode.Single));
                else
#endif
                    operation = SceneManager.LoadSceneAsync(scene);
            } catch (Exception error) { Debug.LogException(error); }
            if (operation == null)
            {
                Destroy(screen); loading = false; controls.alpha = 1; controls.interactable = true; Refresh();
                status.text = "Couldn't load the mission. Try again."; yield break;
            }
            // One picture is kept in memory while loading, not two scenes.
            if (moves != null) moves.Stop(); lane.Clear();
            float shown = 0;
            while (!operation.isDone)
            {
                shown = Mathf.Max(shown, Mathf.Clamp01(operation.progress / .9f));
                bar.localScale = new Vector3(Mathf.Max(.001f, shown), 1, 1); soft.color = new Color(1, 1, 1, 1 - shown); yield return null;
            }
            Time.timeScale = 1; Destroy(gameObject);
        }

        GameObject LoadingScreen(out RectTransform bar, out RawImage soft)
        {
            controls.alpha = 0;
            var mission = CampaignProgressionManager.Catalog?.ForScene(scene);
            var root = ColdUI.Fill(transform, "Loading"); root.gameObject.AddComponent<ColdBleed>();
            ColdUI.Shape(ColdUI.Fill(root, "Black"), ColdShape.Kind.Box, 0, Color.black).raycastTarget = true;
            Texture picture = mission?.Thumbnail != null ? mission.Thumbnail.texture : ColdUI.Kit?.loading;
            var sharp = ColdUI.Fill(root, "Picture").gameObject.AddComponent<RawImage>(); sharp.texture = picture; sharp.raycastTarget = false; sharp.gameObject.AddComponent<ColdCover>();
            // Shrunk once to a tiny copy: stretched back up it looks blurred, and costs nothing while loading.
            soft = ColdUI.Fill(root, "Soft Picture").gameObject.AddComponent<RawImage>(); soft.raycastTarget = false;
            if (picture != null) { small = Shrink(picture); soft.texture = small; } soft.gameObject.AddComponent<ColdCover>();
            ColdUI.Shape(ColdUI.Fill(root, "Shade"), ColdShape.Kind.Box, 0, new Color(.03f, .03f, .04f, .5f));
            var words = ColdUI.Frame(root, true);
            if (mission != null) ColdUI.Text(words, "Number", "Mission " + mission.campaignOrder, 96, 414, 500, 43, 36, 500, ColdTheme.Muted);
            Wide(ColdUI.Text(words, "Mission", (mission?.displayName ?? System.IO.Path.GetFileNameWithoutExtension(scene)).ToUpperInvariant(), 96, 453, 1300, 110, 92, 800, ColdTheme.Text, true));
            Wide(ColdUI.Text(words, "Objective", mission?.description, 96, 572, 1300, 43, 36, 500, ColdTheme.Text));
            var track = ColdUI.Bar(words, 98, 660, 1497, new Color(ColdTheme.Text.r, ColdTheme.Text.g, ColdTheme.Text.b, .24f)).rectTransform;
            track.anchorMin = new Vector2(0, 1); track.anchorMax = Vector2.one; track.offsetMin = new Vector2(98, -668); track.offsetMax = new Vector2(-93, -660);
            var fill = ColdUI.Fill(track, "Progress"); fill.pivot = new Vector2(0, .5f); ColdUI.Shape(fill, ColdShape.Kind.Slant, 5, ColdTheme.Yellow);
            fill.localScale = new Vector3(.001f, 1, 1); bar = fill;
            ColdUI.Text(words, "Loading Label", "Loading", 96, 689, 300, 38, 32, 500, ColdTheme.Text); return root.gameObject;
        }
        // Runs from the left margin to the right one, whatever the screen shape.
        static void Wide(TMP_Text label)
        {
            var rect = label.rectTransform; float top = rect.offsetMax.y, bottom = rect.offsetMin.y;
            rect.anchorMin = new Vector2(0, 1); rect.anchorMax = Vector2.one; rect.offsetMin = new Vector2(96, bottom); rect.offsetMax = new Vector2(-93, top);
        }
        RenderTexture small;
        static RenderTexture Shrink(Texture picture)
        {
            var steps = new List<RenderTexture>(); Texture from = picture;
            for (int width = 384; width >= 48; width /= 2)
            {
                var step = RenderTexture.GetTemporary(width, Mathf.Max(8, width * picture.height / picture.width), 0); step.filterMode = FilterMode.Bilinear;
                Graphics.Blit(from, step); steps.Add(step); from = step;
            }
            var result = new RenderTexture(from.width, from.height, 0) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp }; Graphics.Blit(from, result);
            foreach (var step in steps) RenderTexture.ReleaseTemporary(step); return result;
        }

        void OnDestroy()
        {
            if (economy != null) economy.Changed -= Refresh;
            if (small != null) { small.Release(); Destroy(small); }
            if (current == this) current = null;
        }
    }
}
