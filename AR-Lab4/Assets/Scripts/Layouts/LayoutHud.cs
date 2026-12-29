using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// UI AR-сцены: слева сверху хедер "Расклад" со списком выбранных карт,
/// внизу кнопка "Сохранить" (появляется при 1+ карте) и переход в "Мои расклады".
/// </summary>
public class LayoutHud : MonoBehaviour
{
    [Tooltip("Имя сцены со списком сохранённых раскладов")]
    [SerializeField] private string layoutsSceneName = "MyLayouts";

    private DeckSelectionManager selection;
    private Image headerPanel;
    private TextMeshProUGUI headerTitle;
    private TextMeshProUGUI headerContent;
    private Button saveButton;
    private TextMeshProUGUI toast;
    private float toastHideTime;

    private const float HeaderWidth = 480f;
    private const float HeaderBaseHeight = 116f;
    private const float HeaderLineHeight = 46f;

    private void Start()
    {
        UIBuilder.EnsureEventSystem();

        selection = FindAnyObjectByType<DeckSelectionManager>();
        if (selection == null)
            selection = gameObject.AddComponent<DeckSelectionManager>();

        selection.SelectionChanged += Refresh;
        BuildUI();
        Refresh();
    }

    private void OnDestroy()
    {
        if (selection != null)
            selection.SelectionChanged -= Refresh;
    }

    private void Update()
    {
        if (toast != null && toast.gameObject.activeSelf && Time.time > toastHideTime)
            toast.gameObject.SetActive(false);
    }

    private void BuildUI()
    {
        Canvas canvas = UIBuilder.CreateCanvas("LayoutCanvas");

        // ── Хедер "Расклад" ─────────────────────────────────────────────
        headerPanel = UIBuilder.CreatePanel(
            canvas.transform,
            "DeckHeader",
            new Vector2(0f, 1f),
            new Vector2(0f, 1f),
            new Vector2(0f, 1f),
            new Vector2(32f, -32f),
            new Vector2(HeaderWidth, HeaderBaseHeight),
            UIBuilder.PanelColor);

        headerTitle = UIBuilder.CreateText(
            headerPanel.transform,
            "Title",
            "Расклад",
            46f,
            UIBuilder.TextColor,
            TextAlignmentOptions.Left,
            new Vector2(0f, 1f),
            new Vector2(1f, 1f),
            new Vector2(0f, 1f),
            new Vector2(28f, -24f),
            new Vector2(-56f, 56f),
            bold: true);

        headerContent = UIBuilder.CreateText(
            headerPanel.transform,
            "Content",
            "Пусто",
            34f,
            UIBuilder.MutedTextColor,
            TextAlignmentOptions.TopLeft,
            new Vector2(0f, 1f),
            new Vector2(1f, 1f),
            new Vector2(0f, 1f),
            new Vector2(28f, -88f),
            new Vector2(-56f, 10f),
            wrap: true);

        // ── Кнопка "Мои расклады" ───────────────────────────────────────
        UIBuilder.CreateButton(
            canvas.transform,
            "MyLayoutsButton",
            "Мои расклады",
            34f,
            new Vector2(1f, 1f),
            new Vector2(1f, 1f),
            new Vector2(1f, 1f),
            new Vector2(-32f, -32f),
            new Vector2(320f, 90f),
            new Color(0.16f, 0.12f, 0.24f, 0.9f),
            UIBuilder.RoundedSprite,
            OpenLayoutsScene);

        // ── Кнопка "Сохранить" ──────────────────────────────────────────
        saveButton = UIBuilder.CreateButton(
            canvas.transform,
            "SaveButton",
            "Сохранить",
            48f,
            new Vector2(0.5f, 0f),
            new Vector2(0.5f, 0f),
            new Vector2(0.5f, 0f),
            new Vector2(0f, 72f),
            new Vector2(640f, 132f),
            Color.white,
            UIBuilder.GradientSprite,
            SaveLayout);

        saveButton.gameObject.SetActive(false);

        // ── Всплывающее подтверждение ───────────────────────────────────
        toast = UIBuilder.CreateText(
            canvas.transform,
            "Toast",
            "Расклад сохранён",
            34f,
            new Color(0.95f, 0.85f, 1f),
            TextAlignmentOptions.Center,
            new Vector2(0.5f, 0f),
            new Vector2(0.5f, 0f),
            new Vector2(0.5f, 0f),
            new Vector2(0f, 232f),
            new Vector2(720f, 48f),
            bold: true);

        toast.gameObject.SetActive(false);
    }

    private void Refresh()
    {
        if (headerPanel == null) return;

        int count = selection.Count;

        headerTitle.text = count > 0 ? $"Расклад ({count})" : "Расклад";

        if (count == 0)
        {
            headerContent.text = "Пусто — нажмите на карту";
            headerContent.color = UIBuilder.MutedTextColor;
        }
        else
        {
            headerContent.text = string.Join("\n", selection.SelectedCards);
            headerContent.color = UIBuilder.TextColor;
        }

        // Панель растёт вместе со списком
        float contentHeight = count == 0 ? HeaderLineHeight : count * HeaderLineHeight;
        headerPanel.rectTransform.sizeDelta = new Vector2(HeaderWidth, HeaderBaseHeight + contentHeight);

        headerContent.rectTransform.sizeDelta = new Vector2(-56f, contentHeight);

        saveButton.gameObject.SetActive(count > 0);
    }

    private void SaveLayout()
    {
        if (selection == null || !selection.HasSelection) return;

        LayoutStorage.Add(selection.SelectedCards);
        selection.Clear();

        toast.text = "Расклад сохранён";
        toast.gameObject.SetActive(true);
        toastHideTime = Time.time + 2f;
    }

    private void OpenLayoutsScene()
    {
        if (!Application.CanStreamedLevelBeLoaded(layoutsSceneName))
        {
            Debug.LogWarning($"[LayoutHud] Сцена '{layoutsSceneName}' не добавлена в Build Settings.");
            return;
        }

        SceneManager.LoadScene(layoutsSceneName);
    }
}
