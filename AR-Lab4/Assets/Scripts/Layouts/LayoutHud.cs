using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// AR HUD: хедер "Расклад" со списком выбранных карт, кнопка "Сохранить"
/// (появляется при 1+ карте) и переход в "Мои расклады".
/// Все элементы лежат в сцене (Canvas "LayoutCanvas" в SampleScene),
/// скрипт только обновляет их содержимое и видимость.
/// </summary>
public class LayoutHud : MonoBehaviour
{
    [Header("Ссылки на UI")]
    [SerializeField] private RectTransform headerPanel;
    [SerializeField] private TextMeshProUGUI headerTitle;
    [SerializeField] private TextMeshProUGUI headerContent;
    [SerializeField] private Button saveButton;
    [SerializeField] private Button myLayoutsButton;
    [SerializeField] private TextMeshProUGUI toast;

    [Header("Сцена")]
    [Tooltip("Имя сцены со списком сохранённых раскладов")]
    [SerializeField] private string layoutsSceneName = "MyLayouts";

    [Header("Размеры хедера")]
    [SerializeField] private float headerWidth = 480f;
    [SerializeField] private float headerBaseHeight = 116f;
    [SerializeField] private float headerLineHeight = 46f;

    private DeckSelectionManager selection;
    private float toastHideTime;

    private void Start()
    {
        UIBuilder.EnsureEventSystem();

        selection = FindAnyObjectByType<DeckSelectionManager>();
        if (selection == null)
            selection = gameObject.AddComponent<DeckSelectionManager>();

        selection.SelectionChanged += Refresh;

        if (saveButton != null)
            saveButton.onClick.AddListener(SaveLayout);

        if (myLayoutsButton != null)
            myLayoutsButton.onClick.AddListener(OpenLayoutsScene);

        if (toast != null)
            toast.gameObject.SetActive(false);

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

    private void Refresh()
    {
        if (selection == null || headerPanel == null) return;

        int count = selection.Count;

        if (headerTitle != null)
            headerTitle.text = count > 0 ? $"Расклад ({count})" : "Расклад";

        if (headerContent != null)
        {
            // Пустое состояние ничего не показываем
            if (count == 0)
            {
                headerContent.text = string.Empty;
            }
            else
            {
                var lines = new List<string>(count);
                foreach (SelectedCard card in selection.SelectedCards)
                    lines.Add(card.DisplayName);

                headerContent.text = string.Join("\n", lines);
            }
        }

        // Панель растёт вместе со списком
        float contentHeight = count * headerLineHeight;
        headerPanel.sizeDelta = new Vector2(headerWidth, headerBaseHeight + contentHeight);

        if (headerContent != null)
            headerContent.rectTransform.sizeDelta = new Vector2(-56f, contentHeight);

        if (saveButton != null)
            saveButton.gameObject.SetActive(count > 0);
    }

    private void SaveLayout()
    {
        if (selection == null || !selection.HasSelection) return;

        var cards = new List<string>(selection.Count);
        foreach (SelectedCard card in selection.SelectedCards)
            cards.Add(card.DisplayName);

        LayoutStorage.Add(cards);
        selection.Clear();

        if (toast != null)
        {
            toast.text = "Расклад сохранён";
            toast.gameObject.SetActive(true);
            toastHideTime = Time.time + 2f;
        }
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
