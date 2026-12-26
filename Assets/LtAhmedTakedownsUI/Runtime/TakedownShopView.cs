using System;
using System.Linq;
using SleepySailor.ColdStateUI;
using SleepySailor.Economy;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SixPathStudios.TakedownsUI
{
    /// <summary>The Takedowns and Weapons tabs.</summary>
    public sealed class TakedownShopView : MonoBehaviour
    {
        public TakedownShopCatalog catalog;
        public TakedownShopPreview preview;
        public RectTransform design;
        public Button backButton;
        public Slider progress;
        ColdShopPage page;
        RectTransform player, takedownPage, weaponPage, moveList, loadout, weaponCells;
        ScrollRect weaponScroll;
        ColdUI.Row[] packTiles;
        ColdArt playIcon;
        TMP_Text slowLabel;
        NewMenuManager controller;
        DeploymentCatalog gear;
        int packIndex = 1, moveIndex, weaponIndex = -1;
        bool weaponsPage;
        float nextRefresh;
        string message, loadoutShown;
        public int Pack => packIndex;
        public int Move => moveIndex;
        public Button BuyButton => page.main;
        public Button PackTile(int index) => packTiles[index].button;
        public string WeaponId => weaponIndex >= 0 && weaponIndex < Weapons.Length ? Weapons[weaponIndex].id : null;
        WeaponDetails[] Weapons => gear != null && gear.weapons != null ? gear.weapons : Array.Empty<WeaponDetails>();

        void Awake() => Build();
        void Build()
        {
            if (page != null) return;
            gear = Resources.Load<DeploymentCatalog>(DeploymentCatalog.ResourcePath);
            page = ColdShopPage.Build(transform, () => controller, Buy); design = page.frame; backButton = page.back; preview.Initialize(page.lane);
            takedownPage = ColdUI.Fill(design, "Takedown Page"); weaponPage = ColdUI.Fill(design, "Weapon Page"); page.main.transform.SetAsLastSibling();
            moveList = Right(takedownPage, "Moves", 132, 306); loadout = Right(takedownPage, "Loadout", 446, 170);
            ColdUI.Text(loadout, "Heading", "Your loadout", 0, 0, 300, 34, 28, 500, ColdTheme.Text);
            var left = Left(takedownPage, "Packs", 76, 628, 640, 104); packTiles = new ColdUI.Row[catalog.packs.Length];
            for (int i = 0; i < packTiles.Length; i++)
            {
                int index = i; packTiles[i] = ColdUI.Tile(left, catalog.packs[i].title, null, i * 216, 0, false, () => SelectPack(index), true); Picture(packTiles[i].art, catalog.packs[i].moves[0]);
            }
            player = Left(takedownPage, "Playback", 726, 660, 440, 88);
            var toggle = ColdUI.Icon(player, "Pause", ColdUI.Kit?.pause, 0, 0, () => preview.Toggle(), 88, 40); playIcon = (ColdArt)toggle.targetGraphic;
            progress = ColdUI.Slider(player, "Move through the takedown", 94, 0, 240, 88, ColdTheme.Text); progress.onValueChanged.AddListener(value => preview.Seek(value));
            var slow = ColdUI.Shape(ColdUI.Rect(player, "Slow", 340, 0, 100, 88), ColdShape.Kind.Box, 0, Color.clear);
            slowLabel = ColdUI.Text(slow.transform, "Label", "Slow", 0, 25, 100, 38, 32, 700, ColdTheme.Text, false, TextAlignmentOptions.Midline);
            ColdUI.Control(slow, () => { preview.Speed = preview.Speed < 1 ? 1 : .3f; }).targetGraphic = slowLabel;
            weaponCells = ColdList.Build(weaponPage, "Weapons", 0, 132, 408, 480, out weaponScroll);
            var area = weaponScroll.viewport; area.anchorMin = area.anchorMax = Vector2.one; area.anchoredPosition = new Vector2(-472, -132);
            ColdUI.Text(Left(weaponPage, "Looks", 96, 683, 700, 36), "Looks Only", "Looks only. Every weapon handles the same.", 0, 0, 700, 36, 30, 500, ColdTheme.Text);
        }
        // On a narrower screen the tiles drop their pictures and the player tightens up, so the row ends before the Buy button.
        void Arrange()
        {
            bool tight = design.rect.width < 1650; if (arranged && tight == narrow) return; arranged = true; narrow = tight;
            for (int i = 0; i < packTiles.Length; i++)
            {
                var tile = packTiles[i]; ColdTheme.Place(tile.plate.rectTransform, i * (tight ? 164 : 216), 0, tight ? 156 : 206, 104);
                tile.art.gameObject.SetActive(!tight); ColdTheme.Place(tile.title.rectTransform, tight ? 16 : 86, 9, tight ? 132 : 112, 86);
            }
            float track = tight ? 146 : 240; player.anchoredPosition = new Vector2(tight ? 562 : 726, tight ? -636 : -660);
            ((RectTransform)progress.transform).sizeDelta = new Vector2(track, 88); var slow = (RectTransform)slowLabel.transform.parent;
            slow.anchoredPosition = new Vector2(94 + track + (tight ? 0 : 6), 0); slow.sizeDelta = new Vector2(tight ? 88 : 100, 88); slowLabel.rectTransform.sizeDelta = new Vector2(slow.sizeDelta.x, slowLabel.rectTransform.sizeDelta.y);
        }
        bool arranged, narrow;
        static RectTransform Right(Transform parent, string name, float y, float h)
        {
            var rect = ColdUI.Rect(parent, name, 0, y, 408, h); rect.anchorMin = rect.anchorMax = Vector2.one; rect.anchoredPosition = new Vector2(1216 - 1688, -y); return rect;
        }
        static RectTransform Left(Transform parent, string name, float x, float y, float w, float h) => ColdUI.Rect(parent, name, x, y, w, h);

        public void Show(NewMenuManager owner, bool showWeapons = false)
        {
            controller = owner; weaponsPage = showWeapons; message = null; gameObject.SetActive(true); Build();
            page.lane.ReducedMotion = owner != null && owner.ReducedMotion; page.Open(showWeapons ? 2 : 1); page.Tiles(!showWeapons); page.note.text = "";
            takedownPage.gameObject.SetActive(!showWeapons); weaponPage.gameObject.SetActive(showWeapons);
            if (showWeapons)
            {
                preview.Stop(); var stage = page.lane.Open(); stage.SetShot(new Vector3(0, 1.35f, 6.9f), Vector3.up, 22, stage.centre);
                SelectWeapon(weaponIndex >= 0 ? weaponIndex : Mathf.Max(0, Array.FindIndex(Weapons, item => item.id == EquipmentLoadout.WeaponId)));
                ColdList.Reveal(weaponScroll, weaponIndex / 2 * 150, 140);
            }
            else SelectPack(packIndex);
        }
        public void Hide() { preview.Clear(); if (page != null) page.lane.Clear(); gameObject.SetActive(false); }

        static void Picture(ColdArt art, TakedownShopMove move)
        {
            var drawn = ColdUI.Kit?.Move(move.animatorId); if (drawn != null) art.Set(drawn); else art.Set(move.thumbnail);
        }
        public void SelectPack(int index)
        {
            if (catalog == null || index < 0 || index >= catalog.packs.Length) return;
            packIndex = index; message = null; for (int i = 0; i < packTiles.Length; i++) ColdUI.Paint(packTiles[i], i == index);
            SelectMove(0);
        }
        public void SelectMove(int index)
        {
            var pack = catalog.packs[packIndex]; if (index < 0 || index >= pack.moves.Length) return;
            moveIndex = index; ColdList.Clear(moveList);
            for (int i = 0; i < pack.moves.Length; i++)
            {
                int at = i; var move = pack.moves[i];
                var row = ColdUI.Card(moveList, ColdUI.Title(move.title), MissionLoadoutScreen.MoveDetail(move, move.animatorId), null, 0, i * 102, 408, 92, false, () => SelectMove(at), true);
                row.button.name = "MoveRow" + i; row.plate.color = i == index ? ColdTheme.PanelOn : ColdTheme.Panel; Picture(row.art, move);
            }
            page.lane.Title(pack.title, ColdUI.Title(pack.moves[index].title)); preview.Show(pack.moves[index]);
            if (page.lane.Stage != null) page.lane.Stage.SetTitle(pack.title, ColdUI.Title(pack.moves[index].title));
            loadoutShown = null; Refresh();
        }
        public void SelectWeapon(int index)
        {
            if (index < 0 || index >= Weapons.Length) return;
            weaponIndex = index; message = null; var weapon = Weapons[index]; ColdList.Clear(weaponCells);
            for (int i = 0; i < Weapons.Length; i++)
            {
                int at = i; var item = Weapons[i]; bool on = i == index;
                var plate = ColdUI.Plate(weaponCells, item.name, i % 2 * 209, i / 2 * 150, 199, 140, on ? ColdTheme.PanelOn : ColdTheme.Panel);
                var picture = ColdUI.Kit?.Weapon(item.id);
                if (picture != null) ColdUI.Art(plate.transform, "Picture", picture, 8, 0, 183, 104, true);
                else ColdUI.Text(plate.transform, "Name", item.name, 14, 12, 172, 80, 28, 700, ColdTheme.Text, false, TextAlignmentOptions.MidlineLeft, true);
                ColdUI.Text(plate.transform, "Price", GameShop.Cost("weapon:" + item.id), 14, 100, 160, 34, 28, 600, on ? ColdTheme.Text : ColdTheme.Muted);
                if (on) ColdUI.Shape(ColdUI.Rect(plate.transform, "Line", 0, 134, 80, 6), ColdShape.Kind.Box, 0, ColdTheme.Yellow);
                ColdUI.Control(plate, () => SelectWeapon(at));
            }
            ColdList.Fit(weaponScroll, (Weapons.Length + 1) / 2 * 150 - 10);
            page.lane.Title(weapon.name, weapon.alias); page.lane.ShowWeapon(weapon.weapon); Refresh();
        }

        public void Buy()
        {
            if (weaponsPage) { BuyWeapon(); return; }
            int index = packIndex;
            catalog.Purchase(index, (success, result) => { if (this == null) return; if (index == packIndex && !weaponsPage) message = success ? null : result; Refresh(); });
            Refresh();
        }
        void BuyWeapon()
        {
            string id = WeaponId; int index = weaponIndex; if (id == null) return;
            if (GameShop.Owns("weapon:" + id)) { EquipmentLoadout.SelectWeapon(id, index); Refresh(); return; }
            GameShop.Purchase("weapon:" + id, (success, result) =>
            {
                if (this == null) return;
                if (index == weaponIndex && weaponsPage) message = success ? null : result;
                if (weaponsPage && success) SelectWeapon(weaponIndex); else Refresh();
            });
        }

        void Update()
        {
            if (page == null) return; Arrange();
            if (Time.unscaledTime >= nextRefresh) { nextRefresh = Time.unscaledTime + .2f; Refresh(); }
            if (weaponsPage) return;
            progress.SetValueWithoutNotify(preview.Progress);
            var icon = preview.Playing ? ColdUI.Kit?.pause : ColdUI.Kit?.right; if (playIcon.Picture != icon) playIcon.Set(icon);
            slowLabel.color = preview.Speed < 1 ? ColdTheme.Yellow : ColdTheme.Text;
        }
        void Refresh()
        {
            if (page == null || catalog == null) return;
            page.ShowBalance();
            if (weaponsPage)
            {
                string id = WeaponId; if (id == null) return; string item = "weapon:" + id; bool have = GameShop.Owns(item), inHand = have && EquipmentLoadout.WeaponId == id;
                ColdUI.Main(page.main, inHand ? "EQUIPPED" : have ? "EQUIP" : GameShop.ActionLabel(item), !inHand && (have || GameShop.CanPurchase(item)));
                page.note.text = !string.IsNullOrEmpty(message) ? message : have ? "" : GameShop.Note(item); return;
            }
            string sku = "takedown:" + catalog.packs[packIndex].id; bool owned = catalog.IsOwned(packIndex), pending = catalog.IsPending(packIndex);
            ColdUI.Main(page.main, pending ? "BUYING" : owned ? "OWNED" : GameShop.ActionLabel(sku), !owned && !pending && GameShop.CanPurchase(sku));
            page.note.text = !string.IsNullOrEmpty(message) ? message : GameShop.Note(sku); DrawLoadout();
        }
        void DrawLoadout()
        {
            var equipped = TakedownLoadout.Equipped; string key = string.Join(",", equipped); if (key == loadoutShown) return; loadoutShown = key;
            for (int i = loadout.childCount - 1; i >= 0; i--) if (loadout.GetChild(i).name != "Heading") { loadout.GetChild(i).gameObject.SetActive(false); Destroy(loadout.GetChild(i).gameObject); }
            for (int i = 0; i < TakedownLoadout.Capacity; i++)
            {
                float x = i * 139.5f; var plate = ColdUI.Plate(loadout, "Slot " + i, x, 42, 129, 84, ColdTheme.Panel);
                if (i >= equipped.Length) { ColdUI.Text(plate.transform, "Empty", "Empty", 0, 25, 129, 34, 28, 500, ColdTheme.Muted, false, TextAlignmentOptions.Midline); continue; }
                int id = equipped[i]; var art = ColdUI.Art(plate.transform, "Picture", ColdUI.Kit?.Move(id), 4, 4, 121, 76, true); art.color = ColdTheme.Muted;
                if (art.Picture == null) { var move = catalog.packs.SelectMany(pack => pack.moves).FirstOrDefault(item => item.animatorId == id); if (move != null) art.Set(move.thumbnail); }
                ColdUI.Text(loadout, "Name " + i, id == 0 ? "Stab" : ColdUI.Title(TakedownLoadout.Find(id).Name), x, 131, 134, 31, 26, 500, ColdTheme.Text);
            }
        }
    }
}
