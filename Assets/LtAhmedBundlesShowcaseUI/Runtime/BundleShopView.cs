using System.Collections.Generic;
using System.Linq;
using SixPathStudios.TakedownsUI;
using SleepySailor.ColdStateUI;
using SleepySailor.Economy;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SixPathStudios.BundlesUI
{
    /// <summary>The Bundles tab. Everything in the bundle is listed before its price.</summary>
    public sealed class BundleShopView : MonoBehaviour
    {
        public BundleShopCatalog catalog;
        public Button backButton;
        public BundleShopPreview preview;
        public RectTransform design;
        ColdShopPage page;
        RectTransform contents;
        TMP_Text apart, saving;
        ColdUI.Row[] tiles;
        readonly List<ColdUI.Row> people = new List<ColdUI.Row>();
        NewMenuManager controller;
        int selected = 1, alone = -1;
        string message;
        float nextRefresh;
        public int Selected => selected;
        public Button BuyButton => page.main;
        public Button BundleTile(int index) => tiles[index].button;

        void Awake() => Build();
        void Build()
        {
            if (page != null) return;
            page = ColdShopPage.Build(transform, () => controller, Buy); design = page.frame; backButton = page.back;
            if (preview == null) preview = gameObject.AddComponent<BundleShopPreview>(); preview.Initialize(page.lane);
            contents = ColdUI.Rect(design, "Contents", 1216, 132, 408, 430);
            apart = ColdUI.Text(design, "Separately", "", 1224, 579, 262, 36, 30, 500, ColdTheme.Text);
            saving = ColdUI.Text(design, "Saving", "", 1476, 579, 148, 36, 30, 700, ColdTheme.Text, false, TextAlignmentOptions.MidlineRight);
            tiles = new ColdUI.Row[catalog.bundles.Length];
            for (int i = 0; i < tiles.Length; i++)
            {
                int index = i; tiles[i] = ColdUI.Tile(design, catalog.bundles[i].title, null, 76 + i * 216, 628, false, () => SelectBundle(index));
                tiles[i].art.Set(Portrait(catalog.bundles[i].characterId));
            }
        }

        public void Show(NewMenuManager owner)
        {
            controller = owner; gameObject.SetActive(true); Build(); page.lane.ReducedMotion = owner != null && owner.ReducedMotion; page.Open(0); page.Tiles(true);
            SelectBundle(Mathf.Clamp(selected, 0, catalog.bundles.Length - 1));
        }
        public void Hide() { if (preview != null) preview.Clear(); gameObject.SetActive(false); }

        PlayableCharacterCatalog.Entry Person(string id) => catalog.characterCatalog?.characters?.FirstOrDefault(entry => entry.id == id);
        Texture Portrait(string id) => ColdKit.Portrait(Person(id));
        static string[] People(BundleShopEntry bundle) => new[] { bundle.characterId }.Concat(bundle.additionalCharacterIds ?? System.Array.Empty<string>()).Where(id => !string.IsNullOrEmpty(id)).ToArray();

        public void SelectBundle(int index)
        {
            if (catalog == null || index < 0 || index >= catalog.bundles.Length) return;
            selected = index; message = null; alone = -1; var bundle = catalog.bundles[index];
            for (int i = 0; i < tiles.Length; i++) ColdUI.Paint(tiles[i], i == index);
            ColdList.Clear(contents); people.Clear(); float y = 0;
            foreach (string id in People(bundle))
            {
                int place = people.Count; var person = Person(id);
                var row = Row(ColdUI.Title(person?.displayName ?? id), Role(person?.alias), ColdKit.Portrait(person), ref y, () => Only(place)); people.Add(row);
            }
            var pack = Resources.Load<TakedownShopCatalog>("TakedownShopCatalog")?.packs?.FirstOrDefault(item => item.id == bundle.takedownPackId);
            if (pack != null && pack.moves.Length > 0)
            {
                var row = Row(ColdUI.Title(pack.title), pack.moves.Length + (pack.moves.Length == 1 ? " takedown" : " takedowns"), ColdUI.Kit?.Move(pack.moves[0].animatorId), ref y);
                if (row.art.Picture == null) row.art.Set(pack.moves[0].thumbnail);
            }
            if (bundle.bonusCoins > 0) Row(bundle.bonusCoins.ToString("N0") + " coins", "Added to your balance", ColdUI.Kit?.coinStack, ref y, null, true);
            page.lane.Title(bundle.title, bundle.tagline); ShowPeople(); Refresh();
        }
        /// <summary>The first word of the role, as the design shows it: "Tactical", "Recon".</summary>
        static string Role(string alias) => string.IsNullOrEmpty(alias) ? "" : ColdUI.Sentence(alias.Replace(" Specialist", "").Replace(" Operative", "").Replace("Field Support", "Support"));
        ColdUI.Row Row(string title, string detail, Texture picture, ref float y, System.Action click = null, bool whole = false)
        {
            var row = ColdUI.Card(contents, title, detail, picture, 0, y, 408, 92, false, click, whole);
            if (click == null) { row.button.enabled = false; row.plate.raycastTarget = false; }
            y += 102; return row;
        }
        // Tapping an operative shows them alone. Tapping again brings everyone back.
        void Only(int index)
        {
            alone = alone == index ? -1 : index;
            for (int i = 0; i < people.Count; i++) people[i].plate.color = i == alone ? ColdTheme.PanelOn : ColdTheme.Panel;
            ShowPeople();
        }
        void ShowPeople()
        {
            var bundle = catalog.bundles[selected];
            var all = new List<GameObject> { bundle.previewPrefab }; if (bundle.additionalPreviewPrefabs != null) all.AddRange(bundle.additionalPreviewPrefabs);
            all.RemoveAll(item => item == null);
            if (alone >= 0 && alone < all.Count) preview.Show(all[alone]); else if (all.Count > 0) preview.Show(all[0], all.Skip(1).ToArray());
        }

        public void Buy()
        {
            int index = selected;
            catalog.Purchase(index, (success, result) => { if (this == null) return; if (selected == index) message = success ? null : result; Refresh(); });
            Refresh();
        }
        void LateUpdate() { if (Time.unscaledTime >= nextRefresh) { nextRefresh = Time.unscaledTime + .2f; Refresh(); } }
        void Refresh()
        {
            if (page == null || catalog.bundles.Length == 0) return;
            page.ShowBalance(); var bundle = catalog.bundles[selected]; string sku = "bundle:" + bundle.id;
            bool owned = catalog.IsOwned(selected), pending = catalog.IsPending(selected);
            ColdUI.Main(page.main, pending ? "BUYING" : owned ? "OWNED" : GameShop.ActionLabel(sku), catalog.CanPurchase(selected) && !owned && !pending);
            page.note.text = !string.IsNullOrEmpty(message) ? message : GameShop.Note(sku);
            long together = GameShop.Product(sku)?.priceKobo ?? 0, separate = Separately(bundle);
            bool worthIt = together > 0 && separate > together;
            apart.text = worthIt ? GameShop.Naira(separate) + " separately" : ""; saving.text = worthIt ? "Save " + GameShop.Naira(separate - together) : "";
        }
        /// <summary>What the same things cost one by one, or 0 when any part has no price.</summary>
        static long Separately(BundleShopEntry bundle)
        {
            long total = 0;
            foreach (string sku in People(bundle).Select(id => "character:" + id).Append("takedown:" + bundle.takedownPackId))
            {
                var part = GameShop.Product(sku); if (part == null || !part.priceKobo.HasValue) return 0; total += part.priceKobo.Value;
            }
            var coins = GameShop.Product("credits-100");
            return coins?.priceKobo != null && coins.coinGrant > 0 ? total + bundle.bonusCoins * coins.priceKobo.Value / coins.coinGrant : total;
        }
    }
}
