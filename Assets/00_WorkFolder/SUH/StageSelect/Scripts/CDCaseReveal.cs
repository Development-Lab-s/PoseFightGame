using System.Collections;
using UnityEngine;

namespace _00_WorkFolder.SUH.StageSelect.Scripts
{
    public sealed class CDCaseReveal : MonoBehaviour
    {
        [SerializeField] private AnimationClip openCase;
        [SerializeField] private Transform disc;
        [SerializeField, Min(0.5f)] private float duration = 3.8f;
        [SerializeField, Min(0.1f)] private float diveDuration = 0.8f;

        private const float DiscDistance = 7.6f;
        private const float DiscFov = 35f;

        public IEnumerator Play(Camera camera, CanvasGroup hud)
        {
            Transform view = camera.transform;
            Vector3 start = view.position;
            Quaternion rotation = view.rotation;
            float fov = camera.fieldOfView;

            for (float elapsed = 0; elapsed < duration; elapsed += Time.unscaledDeltaTime)
            {
                float t = elapsed / duration;
                float approach = Mathf.SmoothStep(0, 1, t / 0.26f);
                float zoom = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.5f, 0.92f, t));
                openCase.SampleAnimation(gameObject, Mathf.InverseLerp(0.1f, 1f, t) * openCase.length);

                // Frame the entire hinge swing, then track the moving hub during ejection.
                Vector3 focus = Vector3.Lerp(transform.position, disc.position, zoom);
                float distance = Mathf.Lerp(11.5f, DiscDistance, zoom) * transform.lossyScale.x;
                view.SetPositionAndRotation(
                    Vector3.Lerp(start, focus - transform.forward * distance, approach),
                    Quaternion.Slerp(rotation, transform.rotation, approach));
                camera.fieldOfView = Mathf.Lerp(fov, Mathf.Lerp(39f, DiscFov, zoom), approach);
                hud.alpha = 1f - Mathf.SmoothStep(0, 1, t / 0.12f);
                yield return null;
            }

            openCase.SampleAnimation(gameObject, openCase.length);
            SampleDive(camera, 0f);
        }

        public IEnumerator DiveThroughDisc(Camera camera)
        {
            for (float elapsed = 0; elapsed < diveDuration; elapsed += Time.unscaledDeltaTime)
            {
                SampleDive(camera, elapsed / diveDuration);
                yield return null;
            }
            SampleDive(camera, 1f);
        }

        private void SampleDive(Camera camera, float t)
        {
            // Align to the disc normal without inheriting its spin. Keep the hole on the optical axis.
            float align = Mathf.SmoothStep(0f, 1f, t * 2f);
            Quaternion face = Quaternion.LookRotation(disc.forward, transform.up);
            Quaternion rotation = Quaternion.Slerp(transform.rotation, face, align)
                                  * Quaternion.AngleAxis(-14f * t * t, Vector3.forward);
            float scale = disc.lossyScale.x;
            float distance = DiscDistance * (1f - t * t) / (1f + 3f * t * t) - 0.05f * t * t;
            camera.transform.SetPositionAndRotation(
                disc.position - rotation * Vector3.forward * (distance * scale), rotation);
            camera.fieldOfView = Mathf.Lerp(DiscFov, 52f, t * t);

            // Once the disc covers all four corners, keep the tray out of the opening.
            float halfHeight = distance * Mathf.Tan(camera.fieldOfView * Mathf.Deg2Rad * 0.5f);
            if (halfHeight * Mathf.Sqrt(1f + camera.aspect * camera.aspect) < 1.9f)
            {
                camera.nearClipPlane = 0.02f * scale;
                camera.farClipPlane = (distance + 0.5f) * scale;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Color.black;
            }
        }
    }
}
