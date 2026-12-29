using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Общие вспомогательные методы для UI.
/// Сам интерфейс (Canvas'ы, кнопки, тексты) лежит в сценах и префабе LayoutRow,
/// поэтому здесь остались только EventSystem и проверка "палец над UI".
/// </summary>
public static class UIBuilder
{
    public static readonly Vector2 ReferenceResolution = new Vector2(1080f, 1920f);

    public static void EnsureEventSystem()
    {
        if (EventSystem.current != null)
            return;

        var go = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
        go.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
        go.AddComponent<StandaloneInputModule>();
#endif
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
}
