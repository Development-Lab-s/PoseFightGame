using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace _00_WorkFolder.SUH.ArenaFX.Scripts
{
    public sealed class ArenaTensionDirector : MonoBehaviour
    {
        [Serializable]
        public sealed class Rig
        {
            public string label;
            public Transform pivot;
            public Light light;
            public ArenaLightBeam beam;
            public Vector2 sweepAngles = new(8f, 4f);
            public float sweepSpeed = .12f;
            public bool heartbeat;
        }

        private const float FlickerNoise = 35f;
        private const float FlickerOffChance = .45f;
        private const float FlickerSoftDepth = .25f;

        [SerializeField] private Rig[] rigs = Array.Empty<Rig>();
        [SerializeField] private float breathSpeed = .25f;
        [SerializeField] private float breathAmount = .12f;
        [SerializeField] private float heartbeatBpm = 68f;
        [SerializeField] private float heartbeatFloor = .25f;
        [SerializeField] private float flickersPerMinute = 5f;
        [SerializeField] private float flickerDepth = .65f;
        [SerializeField] private float flickerDuration = .3f;

        private Quaternion[] _baseRotations;
        private float[] _baseIntensities;
        private float[] _seeds;
        private float _flickerStart = -10f;
        private float _nextFlicker;

        private void OnEnable()
        {
            _baseRotations = Array.ConvertAll(rigs, rig => rig.pivot.localRotation);
            _baseIntensities = Array.ConvertAll(rigs, rig => rig.light.intensity);
            _seeds = Array.ConvertAll(rigs, _ => Random.Range(0f, 100f));
            ScheduleFlicker(Time.time);
        }

        private void OnDisable()
        {
            for (int i = 0; i < rigs.Length; i++) Apply(i, _baseRotations[i], 1f);
        }

        private void Update()
        {
            float time = Time.time;
            if (time >= _nextFlicker)
            {
                _flickerStart = time;
                ScheduleFlicker(time);
            }

            float mood = Breath(time) * Flicker(time);
            float beat = Mathf.Lerp(heartbeatFloor, 1f, Heartbeat(time));
            for (int i = 0; i < rigs.Length; i++)
            {
                Rig rig = rigs[i];
                float sweep = time * rig.sweepSpeed;
                float yaw = (Mathf.PerlinNoise(sweep, _seeds[i]) - .5f) * 2f * rig.sweepAngles.x;
                float pitch = (Mathf.PerlinNoise(_seeds[i], sweep) - .5f) * 2f * rig.sweepAngles.y;
                Apply(i, _baseRotations[i] * Quaternion.Euler(pitch, yaw, 0f), rig.heartbeat ? beat : mood);
            }
        }

        private void Apply(int index, Quaternion rotation, float level)
        {
            Rig rig = rigs[index];
            rig.pivot.localRotation = rotation;
            rig.light.intensity = _baseIntensities[index] * level;
            rig.beam.Multiplier = level;
        }

        private void ScheduleFlicker(float now) =>
            _nextFlicker = flickersPerMinute > 0f ? now + Random.Range(.4f, 1.6f) * 60f / flickersPerMinute : float.MaxValue;

        private float Breath(float time) => 1f + breathAmount * Mathf.Sin(time * breathSpeed * Mathf.PI * 2f);

        private float Flicker(float time)
        {
            if (time - _flickerStart >= flickerDuration) return 1f;
            bool off = Mathf.PerlinNoise(time * FlickerNoise, 7.3f) > FlickerOffChance;
            return 1f - flickerDepth * (off ? 1f : FlickerSoftDepth);
        }

        private float Heartbeat(float time)
        {
            float period = 60f / Mathf.Max(heartbeatBpm, 1f);
            float phase = time % period / period;
            float lub = Mathf.Exp(-Mathf.Pow((phase - .06f) / .045f, 2f));
            float dub = .65f * Mathf.Exp(-Mathf.Pow((phase - .24f) / .05f, 2f));
            return Mathf.Clamp01(lub + dub);
        }
    }
}
