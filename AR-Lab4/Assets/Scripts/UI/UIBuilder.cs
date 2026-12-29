using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Хелперы для сборки простого UI из кода: канвас, панели со скруглёнными углами,
/// текст TMP, кнопки с фиолетово-розовым градиентом и проверка "палец над UI".
/// </summary>
public static class UIBuilder
{
    public static readonly Color PanelColor = new Color(0.10f, 0.07f, 0.15f, 0.78f);
    public static readonly Color PanelColorSolid = new Color(0.13f, 0.10f, 0.19f, 0.95f);
    public static readonly Color TextColor = new Color(0.96f, 0.94f, 1f);
    public static readonly Color MutedTextColor = new Color(0.72f, 0.68f, 0.82f);
    public static readonly Color PinkColor = new Color(1f, 0.30f, 0.64f);
    public static readonly Color PurpleColor = new Color(0.55f, 0.24f, 0.96f);
    public static readonly Vector2 ReferenceResolution = new Vector2(1080f, 1920f);

    private static Sprite roundedSprite;
    private static Sprite gradientSprite;
    private static Sprite trashSprite;
    private static Sprite glowSprite;

    /// <summary>Белый скруглённый спрайт для панелей (тянется 9-slice, цвет задаётся Image.color).</summary>
    public static Sprite RoundedSprite
    {
        get
        {
            if (roundedSprite == null)
                roundedSprite = CreateRoundedSprite(Color.white, Color.white);
            return roundedSprite;
        }
    }

    /// <summary>Готовый фиолетово-розовый градиент для кнопки "Сохранить".</summary>
    public static Sprite GradientSprite
    {
        get
        {
            if (gradientSprite == null)
                gradientSprite = CreateGradientSprite(512, 128, PurpleColor, PinkColor);
            return gradientSprite;
        }
    }

    /// <summary>Белая иконка мусорной корзины (цвет задаётся Image.color).</summary>
    public static Sprite TrashSprite
    {
        get
        {
            if (trashSprite == null)
                trashSprite = CreateTrashSprite();
            return trashSprite;
        }
    }

    /// <summary>Мягкое скруглённое свечение (для неоновой кнопки), белое с альфа-градиентом.</summary>
    public static Sprite GlowSprite
    {
        get
        {
            if (glowSprite == null)
                glowSprite = CreateGlowSprite(128);
            return glowSprite;
        }
    }

    public static Canvas CreateCanvas(string name, int sortOrder = 0)
    {
        var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortOrder;

        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = ReferenceResolution;
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        return canvas;
    }

    public static void EnsureEventSystem()
    {
        if (EventSystem.current != null) return;

        var go = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
        go.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
        go.AddComponent<StandaloneInputModule>();
#endif
    }

    public static RectTransform CreateRect(
        string name,
        Transform parent,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 pivot,
        Vector2 anchoredPosition,
        Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = anchoredPosition;
        rt.sizeDelta = size;
        return rt;
    }

    public static Image CreatePanel(
        Transform parent,
        string name,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 pivot,
        Vector2 anchoredPosition,
        Vector2 size,
        Color color)
    {
        var rt = CreateRect(name, parent, anchorMin, anchorMax, pivot, anchoredPosition, size);
        var image = rt.gameObject.AddComponent<Image>();
        image.sprite = RoundedSprite;
        image.type = Image.Type.Sliced;
        image.color = color;
        return image;
    }

    public static TextMeshProUGUI CreateText(
        Transform parent,
        string name,
        string text,
        float fontSize,
        Color color,
        TextAlignmentOptions alignment,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 pivot,
        Vector2 anchoredPosition,
        Vector2 size,
        bool bold = false,
        bool wrap = false)
    {
        var rt = CreateRect(name, parent, anchorMin, anchorMax, pivot, anchoredPosition, size);

        var label = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (TMP_Settings.defaultFontAsset != null)
            label.font = TMP_Settings.defaultFontAsset;

        label.text = text;
        label.fontSize = fontSize;
        label.color = color;
        label.alignment = alignment;
        label.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Overflow;
        label.raycastTarget = false;

        if (bold)
            label.fontStyle = FontStyles.Bold;

        return label;
    }

    public static Button CreateButton(
        Transform parent,
        string name,
        string label,
        float fontSize,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 pivot,
        Vector2 anchoredPosition,
        Vector2 size,
        Color background,
        Sprite sprite,
        UnityEngine.Events.UnityAction onClick)
    {
        var image = CreatePanel(parent, name, anchorMin, anchorMax, pivot, anchoredPosition, size, background);
        if (sprite != null)
        {
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
        }

        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;

        var colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.92f, 0.92f, 0.92f, 1f);
        colors.pressedColor = new Color(0.78f, 0.78f, 0.78f, 1f);
        colors.selectedColor = Color.white;
        colors.fadeDuration = 0.08f;
        button.colors = colors;

        if (onClick != null)
            button.onClick.AddListener(onClick);

        CreateText(
            button.transform,
            "Label",
            label,
            fontSize,
            Color.white,
            TextAlignmentOptions.Center,
            Vector2.zero,
            Vector2.one,
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            Vector2.zero,
            bold: true);

