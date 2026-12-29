using UnityEngine;
using UnityEngine.XR.ARFoundation;

/// <summary>
/// Определение ориентации распознанной картинки (карты) относительно камеры.
/// ARFoundation: local +Y (transform.up) — нормаль к плоскости карты,
/// local +Z (transform.forward) — направление "вверх" самой картинки.
/// </summary>
public static class TrackedImagePose
{
    /// <summary>
    /// true, если карта в момент вызова повёрнута "вверх ногами" относительно камеры
    /// (например, перевёрнутая карта таро).
    /// </summary>
    public static bool IsReversed(ARTrackedImage image, Camera camera)
    {
        if (image == null) return false;

        Transform imageTransform = image.transform;

        // Нормаль к плоскости карты в мире
        Vector3 normal = imageTransform.up;

        // "Верх" камеры (верх экрана) в мире
        Vector3 referenceUp = camera != null ? camera.transform.up : Vector3.up;

        // Проецируем верх камеры на плоскость карты
        Vector3 projected = Vector3.ProjectOnPlane(referenceUp, normal);

        // Если камера смотрит почти вдоль нормали (или вырожденный случай) — берём мировой Up
        if (projected.sqrMagnitude < 0.0001f)
        {
            projected = Vector3.ProjectOnPlane(Vector3.up, normal);

            if (projected.sqrMagnitude < 0.0001f)
                return false;
        }

        // Верх карты (forward) смотрит против верха экрана -> карта перевёрнута
        return Vector3.Dot(imageTransform.forward, projected.normalized) < -0.1f;
    }
}
