using UnityEngine;

namespace _00_WorkFolder.PAP._01.Scripts.SelectScene
{
    public class CameraController : MonoBehaviour
    {
        [SerializeField] private Transform currentTrm;

        public Transform GetCurrentTransform() => currentTrm;
    }
}
