using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

/// <summary>Выбранная карта: имя + была ли она перевёрнута в момент тапа.</summary>
public readonly struct SelectedCard
{
    public readonly string Name;
    public readonly bool Reversed;

    public SelectedCard(string name, bool reversed)
    {
        Name = name;
        Reversed = reversed;
    }

    /// <summary>Как карта показывается в списке и сохраняется в JSON: "-Arcana_4" если перевёрнута.</summary>
    public string DisplayName => Reversed ? "-" + Name : Name;
}

/// <summary>
/// Отвечает за "расклад": какие карты сейчас выбраны, и за тапы по распознанным
/// изображениям / лейблам. Тап по карте добавляет её в расклад, повторный — убирает.
/// Перевёрнутость карты определяется в момент тапа.
/// </summary>
public class DeckSelectionManager : MonoBehaviour
{
    public static DeckSelectionManager Instance { get; private set; }

    [Tooltip("Максимальная дистанция тапа по AR-объектам, м")]
    [SerializeField] private float rayDistance = 25f;

    private readonly List<SelectedCard> selectedCards = new List<SelectedCard>();
    private Camera arCamera;

    public event Action SelectionChanged;

    public IReadOnlyList<SelectedCard> SelectedCards => selectedCards;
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
        if (string.IsNullOrEmpty(cardName)) return false;

        for (int i = 0; i < selectedCards.Count; i++)
        {
            if (selectedCards[i].Name == cardName)
                return true;
        }

        return false;
    }

    public void Toggle(string cardName, bool reversed)
    {
        if (string.IsNullOrEmpty(cardName)) return;

        // Ищем по имени карты: повторный тап убирает её, даже если карту повернули
        for (int i = 0; i < selectedCards.Count; i++)
        {
            if (selectedCards[i].Name == cardName)
            {
                selectedCards.RemoveAt(i);
                SelectionChanged?.Invoke();
                return;
            }
        }

        selectedCards.Add(new SelectedCard(cardName, reversed));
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
        EnsureCamera();

        // Если карта из расклада сейчас видна в другом положении — обновляем её ориентацию
        UpdateSelectedOrientations();

        if (!TryGetTapPosition(out Vector2 screenPosition)) return;

        // Не выделяем карты сквозь интерфейс
        if (UIBuilder.IsPointerOverUI(screenPosition)) return;

        if (arCamera == null) return;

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

            // Ориентацию фиксируем именно в момент тапа
            bool reversed = TrackedImagePose.IsReversed(trackedImage, arCamera);
            Toggle(name, reversed);
            return;
        }
    }

    private void EnsureCamera()
    {
        if (arCamera != null) return;

        arCamera = Camera.main;
        if (arCamera == null)
            arCamera = FindAnyObjectByType<Camera>();
    }

    /// <summary>
    /// Пересчитывает ориентацию уже выбранных карт по текущему трекингу:
    /// если карта была перевёрнута, а теперь лежит прямо — минус убирается из списка.
    /// </summary>
    private void UpdateSelectedOrientations()
    {
        if (selectedCards.Count == 0) return;

        EnsureCamera();

        var trackedImages = FindObjectsByType<ARTrackedImage>(FindObjectsSortMode.None);
        if (trackedImages == null || trackedImages.Length == 0) return;

        bool changed = false;

        for (int i = 0; i < trackedImages.Length; i++)
        {
            ARTrackedImage image = trackedImages[i];
            if (image == null) continue;

            if (image.trackingState != TrackingState.Tracking && image.trackingState != TrackingState.Limited)
                continue;

            string name = TrackedImageName.Get(image);
            if (string.IsNullOrEmpty(name)) continue;

            bool reversed = TrackedImagePose.IsReversed(image, arCamera);
            if (SetReversed(name, reversed))
                changed = true;
        }

        if (changed)
            SelectionChanged?.Invoke();
    }

    private bool SetReversed(string cardName, bool reversed)
    {
        for (int i = 0; i < selectedCards.Count; i++)
        {
            if (selectedCards[i].Name != cardName) continue;
            if (selectedCards[i].Reversed == reversed) return false;

            selectedCards[i] = new SelectedCard(cardName, reversed);
            return true;
        }

        return false;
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
