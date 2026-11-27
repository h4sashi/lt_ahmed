using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SixPathStudios.TakedownsUI
{
    public sealed class TakedownShopView : MonoBehaviour
    {
        public TakedownShopCatalog catalog;
        public TakedownShopPreview preview;
        public RectTransform design;
        public Sprite selectedTab, inactiveTab, playIcon, pauseIcon;
        public Button backButton;
        public Slider progress;
        NewMenuManager controller;
        int packIndex = 1, moveIndex;
        bool weaponsPage, bundlesNotice;
        float nextRefresh;
        string message;
        Transform Node(string name) => design.Find(name);
        TMP_Text Label(string name) => Node(name).GetComponent<TMP_Text>();
        Image Picture(string name) => Node(name).GetComponent<Image>();
        Button Control(string name) => Node(name).GetComponent<Button>();

        void Awake()
        {
            backButton.onClick.AddListener(() => controller.BackToOperations());
            Control("TabWEAPONS").onClick.AddListener(() => controller.OnAction("ShopWeapons"));
            Control("TabTAKEDOWNS").onClick.AddListener(() => controller.OnAction("Shop"));
            Control("TabBUNDLES").onClick.AddListener(() => {
                if (!weaponsPage) { message = "BUNDLES ARE NOT AVAILABLE YET"; Refresh(); }
                else controller.OnAction("ShopBundles");
            });
            for (int i = 0; i < 3; i++)
            {
                int index = i;
                Control("PackCard" + i).onClick.AddListener(() => SelectPack(index));
                Control("MoveRow" + i).onClick.AddListener(() => SelectMove(index));
            }
            Control("CarouselPrevious").onClick.AddListener(() => SelectPack((packIndex + 2) % 3));
            Control("CarouselNext").onClick.AddListener(() => SelectPack((packIndex + 1) % 3));
            Control("BuyButton").onClick.AddListener(Buy);
            Control("PreviewButton").onClick.AddListener(() => SelectMove(moveIndex));
            Control("PlaybackPlay").onClick.AddListener(() => preview.Toggle());
            Control("Replay").onClick.AddListener(() => preview.Replay());
            progress.onValueChanged.AddListener(value => preview.Seek(value));
        }

        public void Show(NewMenuManager owner, bool showWeapons = false)
        {
            controller = owner; weaponsPage = showWeapons;
            gameObject.SetActive(true);
            foreach (Transform child in design)
                child.gameObject.SetActive(!showWeapons || IsHeader(child.name));
            transform.Find("Input Blocker").gameObject.SetActive(!showWeapons);
            transform.Find("Backdrop").gameObject.SetActive(!showWeapons);
            Picture("TabWEAPONS").sprite = showWeapons ? selectedTab : inactiveTab;
            Picture("TabTAKEDOWNS").sprite = showWeapons ? inactiveTab : selectedTab;
            Label("LabelWEAPONS").color = showWeapons ? new Color(.086f,.082f,.07f) : new Color(.96f,.94f,.89f);
            Label("LabelTAKEDOWNS").color = showWeapons ? new Color(.96f,.94f,.89f) : new Color(.086f,.082f,.07f);
            if (!showWeapons)
            {
                SelectPack(packIndex);
                if (bundlesNotice) { message = "BUNDLES ARE NOT AVAILABLE YET"; bundlesNotice = false; }
            }
            Refresh();
        }
        static bool IsHeader(string name) => name.StartsWith("Tab") || name.StartsWith("Label") ||
            name.StartsWith("Wallet") || name.StartsWith("Shop") || name.StartsWith("MainMenu") || name == "BackIcon";
        public void ShowBundlesNotice() { bundlesNotice = true; message = "BUNDLES ARE NOT AVAILABLE YET"; Refresh(); }
        public void Hide() { preview.Clear(); gameObject.SetActive(false); }
        public void SelectPack(int index)
        {
            if (catalog == null || index < 0 || index >= catalog.packs.Length) return;
            packIndex = index; moveIndex = 0; message = null;
            var pack = catalog.packs[index];
            Label("FeatureTitle").text = pack.title.Replace(" ", "\n");
            Label("RightTitle").text = pack.title;
            Label("Includes").text = pack.moves.Length + " TAKEDOWNS INCLUDED";
            var selection = (RectTransform)Node("PackSelection");
            selection.anchoredPosition = ((RectTransform)Node("PackCard" + index)).anchoredPosition;
            for (int i = 0; i < 3; i++)
            {
                bool available = i < pack.moves.Length;
                foreach (string prefix in new[] { "MoveRow", "MoveThumb", "MoveLabel" }) Node(prefix + i).gameObject.SetActive(available);
                if (!available) continue;
                Label("MoveLabel" + i).text = pack.moves[i].title;
                Picture("MoveThumb" + i).sprite = pack.moves[i].thumbnail;
            }
            SelectMove(0); Refresh();
        }
        public void SelectMove(int index)
        {
            var moves = catalog.packs[packIndex].moves;
            if (index < 0 || index >= moves.Length) return;
            moveIndex = index;
            ((RectTransform)Node("SelectedMoveStripe")).anchoredPosition = ((RectTransform)Node("MoveRow" + index)).anchoredPosition;
            Label("PlaybackName").text = moves[index].title;
            preview.Show(moves[index]);
        }
        public void Buy()
        {
            int index = packIndex;
            catalog.Purchase(index, (success, result) => {
                if (this == null) return;
                if (index == packIndex) message = success ? null : result;
                Refresh();
            });
            Refresh();
        }
        void Update()
        {
            if (Time.unscaledTime >= nextRefresh) { nextRefresh = Time.unscaledTime + .2f; Refresh(); }
            if (!weaponsPage)
            {
                progress.SetValueWithoutNotify(preview.Progress);
                Picture("PlaybackPlay").sprite = preview.Playing ? pauseIcon : playIcon;
            }
        }
        void Refresh()
        {
            if (catalog == null) return;
            int balance = CurrencyManager.Instance != null ? CurrencyManager.Instance.CurrentCurrency : 0;
            Label("WalletBalance").text = balance.ToString("N0");
            if (weaponsPage) return;
            var pack = catalog.packs[packIndex];
            bool owned = catalog.IsOwned(packIndex), pending = catalog.IsPending(packIndex);
            Label("Price").text = owned ? "OWNED" : pack.coinPrice < 0 ? "UNAVAILABLE" : pack.coinPrice.ToString("N0") + " COINS";
            Label("BuyLabel").text = pending ? "PROCESSING..." : owned ? "OWNED" : pack.coinPrice < 0 ? "UNAVAILABLE" : balance < pack.coinPrice ? "NOT ENOUGH COINS" : "BUY PACK";
            Label("BuyLabel").color = owned || pending || pack.coinPrice < 0 || balance < pack.coinPrice ? new Color(.96f, .94f, .89f) : new Color(.086f, .082f, .07f);
            Control("BuyButton").interactable = !owned && !pending && pack.coinPrice >= 0 && CurrencyManager.Instance != null && balance >= pack.coinPrice;
            Label("PreviewHelp").text = !string.IsNullOrEmpty(message) ? message : "Select a takedown to preview.";
            Control("PreviewButton").interactable = preview.Available;
            for (int i = 0; i < catalog.packs.Length; i++)
                Label("PackPrice" + i).text = catalog.IsOwned(i) ? "OWNED" : catalog.packs[i].coinPrice < 0 ? "UNAVAILABLE" : catalog.packs[i].coinPrice.ToString("N0");
        }
    }
}
