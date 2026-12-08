using System.Collections.Generic;
using _00_WorkFolder.SUH.ArenaFX.Scripts.Data;
using _00_WorkFolder.SUH.ArenaShow.Scripts;
using UnityEngine;

namespace _00_WorkFolder.SUH.ArenaFX.Scripts
{
    public sealed class CrowdSweepLights : MonoBehaviour, IShowResettable
    {
        private const string HeadPrefix = "Sweep Head";
        private const string FlarePrefix = "Flare";
        private const float DipTime = .45f;
        private const float RingSharpness = 2.2f;
        private const float RingFlash = .8f;
        private const float RingRadius = 1.5f;
        private const float TargetRadius = .8f;
        private const int CircleSteps = 64;

        [SerializeField] private SweepLightsSO data;
        [SerializeField] private int count = 12;
        [SerializeField] private float rigRadius = 16f;
        [SerializeField] private float rigHeight = 34f;
        [SerializeField] private Vector3 arenaCenter;
        [SerializeField] private float standsMinRadius = 24f;
        [SerializeField] private float standsMaxRadius = 80f;
        [SerializeField] private Vector2 standsHeight = new(1.5f, 18f);
        [SerializeField] private List<LightFixture> fixtures = new();

        private float[] _baseIntensities;
        private Transform _focusTarget;
        private SweepPattern _pattern;
        private float _time;
        private float _focusStart = -1f;
        private float _focusUntil = -1f;
        private float _changedAt = -10f;
        private int _sequenceIndex = -1;

        private void OnEnable() => CaptureBase();

        private void OnDisable()
        {
            for (int i = 0; i < fixtures.Count; i++) SetLevel(i, 1f, 1f);
        }

        private void Update()
        {
            float now = Time.time;
            float dt = Time.deltaTime;
            _time += dt;

            SweepPattern pattern = PickPattern(now);
            bool ring = pattern == SweepPattern.Ring;
            bool onTarget = ring && _focusTarget != null;
            float aim = 1f - Mathf.Exp(-data.aimSharpness * (ring ? RingSharpness : 1f) * dt);
            float flash = ring && !onTarget ? 1f + RingFlash * Mathf.Exp(-(now - _focusStart) * 3f) : 1f;
            float level = Dip(now) * flash;
            float lightScale = onTarget ? data.focusIntensity : 1f;
            float beamScale = onTarget ? data.focusBeam : 1f;
            for (int i = 0; i < fixtures.Count; i++)
            {
                Aim(fixtures[i].head, TargetFor(pattern, i, _time), aim);
                float shimmer = (1f + data.shimmer * Mathf.Sin(_time * 9f + i * 1.7f)) * level;
                SetLevel(i, shimmer * lightScale, shimmer * beamScale);
            }
        }

        public void FocusRing(float seconds) => Focus(null, seconds);

        public void FocusOn(Transform target) => Focus(target, data.focusSeconds);

        public void ResetShow()
        {
            _focusTarget = null;
            _focusUntil = -1f;
        }

        private void Focus(Transform target, float seconds)
        {
            _focusTarget = target;
            _focusStart = Time.time;
            _focusUntil = _focusStart + Mathf.Max(0f, seconds);
        }

        private void CaptureBase()
        {
            _baseIntensities = new float[fixtures.Count];
            for (int i = 0; i < fixtures.Count; i++) _baseIntensities[i] = fixtures[i].light.intensity;
        }

        private void SetLevel(int index, float light, float beam)
        {
            LightFixture fixture = fixtures[index];
            fixture.light.intensity = _baseIntensities[index] * light;
            fixture.beam.Multiplier = beam;
        }

        private SweepPattern PickPattern(float now)
        {
            SweepPattern pattern = now < _focusUntil ? SweepPattern.Ring : Sequence(now);
            if (pattern != _pattern && pattern == SweepPattern.Ring) _changedAt = now;
            _pattern = pattern;
            return pattern;
        }

        private SweepPattern Sequence(float now)
        {
            SweepPattern[] sequence = data.sequence;
            int index = Mathf.FloorToInt(_time / Mathf.Max(.5f, data.patternDuration)) % sequence.Length;
            if (index != _sequenceIndex && _sequenceIndex >= 0) _changedAt = now;
            _sequenceIndex = index;
            return sequence[index];
        }

        private float Dip(float now)
        {
            float since = now - _changedAt;
            return since < DipTime ? 1f - data.changeDip * Mathf.Sin(Mathf.Clamp01(since / DipTime) * Mathf.PI) : 1f;
        }

