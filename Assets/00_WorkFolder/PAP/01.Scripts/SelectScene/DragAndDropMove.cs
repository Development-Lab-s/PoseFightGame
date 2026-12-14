using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace _00_WorkFolder.PAP._01.Scripts.SelectScene
{
    public class DragAndDropMove : MonoBehaviour
    {
        [SerializeField] private float xSensitivity = 1;
        [SerializeField] private float ySensitivity = 1;
        [SerializeField] private CameraController currentCam;

        private Vector2 dragStart;
        private bool canPan;
        private bool isCanMoveCam = true;

        private void Awake()
        {
            Debug.Assert(currentCam != null, "카메라가 없어요");
        }

        private void Update()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null)
                return;
            if (!isCanMoveCam)
                return;

            Vector2 delta = mouse.delta.ReadValue();
            if (mouse.leftButton.wasPressedThisFrame)
            {
                dragStart = mouse.position.ReadValue();
                canPan = EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject();
            }

            if (canPan && mouse.leftButton.isPressed && (mouse.position.ReadValue() - dragStart).sqrMagnitude > 36f)
            {
                Transform basis = currentCam.GetCurrentTransform();
                currentCam.transform.position += basis.forward * (-delta.y * ySensitivity) +
                    basis.right * (-delta.x * xSensitivity);
            }

            if (Keyboard.current.eKey.wasPressedThisFrame)
                Orbit(15);

            if (Keyboard.current.qKey.wasPressedThisFrame)
                Orbit(-15);
            
            if (mouse.rightButton.isPressed && Mathf.Abs(delta.x) > .01f)
                Orbit(delta.x * .5f);

            float scroll = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > .01f)
                Zoom(Mathf.Sign(scroll) * 1.5f);
        }

        public void MoveCameraInstance(Vector3 camPos)
        {
            isCanMoveCam = false;
            currentCam.transform.DOMove(camPos + new Vector3(4,20,-16), 0.75f);
            currentCam.transform.DORotate(new Vector3(43, -14, 0), 0.75f).OnComplete(() => isCanMoveCam = true);
        }

        public void Orbit(float degrees)
        {
            Vector3 rotation = currentCam.transform.eulerAngles;
            float yaw = Mathf.DeltaAngle(0f, rotation.y);
            rotation.y = Mathf.Clamp(yaw + degrees, -40f, 40f);
            currentCam.transform.eulerAngles = rotation;
        }

        public void Zoom(float distance)
        {
            Transform cameraTransform = currentCam.transform;
            Vector3 next = cameraTransform.position + cameraTransform.forward * distance;
            if (next.y >= 8f && next.y <= 31f)
                cameraTransform.position = next;
        }
    }
}
