using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Одна строка в списке "Мои расклады": номер расклада, список карт, дата
/// и кнопка удаления. Компонент лежит на префабе LayoutRow.
/// </summary>
public class LayoutRowView : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private TextMeshProUGUI cardsText;
    [SerializeField] private TextMeshProUGUI dateText;
    [SerializeField] private Button deleteButton;

    public void Setup(int number, CardLayout layout, Action onDelete)
    {
        if (titleText != null)
            titleText.text = $"Расклад {number}";

        if (cardsText != null)
        {
            string cards = layout != null && layout.cards != null && layout.cards.Count > 0
                ? string.Join(", ", layout.cards)
                : "—";
            cardsText.text = cards;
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
}
