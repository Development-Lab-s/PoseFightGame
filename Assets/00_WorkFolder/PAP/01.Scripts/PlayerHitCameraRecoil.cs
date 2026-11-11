using Unity.Cinemachine;
using UnityEngine;

namespace _00_WorkFolder.PAP._01.Scripts
{
    [RequireComponent(typeof(CinemachineCamera))]
    public sealed class PlayerHitCameraRecoil : CinemachineExtension
    {
        [SerializeField, Min(.05f)] private float duration = .27f;
        [SerializeField, Range(0f, 15f)] private float maxYaw = 6.5f;
        [SerializeField, Range(0f, 10f)] private float maxRoll = 3.5f;

        private float hitTime = float.NegativeInfinity;
        private Vector3 hitAngle;

        public void PlayFromHit(int damageTaken, Vector3 localHit)
        {
            if (!isActiveAndEnabled || damageTaken <= 0 || localHit.z <= 0f) return;

            float yaw = Mathf.Atan2(localHit.x, localHit.z) * Mathf.Rad2Deg;
            float pitch = -Mathf.Atan2(localHit.y, localHit.z) * Mathf.Rad2Deg;
            float side = Mathf.Clamp(yaw / 15f, -1f, 1f);
            float strength = Mathf.Lerp(.70f, 1f, Mathf.InverseLerp(1, 7, damageTaken));
            hitAngle = new Vector3(Mathf.Clamp(pitch * .24f, -2.5f, 2.5f), maxYaw * side, -maxRoll * side) * strength;
            hitTime = Time.time;
        }

        private void OnDisable() => hitTime = float.NegativeInfinity;

        protected override void PostPipelineStageCallback(CinemachineVirtualCameraBase vcam,
            CinemachineCore.Stage stage, ref CameraState state, float deltaTime)
        {
            if (stage != CinemachineCore.Stage.Finalize || !isActiveAndEnabled) return;

            float t = (Time.time - hitTime) / duration;
            if (t >= 1f) return;

            float decay = (1f - t) * (1f - t);
            state.OrientationCorrection *= Quaternion.Euler(hitAngle * (decay * Mathf.Cos(t * 5.3f)));
        }
    }
}
