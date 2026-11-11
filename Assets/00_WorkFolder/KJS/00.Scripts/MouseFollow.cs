using UnityEngine;
using UnityEngine.InputSystem;

public class MouseFollower : MonoBehaviour
{
    private Camera targetCamera;
    private float cameraDepth;

    private void Start()
    {
        if (targetCamera == null)
            targetCamera = Camera.main;

        cameraDepth = targetCamera
            .WorldToScreenPoint(transform.position).z;
    }

    private void LateUpdate()
    {
        if (Mouse.current == null)
            return;

        Vector2 mousePosition = Mouse.current.position.ReadValue();

        Vector3 screenPosition = new Vector3(
            mousePosition.x,
            mousePosition.y,
            cameraDepth
        );

        transform.position =
            targetCamera.ScreenToWorldPoint(screenPosition);
    }
}