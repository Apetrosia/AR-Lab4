using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class TapToScale : MonoBehaviour
{
    [SerializeField] private float bigScale = 3f;
    [SerializeField] private float smallScale = 2f;

    private Camera arCamera;

    private void Update()
    {
        if (!TryGetTapPosition(out Vector2 screenPos)) return;

        // Камеры нет в префабе, поэтому ищем её в рантайме
        if (arCamera == null)
        {
            arCamera = Camera.main;
            if (arCamera == null) arCamera = FindFirstObjectByType<Camera>();
            if (arCamera == null) return;
        }

        Ray ray = arCamera.ScreenPointToRay(screenPos);

        if (Physics.Raycast(ray, out RaycastHit hit))
        {
            // Попали в этот объект или в его дочерний?
            if (hit.transform == transform || hit.transform.IsChildOf(transform))
                ToggleScale();
        }
    }

    private void ToggleScale()
    {
        float current = transform.localScale.x;

        if (Mathf.Approximately(current, bigScale))
            transform.localScale = Vector3.one * smallScale;
        else
            transform.localScale = Vector3.one * bigScale;
    }

    private bool TryGetTapPosition(out Vector2 pos)
    {
#if ENABLE_INPUT_SYSTEM
        // Новая Input System: касание на телефоне
        if (Touchscreen.current != null &&
            Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
        {
            pos = Touchscreen.current.primaryTouch.position.ReadValue();
            return true;
        }

        // Мышь, чтобы можно было проверять в редакторе
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            pos = Mouse.current.position.ReadValue();
            return true;
        }
#else
        // Старая Input Manager
        if (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began)
        {
            pos = Input.GetTouch(0).position;
            return true;
        }
        if (Input.GetMouseButtonDown(0))
        {
            pos = Input.mousePosition;
            return true;
        }
#endif
        pos = default;
        return false;
    }
}