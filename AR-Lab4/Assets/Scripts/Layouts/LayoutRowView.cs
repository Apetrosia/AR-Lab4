using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Одна строка в списке "Мои расклады": номер расклада, список карт, дата
/// и кнопка удаления. Компонент лежит на префабе LayoutRow.
/// Высота строки не фиксирована: блок с картами растёт по количеству строк текста.
/// </summary>
public class LayoutRowView : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private TextMeshProUGUI cardsText;
    [SerializeField] private TextMeshProUGUI dateText;
    [SerializeField] private Button deleteButton;
    [SerializeField] private LayoutElement cardsLayoutElement;

    [Tooltip("Ширина для расчёта переноса строк, пока контейнер ещё не посчитал реальную")]
    [SerializeField] private float fallbackMeasureWidth = 700f;

    [Tooltip("Минимальная высота блока с картами")]
    [SerializeField] private float minCardsHeight = 44f;

    private string currentCards = string.Empty;
    private float lastMeasuredWidth = -1f;

    public void Setup(int number, CardLayout layout, Action onDelete)
    {
        if (titleText != null)
            titleText.text = $"Расклад {number}";

        // Каждая карта — с новой строки
        currentCards = layout != null && layout.cards != null && layout.cards.Count > 0
            ? string.Join("\n", layout.cards)
            : "—";

        if (cardsText != null)
        {
            cardsText.text = currentCards;
            UpdateCardsHeight(fallbackMeasureWidth);
        }

        if (dateText != null)
            dateText.text = layout != null && !string.IsNullOrEmpty(layout.savedAt) ? layout.savedAt : " ";

        if (deleteButton != null)
        {
            deleteButton.onClick.RemoveAllListeners();
            if (onDelete != null)
                deleteButton.onClick.AddListener(() => onDelete());
        }
    }

    // После первого прохода layout у карточки появляется реальная ширина —
    // пересчитываем высоту текста под неё, чтобы строки не обрезались и не было лишнего воздуха.
    private void LateUpdate()
    {
        if (cardsText == null) return;

        float width = cardsText.rectTransform.rect.width;
        if (width <= 1f) return;
        if (Mathf.Abs(width - lastMeasuredWidth) < 0.5f) return;

        UpdateCardsHeight(width);
    }

    private void UpdateCardsHeight(float width)
    {
        if (cardsText == null || width <= 1f) return;

        lastMeasuredWidth = width;

        float preferred = cardsText
            .GetPreferredValues(currentCards, width, 100000f).y;

        LayoutElement element = cardsLayoutElement;
        if (element == null)
        {
            element = cardsText.GetComponent<LayoutElement>();
            if (element == null)
                element = cardsText.gameObject.AddComponent<LayoutElement>();
            cardsLayoutElement = element;
        }

        element.preferredHeight = Mathf.Max(preferred, minCardsHeight);
        element.flexibleHeight = 0f;
    }
}
