using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class HideWhenLost : MonoBehaviour
{
    private ARTrackedImage trackedImage;
    [SerializeField] private GameObject model; // дочерний объект с моделью

    private void Awake()
    {
        trackedImage = GetComponentInParent<ARTrackedImage>();
    }

    private void Update()
    {
        if (trackedImage == null) return;
        model.SetActive(trackedImage.trackingState == TrackingState.Tracking);
    }
}