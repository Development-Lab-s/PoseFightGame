using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace PoseFight.ArenaFX
{
    /// <summary>
    /// Drives the arena light rigs at runtime for a tense mood:
    /// slow searching sweeps, breathing intensity, rare power flickers, and heartbeat pulses on accent rigs.
    /// Only runs in play mode; the scene keeps the authored rest pose.
    /// </summary>
    public class ArenaTensionDirector : MonoBehaviour
    {
        [Serializable]
        public class Rig
        {
            public string label;
            [Tooltip("Rotated for the sweep. Usually the spot light's transform (beam is its child).")]
            public Transform pivot;
            public Light light;
            public ArenaLightBeam beam;
            [Tooltip("Sweep amplitude in degrees (x = yaw, y = pitch).")]
            public Vector2 sweepAngles = new Vector2(8f, 4f);
            public float sweepSpeed = 0.12f;
            [Tooltip("Pulse with the heartbeat instead of breathing/flickering.")]
            public bool heartbeat;

            [NonSerialized] public Quaternion baseRotation;
            [NonSerialized] public float baseIntensity;
            [NonSerialized] public float seed;
        }

        public Rig[] rigs = Array.Empty<Rig>();

        [Header("Breathing")]
        public float breathSpeed = 0.25f;
        [Range(0f, 1f)] public float breathAmount = 0.12f;

        [Header("Heartbeat (accent rigs)")]
        public float heartbeatBpm = 68f;
        [Range(0f, 1f)] public float heartbeatFloor = 0.25f;

        [Header("Power flicker")]
        [Tooltip("Average flickers per minute (0 = off).")]
        public float flickersPerMinute = 5f;
        [Range(0f, 1f)] public float flickerDepth = 0.65f;
        public float flickerDuration = 0.3f;

        bool _captured;
        float _flickerStart = -10f;
        float _nextFlicker;

        void OnEnable()
        {
            Capture();
            ScheduleFlicker(Time.time);
        }

        void OnDisable() => Restore();

        void Capture()
        {
            foreach (Rig rig in rigs)
            {
                if (rig == null) continue;
                if (rig.pivot != null) rig.baseRotation = rig.pivot.localRotation;
                if (rig.light != null) rig.baseIntensity = rig.light.intensity;
                rig.seed = Random.Range(0f, 100f);
            }
            _captured = true;
        }

        void Restore()
        {
            if (!_captured) return;
            foreach (Rig rig in rigs)
            {
                if (rig == null) continue;
                if (rig.pivot != null) rig.pivot.localRotation = rig.baseRotation;
                if (rig.light != null) rig.light.intensity = rig.baseIntensity;
                if (rig.beam != null) rig.beam.runtimeMultiplier = 1f;
            }
            _captured = false;
        }

        void ScheduleFlicker(float now)
        {
            if (flickersPerMinute <= 0f) { _nextFlicker = float.MaxValue; return; }
            float mean = 60f / flickersPerMinute;
            _nextFlicker = now + Random.Range(0.4f, 1.6f) * mean;
        }

        void Update()
        {
            float t = Time.time;

            float breath = 1f + breathAmount * Mathf.Sin(t * breathSpeed * Mathf.PI * 2f);

            if (t >= _nextFlicker)
            {
                _flickerStart = t;
                ScheduleFlicker(t);
            }
            float flicker = 1f;
            float sinceFlicker = t - _flickerStart;
            if (sinceFlicker < flickerDuration)
            {
                // Choppy on/off stutter during the flicker window.
                bool off = Mathf.PerlinNoise(t * 35f, 7.3f) > 0.45f;
                flicker = off ? 1f - flickerDepth : 1f - flickerDepth * 0.25f;
            }

            float beat = Heartbeat(t);

            foreach (Rig rig in rigs)
            {
                if (rig == null) continue;

                if (rig.pivot != null)
                {
                    float st = t * rig.sweepSpeed;
                    float yaw = (Mathf.PerlinNoise(st, rig.seed) - 0.5f) * 2f * rig.sweepAngles.x;
                    float pitch = (Mathf.PerlinNoise(rig.seed, st) - 0.5f) * 2f * rig.sweepAngles.y;
                    rig.pivot.localRotation = rig.baseRotation * Quaternion.Euler(pitch, yaw, 0f);
                }

                float m = rig.heartbeat
                    ? Mathf.Lerp(heartbeatFloor, 1f, beat)
                    : breath * flicker;

                if (rig.light != null) rig.light.intensity = rig.baseIntensity * m;
                if (rig.beam != null) rig.beam.runtimeMultiplier = m;
            }
        }

        // "Lub-dub": a strong beat followed by a softer one, then rest.
        float Heartbeat(float t)
        {
            float period = 60f / Mathf.Max(heartbeatBpm, 1f);
            float ph = (t % period) / period;
            float lub = Mathf.Exp(-Mathf.Pow((ph - 0.06f) / 0.045f, 2f));
            float dub = 0.65f * Mathf.Exp(-Mathf.Pow((ph - 0.24f) / 0.05f, 2f));
            return Mathf.Clamp01(lub + dub);
        }
    }
}
