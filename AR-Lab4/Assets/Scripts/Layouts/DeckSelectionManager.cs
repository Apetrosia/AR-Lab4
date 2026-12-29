using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

/// <summary>
/// Отвечает за "расклад": какие карты сейчас выбраны, и за тапы по распознанным
/// изображениям / лейблам. Тап по карте добавляет её в расклад, повторный — убирает.
/// </summary>
public class DeckSelectionManager : MonoBehaviour
{
    public static DeckSelectionManager Instance { get; private set; }

    [Tooltip("Максимальная дистанция тапа по AR-объектам, м")]
    [SerializeField] private float rayDistance = 25f;

    private readonly List<string> selectedCards = new List<string>();
    private Camera arCamera;

    public event Action SelectionChanged;

    public IReadOnlyList<string> SelectedCards => selectedCards;
    public int Count => selectedCards.Count;
    public bool HasSelection => selectedCards.Count > 0;

    private void Awake()
    {
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public bool IsSelected(string cardName)
    {
        return !string.IsNullOrEmpty(cardName) && selectedCards.Contains(cardName);
    }

    public void Toggle(string cardName)
    {
        if (string.IsNullOrEmpty(cardName)) return;

        if (!selectedCards.Remove(cardName))
            selectedCards.Add(cardName);

        SelectionChanged?.Invoke();
    }

    public void Clear()
    {
        if (selectedCards.Count == 0) return;

        selectedCards.Clear();
        SelectionChanged?.Invoke();
    }

    private void Update()
    {
        if (!TryGetTapPosition(out Vector2 screenPosition)) return;

        // Не выделяем карты сквозь интерфейс
        if (UIBuilder.IsPointerOverUI(screenPosition)) return;

        if (arCamera == null)
        {
            arCamera = Camera.main;
            if (arCamera == null)
                arCamera = FindAnyObjectByType<Camera>();
            if (arCamera == null) return;
        }

        Ray ray = arCamera.ScreenPointToRay(screenPosition);
        RaycastHit[] hits = Physics.RaycastAll(ray, rayDistance);

        if (hits.Length == 0) return;

        // Ближайший объект важнее
        Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (RaycastHit hit in hits)
        {
            var trackedImage = hit.collider.GetComponentInParent<ARTrackedImage>();
            if (trackedImage == null) continue;

            if (trackedImage.trackingState != TrackingState.Tracking && trackedImage.trackingState != TrackingState.Limited)
                continue;

            string name = TrackedImageName.Get(trackedImage);
            if (string.IsNullOrEmpty(name)) continue;

            Toggle(name);
            return;
        }
    }

    private bool TryGetTapPosition(out Vector2 position)
    {
        position = default;

#if ENABLE_INPUT_SYSTEM
        if (Touchscreen.current != null &&
            Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
        {
            position = Touchscreen.current.primaryTouch.position.ReadValue();
            return true;
        }

        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            position = Mouse.current.position.ReadValue();
            return true;
        }
#else
        if (Input.touchCount > 0 && Input.GetTouch(0).phase == UnityEngine.TouchPhase.Began)
        {
            position = Input.GetTouch(0).position;
            return true;
        }

        if (Input.GetMouseButtonDown(0))
        {
            position = Input.mousePosition;
            return true;
        }
#endif

        return false;
    }
}
