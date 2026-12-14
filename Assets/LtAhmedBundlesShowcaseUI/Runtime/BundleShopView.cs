using System.Linq;
using TMPro;
using SleepySailor.Economy;
using UnityEngine;
using UnityEngine.UI;

namespace SixPathStudios.BundlesUI
{
    public sealed class BundleShopView : MonoBehaviour
    {
        public BundleShopCatalog catalog;
        public RectTransform design;
        public Button backButton;
        public RawImage modelOutput;
        public BundleShopPreview preview;
        NewMenuManager controller;
        int selected = 1;
        string message;
        float nextRefresh;
        Transform Node(string name) => design.Find(name);
        TMP_Text Label(string name) => Node(name).GetComponent<TMP_Text>();
        Image Picture(string name) => Node(name).GetComponent<Image>();
        Button Control(string name) => Node(name).GetComponent<Button>();

        void Awake()
        {
            SixPathStudios.MainMenuUI.ShopScreenLayout.Install(gameObject, design);
            backButton.onClick.AddListener(() => controller.BackToOperations());
            Control("TabWEAPONS").onClick.AddListener(() => controller.OnAction("ShopWeapons"));
            Control("TabTAKEDOWNS").onClick.AddListener(() => controller.OnAction("Shop"));
            Control("TabBUNDLES").onClick.AddListener(() => controller.OnAction("ShopBundles"));
            for (int i = 0; i < 3; i++)
            {
                int index = i;
                Control("BundleCard" + i).onClick.AddListener(() => SelectBundle(index));
            }
            Control("CarouselPrevious").onClick.AddListener(() => SelectBundle((selected + catalog.bundles.Length - 1) % catalog.bundles.Length));
            Control("CarouselNext").onClick.AddListener(() => SelectBundle((selected + 1) % catalog.bundles.Length));
            Control("PreviewButton").onClick.AddListener(TogglePreview);
            Control("BuyButton").onClick.AddListener(Buy);
        }

        public void Show(NewMenuManager owner)
        {
            controller = owner;
            gameObject.SetActive(true);
            SelectBundle(Mathf.Clamp(selected, 0, catalog.bundles.Length - 1));
        }
        public void Hide() { ClearPreview(); gameObject.SetActive(false); }
        void OnDisable() => ClearPreview();
        void ClearPreview() => preview.Clear();
        public void SelectBundle(int index)
        {
            if (catalog == null || index < 0 || index >= catalog.bundles.Length) return;
            selected = index; message = null;
            var bundle = catalog.bundles[index];
            Label("FeatureTitle").text = bundle.title.Replace(" ", "\n");
            Label("RightTitle").text = bundle.title;
            Label("Tagline").text = bundle.tagline;
            ((RectTransform)Node("BundleSelection")).anchoredPosition = ((RectTransform)Node("BundleCard" + index)).anchoredPosition;
            for (int i = 0; i < 3; i++)
            {
                bool exists = bundle.items != null && i < bundle.items.Length;
                foreach (string prefix in new[] { "InclusionRow", "InclusionArt", "InclusionDivider", "InclusionName", "InclusionType" }) Node(prefix + i).gameObject.SetActive(exists);
                if (!exists) continue;
                Label("InclusionName" + i).text = bundle.items[i].title;
                Label("InclusionType" + i).text = bundle.items[i].category;
                Picture("InclusionArt" + i).sprite = bundle.items[i].artwork;
                Picture("InclusionArt" + i).preserveAspect = true;
            }
            preview.Show(bundle.previewPrefab, bundle.additionalPreviewPrefabs);
            int count = 1 + (bundle.additionalCharacterIds == null ? 0 : bundle.additionalCharacterIds.Length);
            int moves = TakedownLoadout.Moves.Count(move => move.Pack == bundle.takedownPackId && move.Pack != null);
            Label("BundleBenefit").fontSize = 24;
            Label("BundleBenefit").text = count + (count == 1 ? " CHARACTER" : " CHARACTERS") +
                (moves > 0 ? "\n+ " + moves + " TAKEDOWNS" : "") +
                (bundle.bonusCoins > 0 ? "\n+ " + bundle.bonusCoins.ToString("N0") + " BONUS COINS" : "");
            Refresh();
        }
        void TogglePreview() => preview.Rotate();
        public void Buy()
        {
            int index = selected;
            catalog.Purchase(index, (success, result) => {
                if (this == null) return;
                if (selected == index) message = success ? null : result;
                Refresh();
            });
            Refresh();
        }
        void LateUpdate()
        {
            if (Time.unscaledTime >= nextRefresh) { nextRefresh = Time.unscaledTime + .2f; Refresh(); }
        }
        void Refresh()
        {
            if (catalog == null || catalog.bundles.Length == 0) return;
            int balance = CurrencyManager.Instance != null ? CurrencyManager.Instance.CurrentCurrency : 0;
            Label("WalletBalance").text = balance.ToString("N0");
            var bundle = catalog.bundles[selected];
            bool owned = catalog.IsOwned(selected), pending = catalog.IsPending(selected), available = catalog.CanPurchase(selected);
            string sku = "bundle:" + bundle.id;
            Label("Price").text = owned ? "OWNED" : GameShop.Price(sku);
            Label("BuyLabel").text = pending ? "PROCESSING..." : owned ? "OWNED" : GameShop.ActionLabel(sku);
            Control("BuyButton").interactable = available && !owned && !pending;
            Label("BuyLabel").color = Control("BuyButton").interactable ? new Color(.086f, .082f, .07f) : new Color(.96f, .94f, .89f);
            Label("PreviewLabel").text = preview.Actors.Count > 1 ? "ROTATE CHARACTERS" : "ROTATE CHARACTER";
            Control("PreviewButton").interactable = preview.Available;
            Label("BundleStatus").text = !string.IsNullOrEmpty(message) ? message : GameShop.Status(sku);
            for (int i = 0; i < 3; i++)
            {
                bool exists = i < catalog.bundles.Length;
                foreach (string prefix in new[] { "BundleCard", "BundleArt", "BundleName", "BundlePrice" }) Node(prefix + i).gameObject.SetActive(exists);
                if (!exists) continue;
                var entry = catalog.bundles[i];
                Label("BundleName" + i).text = entry.title;
                Picture("BundleArt" + i).sprite = entry.thumbnail;
                Picture("BundleArt" + i).preserveAspect = true;
                Label("BundlePrice" + i).text = catalog.IsOwned(i) ? "OWNED" : GameShop.Price("bundle:" + entry.id);
            }
            Node("BundleCoin0").gameObject.SetActive(catalog.bundles.Length > 0 && GameShop.Product("bundle:" + catalog.bundles[0].id)?.coinPrice >= 0 && !catalog.IsOwned(0));
        }
    }
}