        return button;
    }

    /// <summary>Проверяет, попал ли тап в UI (кнопку/панель), чтобы не выделять карту сквозь интерфейс.</summary>
    public static bool IsPointerOverUI(Vector2 screenPosition)
    {
        if (EventSystem.current == null) return false;

        var eventData = new PointerEventData(EventSystem.current) { position = screenPosition };
        var results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(eventData, results);
        return results.Count > 0;
    }

    /// <summary>Скруглённый однотонный спрайт (тянется 9-slice, цвет задаётся Image.color).</summary>
    private static Sprite CreateRoundedSprite(Color left, Color right)
    {
        const int size = 128;
        const float radius = 34f;
        const float border = 40f;

        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            name = "RoundedGradient"
        };

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(radius - x, x - (size - 1 - radius), 0f);
                float dy = Mathf.Max(radius - y, y - (size - 1 - radius), 0f);
                float distance = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = Mathf.Clamp01(radius - distance + 0.5f);

                Color color = Color.Lerp(left, right, x / (float)(size - 1));
                color.a *= alpha;
                texture.SetPixel(x, y, color);
            }
        }

        texture.Apply();

        return Sprite.Create(
            texture,
            new Rect(0f, 0f, size, size),
            new Vector2(0.5f, 0.5f),
            100f,
            0,
            SpriteMeshType.FullRect,
            new Vector4(border, border, border, border));
    }

    /// <summary>
    /// Скруглённый спрайт с горизонтальным градиентом слева-направо.
    /// Создаётся под пропорции кнопки (без 9-slice), чтобы градиент не сжимался.
    /// </summary>
    private static Sprite CreateGradientSprite(int width, int height, Color left, Color right)
    {
        float radius = height * 0.32f;

        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            name = "RoundedGradient"
        };

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float dx = Mathf.Max(radius - x, x - (width - 1 - radius), 0f);
                float dy = Mathf.Max(radius - y, y - (height - 1 - radius), 0f);
                float distance = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = Mathf.Clamp01(radius - distance + 0.5f);

                Color color = Color.Lerp(left, right, x / (float)(width - 1));
                color.a *= alpha;
                texture.SetPixel(x, y, color);
            }
        }

        texture.Apply();

        return Sprite.Create(
            texture,
            new Rect(0f, 0f, width, height),
            new Vector2(0.5f, 0.5f),
            100f,
            0,
            SpriteMeshType.FullRect);
    }

    /// <summary>Иконка мусорной корзины (белая, с прозрачным фоном).</summary>
    private static Sprite CreateTrashSprite()
    {
        const int size = 128;

        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            name = "TrashIcon"
        };

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                // Сглаживание: 3x3 подвыборок на пиксель
                int covered = 0;
                for (int sy = 0; sy < 3; sy++)
                {
                    for (int sx = 0; sx < 3; sx++)
                    {
                        float fx = x + (sx + 0.5f) / 3f;
                        float fy = y + (sy + 0.5f) / 3f;
                        if (TrashAlpha(fx, fy)) covered++;
                    }
                }

                float alpha = covered / 9f;
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        texture.Apply();

        return Sprite.Create(
            texture,
            new Rect(0f, 0f, size, size),
            new Vector2(0.5f, 0.5f),
            100f,
            0,
            SpriteMeshType.FullRect);
    }

    private static bool TrashAlpha(float x, float y)
    {
        // Крышка
        bool lid = InRoundedRect(x, y, 20f, 84f, 108f, 99f, 6f);
        // Ручка сверху
        bool handle = InRoundedRect(x, y, 48f, 97f, 80f, 114f, 8f);

        // Корпус
        if (InRoundedRect(x, y, 30f, 20f, 98f, 78f, 12f))
        {
            // Прорези-полоски внутри корпуса
            bool slit = ((x > 46f && x < 54f) || (x > 60f && x < 68f) || (x > 74f && x < 82f)) &&
                        y > 32f && y < 68f;
            if (!slit) return true;
        }

        return lid || handle;
    }

    private static bool InRoundedRect(float x, float y, float x0, float y0, float x1, float y1, float radius)
    {
        if (x < x0 || x > x1 || y < y0 || y > y1) return false;

        float cx = Mathf.Clamp(x, x0 + radius, x1 - radius);
        float cy = Mathf.Clamp(y, y0 + radius, y1 - radius);
        float dx = x - cx;
        float dy = y - cy;
        return dx * dx + dy * dy <= radius * radius;
    }

    /// <summary>Мягкое скруглённое свечение: внутри плотное, снаружи плавно гаснет.</summary>
    private static Sprite CreateGlowSprite(int size)
    {
        const float inset = 18f;
        const float radius = 22f;
        const float falloff = 16f;

        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            name = "NeonGlow"
        };

        float x0 = inset;
        float y0 = inset;
        float x1 = size - inset;
        float y1 = size - inset;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float fx = x + 0.5f;
                float fy = y + 0.5f;

                // SDF скруглённого прямоугольника
                float cx = Mathf.Clamp(fx, x0 + radius, x1 - radius);
                float cy = Mathf.Clamp(fy, y0 + radius, y1 - radius);
                float ddx = fx - cx;
                float ddy = fy - cy;
                float dist = Mathf.Sqrt(ddx * ddx + ddy * ddy) - radius;

                float alpha = Mathf.Clamp01(1f - dist / falloff);
                alpha = alpha * alpha * (3f - 2f * alpha); // smoothstep

                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        texture.Apply();

        return Sprite.Create(
            texture,
            new Rect(0f, 0f, size, size),
            new Vector2(0.5f, 0.5f),
            100f,
            0,
            SpriteMeshType.FullRect);
    }
}
