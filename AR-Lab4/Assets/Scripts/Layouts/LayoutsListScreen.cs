using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Сцена "Мои расклады": список сохранённых раскладов из JSON.
/// Каждая строка — номер расклада, перечисление карт и кнопка удаления.
/// </summary>
public class LayoutsListScreen : MonoBehaviour
{
    [Tooltip("Сцена, в которую возвращает кнопка 'Назад'")]
    [SerializeField] private string arSceneName = "SampleScene";

    // Отступ сверху под статус-бар/камеру телефона
    private const float TopInset = 170f;

    // Ширина для замера переноса текста (с запасом, чтобы высота строки не оказалась мала)
    private const float MeasureWidth = 700f;

    private const float DeleteButtonSize = 96f;

    private RectTransform content;
    private TextMeshProUGUI emptyText;

    private void Start()
    {
        EnsureCamera();
        UIBuilder.EnsureEventSystem();

        BuildUI();
        Refresh();
    }

    private void OnEnable()
    {
        if (content != null)
            Refresh();
    }

    private void EnsureCamera()
    {
        if (Camera.main != null) return;

        var go = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        go.tag = "MainCamera";

        var camera = go.GetComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.07f, 0.05f, 0.11f);
        camera.orthographic = true;
        camera.orthographicSize = 5f;
        camera.transform.position = new Vector3(0f, 0f, -10f);
    }

    private void BuildUI()
    {
        Canvas canvas = UIBuilder.CreateCanvas("LayoutsCanvas");

        // ── Заголовок (ниже, чтобы не лезть под камеру телефона) ───────
        UIBuilder.CreateText(
            canvas.transform,
            "Header",
            "Мои расклады",
            56f,
            UIBuilder.TextColor,
            TextAlignmentOptions.Center,
            new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f),
            new Vector2(0f, -TopInset - 4f),
            new Vector2(600f, 80f),
            bold: true);

        // ── Назад ──────────────────────────────────────────────────────
        UIBuilder.CreateButton(
            canvas.transform,
            "BackButton",
            "Назад",
            34f,
            new Vector2(0f, 1f),
            new Vector2(0f, 1f),
            new Vector2(0f, 1f),
            new Vector2(28f, -TopInset),
            new Vector2(190f, 88f),
            new Color(0.16f, 0.12f, 0.24f, 0.9f),
            UIBuilder.RoundedSprite,
            GoBack);

        // ── Скролл-список ──────────────────────────────────────────────
        RectTransform viewport = UIBuilder.CreateRect(
            "Viewport",
            canvas.transform,
            new Vector2(0.06f, 0.06f),
            new Vector2(0.94f, 0.84f),
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            Vector2.zero);

        var viewportImage = viewport.gameObject.AddComponent<Image>();
        viewportImage.color = new Color(0f, 0f, 0f, 0f);
        viewport.gameObject.AddComponent<RectMask2D>();

        content = UIBuilder.CreateRect(
            "Content",
            viewport,
            new Vector2(0f, 1f),
            new Vector2(1f, 1f),
            new Vector2(0.5f, 1f),
            Vector2.zero,
            Vector2.zero);

        var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(0, 0, 0, 0);
        layout.spacing = 24f;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var scroll = viewport.gameObject.AddComponent<ScrollRect>();
        scroll.content = content;
        scroll.viewport = viewport;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Elastic;
        scroll.scrollSensitivity = 40f;

        emptyText = UIBuilder.CreateText(
            canvas.transform,
            "Empty",
            "Пока нет раскладов.\nНажмите на карты в AR-режиме и сохраните расклад.",
            38f,
            UIBuilder.MutedTextColor,
            TextAlignmentOptions.Center,
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            new Vector2(900f, 220f),
            wrap: true);

        emptyText.gameObject.SetActive(false);
    }

    private void Refresh()
    {
        if (content == null) return;

        for (int i = content.childCount - 1; i >= 0; i--)
        {
            Transform child = content.GetChild(i);
            child.SetParent(null, false);
            Destroy(child.gameObject);
        }

        LayoutBook book = LayoutStorage.Load();
        bool hasLayouts = book.layouts.Count > 0;

        emptyText.gameObject.SetActive(!hasLayouts);
        if (emptyText.gameObject.activeSelf)
            emptyText.transform.SetAsLastSibling();

        for (int i = 0; i < book.layouts.Count; i++)
            CreateRow(book.layouts[i], i, i + 1);
    }

    private void CreateRow(CardLayout layout, int index, int number)
    {
        var row = UIBuilder.CreatePanel(
            content,
            $"Layout{number}",
            new Vector2(0f, 1f),
            new Vector2(1f, 1f),
            new Vector2(0.5f, 1f),
            Vector2.zero,
            new Vector2(0f, 160f),
            UIBuilder.PanelColorSolid);

        // Строка: слева тексты, справа кнопка удаления
        var rowLayout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        rowLayout.padding = new RectOffset(32, 24, 24, 24);
        rowLayout.spacing = 16f;
        rowLayout.childAlignment = TextAnchor.MiddleLeft;
        rowLayout.childControlWidth = true;
        rowLayout.childControlHeight = true;
        rowLayout.childForceExpandWidth = false;
        rowLayout.childForceExpandHeight = false;

        var rowFitter = row.gameObject.AddComponent<ContentSizeFitter>();
        rowFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // ── Текстовая колонка ─────────────────────────────────────────
        RectTransform info = UIBuilder.CreateRect(
            "Info",
            row.transform,
            new Vector2(0f, 1f),
            new Vector2(0f, 1f),
            new Vector2(0f, 1f),
            Vector2.zero,
            new Vector2(MeasureWidth, 120f));

        var infoLayout = info.gameObject.AddComponent<VerticalLayoutGroup>();
        infoLayout.padding = new RectOffset(0, 0, 0, 0);
        infoLayout.spacing = 8f;
        infoLayout.childAlignment = TextAnchor.UpperLeft;
        infoLayout.childControlWidth = true;
        infoLayout.childControlHeight = true;
        infoLayout.childForceExpandWidth = true;
        infoLayout.childForceExpandHeight = false;

        var infoElement = info.gameObject.AddComponent<LayoutElement>();
        infoElement.flexibleWidth = 1f;
        infoElement.flexibleHeight = 0f;

        string cards = layout.cards.Count > 0 ? string.Join(", ", layout.cards) : "—";

        var title = UIBuilder.CreateText(
            info,
            "Title",
            $"Расклад {number}",
            44f,
            UIBuilder.TextColor,
            TextAlignmentOptions.Left,
            new Vector2(0f, 1f),
            new Vector2(1f, 1f),
            new Vector2(0.5f, 1f),
            Vector2.zero,
            new Vector2(MeasureWidth, 48f),
            bold: true,
            wrap: false);

        AddPreferredHeight(title, 48f);

        var cardsLabel = UIBuilder.CreateText(
            info,
            "Cards",
            cards,
            34f,
            UIBuilder.MutedTextColor,
            TextAlignmentOptions.TopLeft,
            new Vector2(0f, 1f),
            new Vector2(1f, 1f),
            new Vector2(0.5f, 1f),
            Vector2.zero,
            new Vector2(MeasureWidth, 44f),
            wrap: true);

        AddPreferredHeight(cardsLabel, 44f);

        var date = UIBuilder.CreateText(
            info,
            "Date",
            string.IsNullOrEmpty(layout.savedAt) ? " " : layout.savedAt,
            26f,
            new Color(0.60f, 0.56f, 0.72f),
            TextAlignmentOptions.Left,
            new Vector2(0f, 1f),
            new Vector2(1f, 1f),
            new Vector2(0.5f, 1f),
            Vector2.zero,
            new Vector2(MeasureWidth, 30f),
            wrap: false);

        AddPreferredHeight(date, 30f);

        // ── Кнопка удаления ───────────────────────────────────────────
        CreateDeleteButton(row.transform, index);
    }

    private void CreateDeleteButton(Transform parent, int layoutIndex)
    {
        RectTransform root = UIBuilder.CreateRect(
            "DeleteButton",
            parent,
            new Vector2(0f, 1f),
            new Vector2(0f, 1f),
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            new Vector2(DeleteButtonSize, DeleteButtonSize));

        var element = root.gameObject.AddComponent<LayoutElement>();
        element.preferredWidth = DeleteButtonSize;
        element.preferredHeight = DeleteButtonSize;
        element.flexibleWidth = 0f;
        element.flexibleHeight = 0f;

        // Неоновое свечение (чуть больше самой кнопки)
        RectTransform glowRect = UIBuilder.CreateRect(
            "Glow",
            root,
            new Vector2(0f, 0f),
            new Vector2(1f, 1f),
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            Vector2.zero);
        glowRect.offsetMin = new Vector2(-DeleteButtonSize * 0.22f, -DeleteButtonSize * 0.22f);
        glowRect.offsetMax = new Vector2(DeleteButtonSize * 0.22f, DeleteButtonSize * 0.22f);

        var glow = glowRect.gameObject.AddComponent<Image>();
        glow.sprite = UIBuilder.GlowSprite;
        glow.color = new Color(1f, 0.12f, 0.24f, 0.75f);
        glow.raycastTarget = false;

        // Основа кнопки
        RectTransform bgRect = UIBuilder.CreateRect(
            "Background",
            root,
            new Vector2(0f, 0f),
            new Vector2(1f, 1f),
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            Vector2.zero);

        var bg = bgRect.gameObject.AddComponent<Image>();
        bg.sprite = UIBuilder.RoundedSprite;
        bg.type = Image.Type.Sliced;
        bg.color = new Color(0.55f, 0.05f, 0.12f, 0.92f);
        bg.raycastTarget = true;

        var button = bgRect.gameObject.AddComponent<Button>();
        button.targetGraphic = bg;

        var colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 0.85f, 0.88f, 1f);
        colors.pressedColor = new Color(0.75f, 0.6f, 0.64f, 1f);
        colors.selectedColor = Color.white;
        colors.fadeDuration = 0.08f;
        button.colors = colors;

        button.onClick.AddListener(() => DeleteLayout(layoutIndex));

        // Иконка мусорки (без текста)
        RectTransform iconRect = UIBuilder.CreateRect(
            "TrashIcon",
            bgRect,
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            new Vector2(DeleteButtonSize * 0.58f, DeleteButtonSize * 0.58f));

        var icon = iconRect.gameObject.AddComponent<Image>();
        icon.sprite = UIBuilder.TrashSprite;
        icon.color = new Color(1f, 0.34f, 0.42f);
        icon.raycastTarget = false;
    }

    private void DeleteLayout(int index)
    {
        if (LayoutStorage.RemoveAt(index))
            Refresh();
    }

    private static void AddPreferredHeight(TextMeshProUGUI text, float fallback)
    {
        var element = text.gameObject.AddComponent<LayoutElement>();
        float preferred = text.GetPreferredValues(text.text, MeasureWidth, 0f).y;
        element.preferredHeight = Mathf.Max(preferred, fallback);
        element.flexibleHeight = 0f;
    }

    private void GoBack()
    {
        if (!Application.CanStreamedLevelBeLoaded(arSceneName))
        {
            Debug.LogWarning($"[LayoutsListScreen] Сцена '{arSceneName}' не добавлена в Build Settings.");
            return;
        }

        SceneManager.LoadScene(arSceneName);
    }
}
