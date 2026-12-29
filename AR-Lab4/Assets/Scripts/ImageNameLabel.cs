using TMPro;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

/// <summary>
/// Показывает над распознанной моделью название изображения (reference image),
/// с которого она была считана. Текст создаётся в рантайме, сам поворачивается
/// к камере (billboard) и не зависит от масштаба/поворота модели.
/// </summary>
[DisallowMultipleComponent]
public class ImageNameLabel : MonoBehaviour
{
    [Header("Размеры (доли от высоты модели)")]
    [Tooltip("Отступ над моделью относительно её высоты")]
    [SerializeField] private float heightFraction = 0.15f;

    [Tooltip("Высота текста относительно высоты модели")]
    [SerializeField] private float textHeightFraction = 0.25f;

    [Header("Внешний вид")]
    [SerializeField] private Color textColor = Color.white;
    [SerializeField] private Color outlineColor = Color.black;
    [SerializeField] private float outlineWidth = 0.25f;

    private ARTrackedImage trackedImage;
    private TextMeshPro label;
    private BoxCollider labelCollider;
    private Camera arCamera;

    private Collider modelCollider;
    private Renderer[] modelRenderers;

    // Высота одной строки текста в локальных единицах шрифта (без учёта масштаба)
    private float localTextHeight = 1f;
    private string currentName;

    private void Awake()
    {
        trackedImage = GetComponentInParent<ARTrackedImage>();
        modelCollider = GetComponent<Collider>();
        modelRenderers = GetComponentsInChildren<Renderer>(true);

        CreateLabel();
    }

    private void CreateLabel()
    {
        var go = new GameObject("ImageNameLabel");
        go.transform.SetParent(transform, false);

        label = go.AddComponent<TextMeshPro>();
        labelCollider = go.AddComponent<BoxCollider>();
        label.alignment = TextAlignmentOptions.Center;
        label.color = textColor;
        label.fontSize = 12f;
        label.rectTransform.sizeDelta = new Vector2(1000f, 100f);
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Overflow;

        if (label.font == null)
            label.font = TMP_Settings.defaultFontAsset;

        // Контур, чтобы текст читался на любом фоне
        if (label.fontMaterial != null)
        {
            label.fontMaterial.EnableKeyword(ShaderUtilities.Keyword_Outline);
            label.outlineColor = outlineColor;
            label.outlineWidth = outlineWidth;
        }

        SetText(GetDisplayName());
    }

    private void SetText(string value)
    {
        if (label == null || currentName == value) return;

        currentName = value;
        label.text = value ?? string.Empty;

        if (label.font == null) return;

        // Замеряем высоту строки в локальных единицах шрифта
        Vector2 preferred = label.GetPreferredValues(label.text);
        localTextHeight = Mathf.Max(preferred.y, 0.0001f);
    }

    private void LateUpdate()
    {
        if (label == null) return;

        if (arCamera == null)
            arCamera = Camera.main != null ? Camera.main : FindAnyObjectByType<Camera>();

        bool isTracked = trackedImage == null ||
                         trackedImage.trackingState == TrackingState.Tracking;

        // Имя изображения берётся автоматически из reference image;
        // если карта перевёрнута — добавляем дефис перед названием
        SetText(GetDisplayName());

        // Пока картинка не отслеживается — прячем и модель (HideWhenLost), и подпись
        if (!isTracked || !TryGetModelBounds(out Bounds bounds) || string.IsNullOrEmpty(currentName))
        {
            label.enabled = false;
            return;
        }

        label.enabled = true;

        // Ставим подпись по центру над моделью
        float modelHeight = Mathf.Max(bounds.size.y, 0.0001f);
        float gap = Mathf.Max(modelHeight * heightFraction, 0.005f);
        label.transform.position = new Vector3(
            bounds.center.x,
            bounds.max.y + gap,
            bounds.center.z);

        // Держим постоянный мировой размер текста, компенсируя масштаб родителя
        float parentScale = Mathf.Max(Mathf.Abs(transform.lossyScale.y), 0.0001f);
        float targetWorldHeight = Mathf.Max(modelHeight * textHeightFraction, 0.003f);
        float localScale = targetWorldHeight / (localTextHeight * parentScale);
        label.transform.localScale = Vector3.one * localScale;

        // Billboard: текст всегда развёрнут к камере
        if (arCamera != null)
        {
            Vector3 toCamera = label.transform.position - arCamera.transform.position;

            if (toCamera.sqrMagnitude > 0.000001f)
                label.transform.rotation = Quaternion.LookRotation(toCamera, Vector3.up);
            else
                label.transform.rotation = arCamera.transform.rotation;
        }

        // Коллайдер по размеру текста, чтобы по лейблу тоже можно было тапнуть
        if (labelCollider != null)
        {
            Bounds localBounds = label.bounds;
            labelCollider.center = label.transform.InverseTransformPoint(localBounds.center);
            Vector3 localSize = label.transform.InverseTransformVector(localBounds.size);
            labelCollider.size = new Vector3(
                Mathf.Abs(localSize.x),
                Mathf.Abs(localSize.y),
                Mathf.Max(Mathf.Abs(localSize.z), 0.01f));
            labelCollider.isTrigger = false;
        }
    }

    /// <summary>
    /// Название изображения, с которого считалась модель.
    /// В XR Reference Image Library это поле задаётся автоматически
    /// при добавлении картинки (обычно совпадает с именем файла).
    /// </summary>
    private string GetImageName()
    {
        return TrackedImageName.Get(trackedImage);
    }

    /// <summary>Название карты для лейбла: "-Arcana_4" если карта перевёрнута.</summary>
    private string GetDisplayName()
    {
        string imageName = GetImageName();
        if (string.IsNullOrEmpty(imageName)) return string.Empty;

        bool reversed = TrackedImagePose.IsReversed(trackedImage, arCamera);
        return reversed ? "-" + imageName : imageName;
    }

    private bool TryGetModelBounds(out Bounds bounds)
    {
        // Сначала пробуем реальные границы видимой модели
        if (modelRenderers != null)
        {
            bool hasBounds = false;
            Bounds result = default;

            foreach (Renderer r in modelRenderers)
            {
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;

                if (!hasBounds)
                {
                    result = r.bounds;
                    hasBounds = true;
                }
                else
                {
                    result.Encapsulate(r.bounds);
                }
            }

            if (hasBounds)
            {
                bounds = result;
                return true;
            }
        }

        // Иначе используем коллайдер (он остаётся активным, когда модель скрыта)
        if (modelCollider != null)
        {
            bounds = modelCollider.bounds;
            return true;
        }

        bounds = default;
        return false;
    }
}
