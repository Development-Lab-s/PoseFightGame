using UnityEngine;

namespace _00_WorkFolder.SUH.ArenaShow.Scripts
{
    /// <summary>
    /// Subtle first-person VR guard breathing bob for the player's boxing gloves.
    /// </summary>
    public sealed class PlayerVrGlovesBob : MonoBehaviour
    {
        [SerializeField] private Transform leftGlove;
        [SerializeField] private Transform rightGlove;
        [SerializeField] private float bobSpeed = 2.4f;
        [SerializeField] private float bobAmplitudeY = 0.008f;
        [SerializeField] private float swayAmplitudeX = 0.004f;
        [SerializeField] private float rollAmplitudeDeg = 1.4f;

        private Vector3 _leftBasePos;
        private Vector3 _rightBasePos;
        private Quaternion _leftBaseRot;
        private Quaternion _rightBaseRot;
        private bool _captured;

        private void Awake()
        {
            CaptureBase();
        }

        private void OnEnable()
        {
            if (!_captured) CaptureBase();
        }

        private void CaptureBase()
        {
            if (leftGlove != null)
            {
                _leftBasePos = leftGlove.localPosition;
                _leftBaseRot = leftGlove.localRotation;
            }
            if (rightGlove != null)
            {
                _rightBasePos = rightGlove.localPosition;
                _rightBaseRot = rightGlove.localRotation;
            }
            _captured = true;
        }

        private void LateUpdate()
        {
            float t = Time.time * bobSpeed;
            float sL = Mathf.Sin(t);
            float sR = Mathf.Sin(t + 0.55f);

            if (leftGlove != null)
            {
                leftGlove.localPosition = _leftBasePos + new Vector3(
                    Mathf.Cos(t * 0.5f) * swayAmplitudeX,
                    sL * bobAmplitudeY,
                    0f);
                leftGlove.localRotation = _leftBaseRot * Quaternion.Euler(sL * rollAmplitudeDeg, 0f, -sL * rollAmplitudeDeg);
            }

            if (rightGlove != null)
            {
                rightGlove.localPosition = _rightBasePos + new Vector3(
                    -Mathf.Cos(t * 0.5f) * swayAmplitudeX,
                    sR * bobAmplitudeY,
                    0f);
                rightGlove.localRotation = _rightBaseRot * Quaternion.Euler(sR * rollAmplitudeDeg, 0f, sR * rollAmplitudeDeg);
            }
        }
    }
}
