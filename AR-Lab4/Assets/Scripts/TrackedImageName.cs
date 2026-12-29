using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

/// <summary>
/// Единая точка получения названия изображения, с которого считана AR-модель.
/// </summary>
public static class TrackedImageName
{
    public static string Get(ARTrackedImage trackedImage)
    {
        if (trackedImage == null) return string.Empty;

        XRReferenceImage referenceImage = trackedImage.referenceImage;

        if (!string.IsNullOrEmpty(referenceImage.name))
            return referenceImage.name;

        if (referenceImage.texture != null)
            return referenceImage.texture.name;

        return string.Empty;
    }
}