        private Vector3 TargetFor(SweepPattern pattern, int index, float time)
        {
            Vector3 center = transform.TransformPoint(arenaCenter);
            float angle = (index + .5f) / fixtures.Count * Mathf.PI * 2f;
            if (pattern == SweepPattern.Ring) return RingTarget(center, angle + time * 1.5f);

            float speed = data.sweepSpeed;
            float azimuth;
            float depth;
            switch (pattern)
            {
                case SweepPattern.Cross:
                    azimuth = angle + Mathf.PI * ((index & 1) == 0 ? .8f : -.8f) + Mathf.Sin(time * speed * .8f) * .45f;
                    depth = .5f + .5f * Mathf.Sin(time * speed * 1.3f + index * .6f);
                    break;
                case SweepPattern.Scatter:
                    azimuth = angle + (Mathf.PerlinNoise(time * .22f, index * 3.17f) - .5f) * Mathf.PI * 1.4f;
                    depth = Mathf.PerlinNoise(index * 1.73f + 11f, time * .3f);
                    break;
                default:
                    azimuth = angle + Mathf.Sin(time * speed + index * .35f) * data.sweepArc * Mathf.Deg2Rad;
                    depth = .5f + .5f * Mathf.Sin(time * speed * .63f + index * .9f);
                    break;
            }

            depth = Mathf.Clamp01(depth);
            float radius = Mathf.Lerp(standsMinRadius, standsMaxRadius, depth);
            float height = Mathf.Lerp(standsHeight.x, standsHeight.y, depth);
            return center + new Vector3(Mathf.Cos(azimuth) * radius, height, Mathf.Sin(azimuth) * radius);
        }

        private Vector3 RingTarget(Vector3 center, float angle)
        {
            Vector3 spin = new(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            if (_focusTarget != null) return _focusTarget.position + spin * TargetRadius;
            return center + spin * RingRadius + Vector3.up * data.ringTargetHeight;
        }

        [ContextMenu("Rebuild Fixtures")]
        private void RebuildFixtures()
        {
            FixtureFactory.DestroyChildren(transform, HeadPrefix);
            fixtures.Clear();
            for (int i = 0; i < count; i++) fixtures.Add(CreateFixture(i));
            for (int i = 0; i < fixtures.Count; i++)
            {
                Transform head = fixtures[i].head;
                head.rotation = Quaternion.LookRotation(TargetFor(SweepPattern.Sweep, i, 0f) - head.position, Vector3.up);
            }

            CaptureBase();
        }

        [ContextMenu("Rebuild Flares")]
        private void RebuildFlares()
        {
            foreach (LightFixture fixture in fixtures) AddFlares(fixture.head);
        }

        private LightFixture CreateFixture(int index)
        {
            float angle = (index + .5f) / count * Mathf.PI * 2f;
            bool accent = data.accentEvery > 0 && index % data.accentEvery == data.accentEvery - 1;
            Color tint = accent ? data.accentColor : data.color;
            GameObject head = new($"{HeadPrefix} {index + 1}");
            head.transform.SetParent(transform, false);
            head.transform.localPosition = arenaCenter + new Vector3(Mathf.Cos(angle) * rigRadius, rigHeight, Mathf.Sin(angle) * rigRadius);

            Light spot = FixtureFactory.AddSpot(head, tint, data.lightIntensity, data.lightRange, data.spotAngle * 1.6f, data.spotAngle * .6f, LightShadows.None);
            ArenaLightBeam beam = FixtureFactory.AddBeam(head.transform, data.beamMaterial);
            beam.Shape(data.beamLength, .3f, Mathf.Tan(data.spotAngle * .5f * Mathf.Deg2Rad) * data.beamLength, 24, 6);
            beam.Tint(tint, data.beamIntensity);
            AddFlares(head.transform);
            return new LightFixture { head = head.transform, light = spot, beam = beam };
        }

        private void AddFlares(Transform head)
        {
            FixtureFactory.DestroyChildren(head, FlarePrefix);
            FixtureFactory.AddFlare(head, "Flare Star", data.starFlareMaterial, Vector2.one * data.starSize);
            FixtureFactory.AddFlare(head, "Flare Streak", data.streakFlareMaterial, data.streakSize);
        }

        private static void Aim(Transform head, Vector3 target, float rate)
        {
            Vector3 direction = target - head.position;
            if (direction.sqrMagnitude < 1e-4f) return;
            head.rotation = Quaternion.Slerp(head.rotation, Quaternion.LookRotation(direction, Vector3.up), rate);
        }

        private void OnDrawGizmosSelected()
        {
            Vector3 center = transform.TransformPoint(arenaCenter);
            Gizmos.color = new Color(.3f, .6f, 1f, .8f);
            DrawCircle(center + Vector3.up * rigHeight, rigRadius);
            Gizmos.color = new Color(.3f, .6f, 1f, .4f);
            DrawCircle(center + Vector3.up * standsHeight.x, standsMinRadius);
            DrawCircle(center + Vector3.up * standsHeight.y, standsMaxRadius);
        }

        private static void DrawCircle(Vector3 center, float radius)
        {
            Vector3 prev = center + Vector3.right * radius;
            for (int i = 1; i <= CircleSteps; i++)
            {
                float angle = i / (float)CircleSteps * Mathf.PI * 2f;
                Vector3 point = center + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
                Gizmos.DrawLine(prev, point);
                prev = point;
            }
        }
    }
}
