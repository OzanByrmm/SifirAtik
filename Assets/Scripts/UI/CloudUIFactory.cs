using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public struct CloudButtonRef
{
    public Button button;
    public Image image;
    public Text label;

    public void SetText(string text)
    {
        if (label != null && label.text != text)
            label.text = text;
    }

    public void SetColor(Color color)
    {
        if (image != null && image.color != color)
            image.color = color;
    }

    public void SetInteractable(bool interactable)
    {
        if (button != null && button.interactable != interactable)
            button.interactable = interactable;
    }
}

public static class CloudUIFactory
{
    private static Font cachedFont;
    private static Sprite cachedRoundedSprite;
    private static Sprite cachedCircleSprite;

    public static Sprite GetRoundedSprite()
    {
        if (cachedRoundedSprite != null) return cachedRoundedSprite;

        const int size = 32;
        const float radius = 7f;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;

        Color[] pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float px = x + 0.5f;
                float py = y + 0.5f;
                float cx = Mathf.Clamp(px, radius, size - radius);
                float cy = Mathf.Clamp(py, radius, size - radius);
                float dist = Vector2.Distance(new Vector2(px, py), new Vector2(cx, cy));
                float alpha = Mathf.Clamp01(radius - dist + 0.5f);
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
        }
        tex.SetPixels(pixels);
        tex.Apply();

        cachedRoundedSprite = Sprite.Create(
            tex,
            new Rect(0f, 0f, size, size),
            new Vector2(0.5f, 0.5f),
            100f,
            0,
            SpriteMeshType.FullRect,
            new Vector4(8f, 8f, 8f, 8f));
        return cachedRoundedSprite;
    }

    public static Sprite GetCircleSprite()
    {
        if (cachedCircleSprite != null) return cachedCircleSprite;

        const int size = 16;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;

        Color[] pixels = new Color[size * size];
        float center = size * 0.5f;
        float radius = size * 0.5f - 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(center, center));
                float alpha = Mathf.Clamp01(radius - dist + 0.5f);
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
        }
        tex.SetPixels(pixels);
        tex.Apply();

        cachedCircleSprite = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        return cachedCircleSprite;
    }

    public static Font DefaultFont
    {
        get
        {
            if (cachedFont == null)
            {
                cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
            return cachedFont;
        }
    }

    public static void EnsureEventSystem()
    {
        if (Object.FindAnyObjectByType<EventSystem>() != null)
            return;

        GameObject esObj = new GameObject("EventSystem");
        esObj.AddComponent<EventSystem>();
        esObj.AddComponent<StandaloneInputModule>();
    }

    public static Canvas CreateRootCanvas(string name, int sortOrder = 10)
    {
        GameObject canvasObj = new GameObject(name);
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortOrder;

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        canvasObj.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    public static RectTransform CreatePanel(
        Transform parent,
        string name,
        Color bgColor,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 pivot,
        Vector2 anchoredPos,
        Vector2 sizeDelta,
        bool withBorder = true)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(parent, false);

        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = sizeDelta;

        Image img = obj.GetComponent<Image>();
        img.sprite = GetRoundedSprite();
        img.type = Image.Type.Sliced;
        img.color = bgColor;

        if (withBorder)
        {
            Outline outline = obj.AddComponent<Outline>();
            outline.effectColor = BinPlacementManager.CloudBorder;
            outline.effectDistance = new Vector2(1.2f, -1.2f);

            Shadow shadow = obj.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.06f, 0.09f, 0.14f, 0.14f);
            shadow.effectDistance = new Vector2(0f, -3f);
        }

        return rt;
    }

    public static RectTransform CreateHeaderStrip(Transform parent, string title, Color bgColor, Color textColor, float height = 32f)
    {
        GameObject obj = new GameObject("HeaderStrip", typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(parent, false);

        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(0f, height);

        Image img = obj.GetComponent<Image>();
        img.sprite = GetRoundedSprite();
        img.type = Image.Type.Sliced;
        img.color = bgColor;
        img.raycastTarget = false;

        Text txt = CreateText(obj.transform, "HeaderTitle", title, 13, TextAnchor.MiddleCenter, textColor, FontStyle.Bold);
        SetRect(txt.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-16f, -2f));
        return rt;
    }

    public static Text CreateText(
        Transform parent,
        string name,
        string content,
        int fontSize,
        TextAnchor alignment,
        Color color,
        FontStyle style = FontStyle.Normal)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Text));
        obj.transform.SetParent(parent, false);

        Text txt = obj.GetComponent<Text>();
        txt.font = DefaultFont;
        txt.text = content;
        txt.fontSize = fontSize;
        txt.alignment = alignment;
        txt.color = color;
        txt.fontStyle = style;
        txt.horizontalOverflow = HorizontalWrapMode.Wrap;
        txt.verticalOverflow = VerticalWrapMode.Overflow;
        txt.raycastTarget = false;
        return txt;
    }

    public static void SetRect(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 sizeDelta)
    {
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = sizeDelta;
    }

    public static CloudButtonRef CreateButton(
        Transform parent,
        string name,
        string label,
        Color bgColor,
        int fontSize,
        Vector2 anchoredPos,
        Vector2 sizeDelta,
        UnityAction onClick,
        Vector2? anchor = null,
        Vector2? pivot = null)
    {
        Vector2 a = anchor ?? new Vector2(0f, 0.5f);
        Vector2 p = pivot ?? new Vector2(0f, 0.5f);

        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        obj.transform.SetParent(parent, false);

        RectTransform rt = obj.GetComponent<RectTransform>();
        SetRect(rt, a, a, p, anchoredPos, sizeDelta);

        Image img = obj.GetComponent<Image>();
        img.sprite = GetRoundedSprite();
        img.type = Image.Type.Sliced;
        img.color = bgColor;

        Outline outline = obj.AddComponent<Outline>();
        outline.effectColor = BinPlacementManager.CloudBorder;
        outline.effectDistance = new Vector2(1f, -1f);

        Button btn = obj.GetComponent<Button>();
        btn.targetGraphic = img;
        ColorBlock cb = btn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(0.95f, 0.96f, 0.99f, 1f);
        cb.pressedColor = new Color(0.86f, 0.89f, 0.94f, 1f);
        cb.disabledColor = new Color(0.90f, 0.90f, 0.90f, 0.8f);
        btn.colors = cb;

        if (onClick != null)
            btn.onClick.AddListener(onClick);

        Text txt = CreateText(obj.transform, "Label", label, fontSize, TextAnchor.MiddleCenter, BinPlacementManager.DarkSlateText, FontStyle.Bold);
        RectTransform trt = txt.rectTransform;
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = new Vector2(4f, 2f);
        trt.offsetMax = new Vector2(-4f, -2f);

        return new CloudButtonRef
        {
            button = btn,
            image = img,
            label = txt
        };
    }

    public static Image CreateDot(Transform parent, string name, Vector2 anchoredPos, float diameter, Color color)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(parent, false);

        RectTransform rt = obj.GetComponent<RectTransform>();
        SetRect(rt, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), anchoredPos, new Vector2(diameter, diameter));

        Image img = obj.GetComponent<Image>();
        img.sprite = GetCircleSprite();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }
}
