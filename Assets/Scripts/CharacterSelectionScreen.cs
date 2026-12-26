using System.Collections.Generic;
using SleepySailor.ColdStateUI;
using SleepySailor.Economy;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>The roster. A scrolling list of names, the live operative in the light, and one button.
/// Names, roles and order come from the shared catalog; choosing an operative only changes their look.</summary>
public class CharacterSelectionScreen : MonoBehaviour
{
    const float RowStep = 92, RowHeight = 88;
    static readonly Vector3 Eye = new Vector3(0, 1.3f, 6.3f), Target = new Vector3(0, .94f, 0);
    CharacterSelector selector;
    NewMenuManager manager;
    ColdLane lane;
    RectTransform frame;
    ScrollRect roster;
    Button back, select;
    TMP_Text role, title, notice;
    RectTransform bar;
    PlayableCharacterCatalog catalog;
    readonly List<(Button button, ColdShape plate, TMP_Text label)> rows = new List<(Button, ColdShape, TMP_Text)>();

    public int VisibleCount => rows.Count;
    public Button BackControl => back;
    public Button SelectControl => select;
    public ScrollRect Roster => roster;
    public Button RowControl(int index) => rows[index].button;

    public void Show(CharacterSelector source, NewMenuManager owner, int preview = -1)
    {
        if (selector != null) selector.Changed -= Refresh;
        selector = source; manager = owner; gameObject.SetActive(true); Build();
        lane.ReducedMotion = owner.ReducedMotion; selector.PresentationOwnsInput = true; selector.Changed += Refresh;
        // The old menu bodies stay hidden: the lane shows its own copy.
        if (selector.characterParent != null) selector.characterParent.SetActive(false);
        notice.text = ""; selector.PreviewCharacter(preview >= 0 ? preview : selector.SavedIndex);
        var stage = lane.Open(); stage.SetShot(Eye, Target, 22, ColdTheme.Reference.x * .5f); stage.SetTitle("", "");
        Refresh(); ColdList.Reveal(roster, selector.CurrentIndex * RowStep, RowHeight);
    }
    public void Hide()
    {
        if (selector != null) { selector.Changed -= Refresh; selector.PresentationOwnsInput = false; }
        if (lane != null) lane.Clear(); gameObject.SetActive(false);
    }
    void OnDestroy() { if (selector != null) selector.Changed -= Refresh; }

    void Build()
    {
        if (frame != null) return;
        catalog = Resources.Load<PlayableCharacterCatalog>(PlayableCharacterCatalog.ResourcePath);
        lane = ColdLane.Build(transform); lane.output.gameObject.AddComponent<DeploymentPreviewGesture>().Initialize(lane.Rotate);
        frame = ColdUI.Frame(transform, false);
        back = ColdUI.Icon(frame, "Back", ColdUI.Kit?.back, 40, 32, () => manager.OnAction("Back"));
        ColdUI.Text(frame, "Heading", "CHARACTER", 136, 45, 500, 62, 52, 800, ColdTheme.Text, true);
        // Runs to the bottom of the screen, so a half-shown name says there is more below.
        var list = ColdList.Build(frame, "Roster", 76, 146, 330, 634, out roster);
        for (int i = 0; i < selector.characters.Length; i++)
        {
            int index = i;
            var plate = ColdUI.Shape(ColdUI.Rect(list, "Operative " + i, 0, i * RowStep, 330, RowHeight), ColdShape.Kind.Slant, 24, Color.clear);
            var label = ColdUI.Text(plate.transform, "Label", Name(i).ToUpperInvariant(), 40, 21, 260, 46, 38, 700, ColdTheme.Muted, true);
            rows.Add((ColdUI.Control(plate, () => Preview(index)), plate, label));
        }
        ColdList.Fit(roster, rows.Count * RowStep + 40);
        role = ColdUI.Text(frame, "Role", "", 1236, 237, 388, 38, 32, 500, ColdTheme.Muted);
        title = ColdUI.Text(frame, "Name", "", 1236, 271, 388, 110, 92, 800, ColdTheme.Text, true);
        bar = ColdUI.Bar(frame, 1238, 386, 135, ColdTheme.Yellow).rectTransform;
        select = ColdUI.Button(frame, "Select Operative", 1236, 616, 380, 108, 44, true, Confirm);
        notice = ColdUI.Text(frame, "Notice", "", 924, 732, 692, 34, 26, 500, ColdTheme.Muted, false, TextAlignmentOptions.MidlineRight);
    }
    string Name(int index) => ColdUI.Title(selector.characters[index].name.Replace("LT. ", ""));

    public void Preview(int index)
    {
        if (selector == null || manager.IsTransitioning || index < 0 || index >= rows.Count) return;
        notice.text = ""; selector.PreviewCharacter(index); ColdList.Reveal(roster, index * RowStep, RowHeight);
    }

    void Refresh()
    {
        if (selector == null || frame == null || selector.characters.Length == 0) return;
        int index = selector.CurrentIndex; var character = selector.characters[index]; string sku = "character:" + character.id;
        for (int i = 0; i < rows.Count; i++) ColdTheme.PaintTab(rows[i].plate, rows[i].label, i == index);
        role.text = ColdUI.Sentence(character.alias); title.text = Name(index).ToUpperInvariant();
        bool owned = selector.IsPurchased(index), chosen = owned && selector.SavedIndex == index;
        ColdUI.Main(select, chosen ? "SELECTED" : owned ? "SELECT" : GameShop.ActionLabel(sku), !chosen && (owned || GameShop.CanPurchase(sku)));
        if (!owned && notice.text.Length == 0) notice.text = GameShop.Note(sku); else if (owned) notice.text = "";
        var entry = catalog != null ? System.Array.Find(catalog.characters, item => item.id == character.id) : null;
        var gear = Resources.Load<DeploymentCatalog>(DeploymentCatalog.ResourcePath);
        lane.ShowOperatives(gear != null ? gear.idle : null, entry?.model != null ? entry.model : character.character);
    }

    void Confirm()
    {
        if (manager.IsTransitioning) return;
        int index = selector.CurrentIndex;
        if (selector.IsPurchased(index)) { selector.SaveSelectedCharacter(); Refresh(); return; }
        notice.text = "Checking your purchase";
        selector.PurchaseCurrent((success, message) =>
        {
            if (this == null || selector == null) return;
            if (success && selector.CurrentIndex == index) selector.SaveSelectedCharacter();
            Refresh(); if (!success) notice.text = message;
        });
    }

    void Update()
    {
        if (selector == null || manager.IsTransitioning || manager.CurrentPage != "Character") return;
        int step = Input.GetKeyDown(KeyCode.DownArrow) ? 1 : Input.GetKeyDown(KeyCode.UpArrow) ? -1 : 0;
        if (step != 0) Preview((selector.CurrentIndex + step + rows.Count) % rows.Count);
    }
}
