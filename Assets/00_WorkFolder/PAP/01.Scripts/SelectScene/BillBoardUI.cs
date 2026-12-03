using UnityEngine;

namespace _00_WorkFolder.PAP._01.Scripts.SelectScene
{
    public class BillBoardUI : MonoBehaviour
    {
        private Camera _mainCam;
        private void Awake()
        {
            _mainCam = Camera.main;
        }

        private void LateUpdate()
        {
            transform.rotation = _mainCam.transform.rotation * Quaternion.Euler(0, 0, 0);
        }
    }
}
