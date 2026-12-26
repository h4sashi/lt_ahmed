using UnityEngine;
using UnityEngine.UI;

// Layout coordinates follow the supplied 1678 x 937 Outpost reference.
public static class MenuResponsiveLayout
{
    const float ReferenceHeight = 937f;
    static readonly float[] CardWidths = { 694f, 321f, 281f, 281f };
    static void Scale(RectTransform rect, float value)
    {
        var feedback = rect.GetComponent<TacticalMenuFeedback>();
        if (feedback != null) feedback.SetLayoutScale(value);
        else rect.localScale = Vector3.one * value;
    }
    public static void CoverBackground(RawImage image, Vector2 viewport)
    {
        if (image == null || image.texture == null || viewport.y <= 0f) return;
        float imageAspect = (float)image.texture.width / image.texture.height;
        float viewAspect = viewport.x / viewport.y;
        Vector2 size = viewAspect > imageAspect ? new Vector2(1f, imageAspect / viewAspect) : new Vector2(viewAspect / imageAspect, 1f);
        image.uvRect = new Rect((Vector2.one - size) * .5f, size);
    }
    public static void Apply(NewMenuManager menu, RectTransform safe, ScrollRect scroll, RectTransform content,
        RectTransform left, RectTransform bottom, RectTransform featured, RectTransform header,
        RectTransform settings, RectTransform status, RectTransform back, RectTransform dialog,
        ref Vector2 previousSize, ref Rect previousSafe)
    {
        RectTransform canvas = (RectTransform)menu.transform;
        previousSize = canvas.rect.size; previousSafe = Screen.safeArea;
        float sw = Mathf.Max(1, Screen.width), sh = Mathf.Max(1, Screen.height);
        Rect area = Screen.safeArea;
        if (area.width <= 0f || area.height <= 0f) area = new Rect(0f, 0f, sw, sh);
        safe.anchorMin = new Vector2(area.xMin / sw, area.yMin / sh);
        safe.anchorMax = new Vector2(area.xMax / sw, area.yMax / sh);
        safe.offsetMin = safe.offsetMax = Vector2.zero;
        float canvasWidth = canvas.rect.width * area.width / sw;
        float canvasHeight = canvas.rect.height * area.height / sh;
        float unit = Mathf.Max(.01f, canvasHeight / ReferenceHeight);
        float w = canvasWidth / unit;
        bool tall = w / ReferenceHeight < 1.15f;
        float margin = tall ? 32f : 40f;
        float headerHeight = tall ? 160f : 115f;
        var viewport = scroll.viewport;
        NewMenuManager.Stretch(viewport);
        viewport.offsetMin = Vector2.zero;
        viewport.offsetMax = new Vector2(0f, -headerHeight * unit);
        float viewHeight = ReferenceHeight - headerHeight;
        float available = w - (tall ? margin * 2f : 66f);
        scroll.vertical = tall;
        scroll.inertia = tall;
        float navScale = Mathf.Min(1f, (w - margin * 2f) / 620f);
        float cardScale = Mathf.Min(1f, available / (tall ? 694f : 1612f));
        float bottomHeight = tall ? 4f * (115f * cardScale + 20f) : 115f * cardScale;
        if (!tall) navScale = Mathf.Min(navScale, (viewHeight - 38f - bottomHeight - 39f) / 630f);
        navScale = Mathf.Max(.25f, navScale);
        float featuredScale = tall ? Mathf.Min(1.15f, available / 405f) : Mathf.Min(1f, (viewHeight - bottomHeight - 110f) / 346f);
        float contentHeight = tall ? 630f * navScale + 50f + 346f * featuredScale + 50f + bottomHeight + 38f : viewHeight;
        content.anchorMin = new Vector2(0f, 1f); content.anchorMax = Vector2.one;
        content.pivot = new Vector2(.5f, 1f); content.sizeDelta = new Vector2(0f, contentHeight * unit);
        content.anchoredPosition = Vector2.zero;
        NewMenuManager.Place(left, new Vector2(tall ? .5f : 0f, 1f), new Vector2(tall ? .5f : 0f, 1f),
            new Vector2(tall ? 0f : 60f * unit, -9f * unit), new Vector2(620f, 630f));
        Scale(left, navScale * unit);
        string[] navNames = { "topLogo", "NewGameButton", "ContinueButton", "missionButton", "characterButton", "shopButton" };
        float[] top = { 0f, 205f, 305f, 385f, 465f, 551f };
        for (int i = 0; i < navNames.Length; i++)
        {
            var item = left.Find(navNames[i]) as RectTransform;
            NewMenuManager.Place(item, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(i == 0 ? 5f : 0f, -top[i]),
                new Vector2(i == 0 ? 568f : i == 1 ? 620f : 500f, i == 0 ? 193f : i == 1 ? 97f : 75f));
        }
        NewMenuManager.Place(featured, new Vector2(tall ? .5f : 1f, 1f), new Vector2(tall ? .5f : 1f, 1f),
            new Vector2(tall ? 0f : -43f * unit, -(tall ? 630f * navScale + 50f : 181f) * unit), new Vector2(405f, 346f));
        Scale(featured, featuredScale * unit);
        if (featured.childCount > 0) NewMenuManager.Stretch((RectTransform)featured.GetChild(0));
        NewMenuManager.Place(bottom, tall ? new Vector2(.5f, 1f) : Vector2.zero,
            tall ? new Vector2(.5f, 1f) : Vector2.zero,
            tall ? new Vector2(0f, -(630f * navScale + 100f + 346f * featuredScale) * unit) : new Vector2(margin * unit, 38f * unit),
            new Vector2(available * unit, bottomHeight * unit));
        float x = 0f;
        float gap = tall ? 20f : Mathf.Max(10f * cardScale, (available - 1577f * cardScale) / 3f);
        for (int i = 0; i < bottom.childCount && i < CardWidths.Length; i++)
        {
            var card = (RectTransform)bottom.GetChild(i);
            NewMenuManager.Place(card, tall ? new Vector2(.5f, 1f) : new Vector2(0f, .5f),
                tall ? new Vector2(.5f, 1f) : new Vector2(0f, .5f),
                tall ? new Vector2(0f, -i * (115f * cardScale + gap) * unit) : new Vector2(x * unit, 0f),
                new Vector2(CardWidths[i], 115f));
            Scale(card, cardScale * unit);
            x += CardWidths[i] * cardScale + gap;
        }
        NewMenuManager.Place(header, Vector2.up, Vector2.up, Vector2.zero, new Vector2(canvasWidth, headerHeight * unit));
        var profile = header.Find("UsernameContainer") as RectTransform;
        float profileScale = Mathf.Min(1f, available / 365f);
        NewMenuManager.Place(profile, Vector2.up, Vector2.up, new Vector2((tall ? margin : 43f) * unit, -(tall ? 20f : 28f) * unit), new Vector2(365f, 74f));
        Scale(profile, profileScale * unit);
        var profileAnimator = profile.GetComponent<Animator>();
        if (profileAnimator != null) profileAnimator.enabled = false;
        string[] utilities = { "LoginButton", "NetworkButton", "shopButton_1", "CurrencyContainer" };
        float headerScale = Mathf.Min(1f, available / 374f);
        float right = tall ? margin : 40f;
        for (int i = 0; i < utilities.Length; i++)
        {
            var item = header.Find(utilities[i]) as RectTransform;
            float width = i == 3 ? 141f : 56f;
            NewMenuManager.Place(item, Vector2.one, Vector2.one, new Vector2(-right * unit, -(tall ? 100f : 30f) * unit), new Vector2(width, 56f));
            Scale(item, headerScale * unit);
            right += (width + 22f) * headerScale;
        }
        NewMenuManager.Place(status, Vector2.zero, Vector2.zero, new Vector2(40f, 8f) * unit, new Vector2(Mathf.Min(700f, canvasWidth - 80f), 28f));
        NewMenuManager.Place(back, Vector2.up, Vector2.up, new Vector2(40f, -26f) * unit, new Vector2(300f, 76f));
        NewMenuManager.Place(settings, Vector2.one * .5f, Vector2.one * .5f, new Vector2(0f, -40f), new Vector2(1200f, 666.1049f));
        Scale(settings, Mathf.Min(1f, (canvasWidth - 80f) / 1200f));
        if (dialog != null) Scale(dialog, Mathf.Min(1f, (canvasWidth - 80f) / 900f));
    }
}
