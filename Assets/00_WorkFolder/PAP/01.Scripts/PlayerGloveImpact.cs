using UnityEngine;

namespace _00_WorkFolder.PAP._01.Scripts
{
    [RequireComponent(typeof(ParticleSystem))]
    public sealed class PlayerGloveImpact : MonoBehaviour
    {
        [SerializeField] private Camera view;
        [SerializeField] private Transform leftHand;
        [SerializeField] private Transform rightHand;
        [SerializeField] private PlayerHitCameraRecoil cameraRecoil;
        [SerializeField, Min(0f)] private float gloveSurfaceOffset = .14f;

        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
        private static readonly Color32 PaleFleck = new Color32(255, 245, 222, 255);
        private static readonly Color32 AmberFleck = new Color32(255, 183, 111, 255);
        private static readonly Color32 RustFleck = new Color32(217, 60, 35, 255);

        private readonly System.Random sprayRandom = new System.Random();
        private ParticleSystem particles;

        private void Awake()
        {
            particles = GetComponent<ParticleSystem>();
            particles.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = particles.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = .35f;
            main.maxParticles = 160;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Local;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            main.startSize3D = false;
            main.gravityModifier = .48f;

            var emission = particles.emission;
            emission.enabled = false;
            var shape = particles.shape;
            shape.enabled = false;

            var lifetimeColor = particles.colorOverLifetime;
            lifetimeColor.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(.95f, .34f), new GradientAlphaKey(0f, 1f) });
            lifetimeColor.color = new ParticleSystem.MinMaxGradient(fade);

            var lifetimeSize = particles.sizeOverLifetime;
            lifetimeSize.enabled = true;
            lifetimeSize.size = new ParticleSystem.MinMaxCurve(1f,
                AnimationCurve.EaseInOut(0f, 1f, 1f, .24f));

            var renderer = GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = .018f;
            renderer.lengthScale = 1.15f;
            renderer.maxParticleSize = .05f;

            // Keep the existing URP particle material and remove its glow for these small flecks.
            var properties = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(properties);
            properties.SetColor(EmissionColor, Color.black);
            renderer.SetPropertyBlock(properties);
        }

        public void PlayPlayerHit(int damageTaken)
        {
            if (!isActiveAndEnabled || damageTaken <= 0 || view == null) return;

            Transform viewTransform = view.transform;
            Transform hand = GetContactHand(viewTransform.position);
            if (hand == null) return;

            Vector3 contact = hand.position + (viewTransform.position - hand.position).normalized * gloveSurfaceOffset;
            Vector3 localHit = viewTransform.InverseTransformPoint(contact);
            if (localHit.z <= view.nearClipPlane) return;

            if (cameraRecoil != null) cameraRecoil.PlayFromHit(damageTaken, localHit);
            if (!particles.isPlaying) particles.Play(false);

            float strength = Mathf.InverseLerp(1, 7, damageTaken);
            // Mostly pale flecks, with a handful of faster warm streaks at contact.
            EmitSpray(contact, viewTransform, Mathf.RoundToInt(Mathf.Lerp(16f, 29f, strength)), false);
            EmitSpray(contact, viewTransform, Mathf.RoundToInt(Mathf.Lerp(4f, 7f, strength)), true);
        }

        private Transform GetContactHand(Vector3 viewPosition)
        {
            if (leftHand == null) return rightHand;
            if (rightHand == null) return leftHand;
            return (leftHand.position - viewPosition).sqrMagnitude <= (rightHand.position - viewPosition).sqrMagnitude
                ? leftHand : rightHand;
        }

        private void EmitSpray(Vector3 contact, Transform viewTransform, int count, bool streaks)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = (i + Range(0f, .85f)) * (2f * Mathf.PI / count);
                Vector3 radial = viewTransform.right * Mathf.Cos(angle) + viewTransform.up * Mathf.Sin(angle);
                Vector3 direction = (radial + viewTransform.up * .21f + viewTransform.forward * Range(-.19f, .31f)).normalized;
                float speed = streaks ? Range(2.5f, 4.6f) : Range(.52f, 1.9f);
                var particle = new ParticleSystem.EmitParams
                {
                    position = contact + radial * Range(.009f, .070f),
                    velocity = direction * speed,
                    startSize = streaks ? Range(.015f, .028f) : Range(.008f, .024f),
                    startLifetime = streaks ? Range(.085f, .16f) : Range(.16f, .31f),
                    startColor = streaks ? (i % 3 == 0 ? RustFleck : AmberFleck) : PaleFleck
                };
                particles.Emit(particle, 1);
            }
        }

        private float Range(float min, float max) => Mathf.Lerp(min, max, (float)sprayRandom.NextDouble());
    }
}
