using System;
using _00_WorkFolder.SUH.ArenaShow.Scripts.Data;
using UnityEngine;

namespace _00_WorkFolder.SUH.ArenaShow.Scripts
{
    public sealed class WalkoutGate : MonoBehaviour, IShowResettable
    {
        private const float StrobeDuty = .28f;
        private const float StrobeSkip = .2f;
        private const float StrobeLedFloor = .35f;

        private static readonly int ColorId = Shader.PropertyToID("_Color");

        [SerializeField] private WalkoutGateSO data;
        [SerializeField] private Renderer[] leds = Array.Empty<Renderer>();
        [SerializeField] private Color ledColor = new(.35f, .6f, 1f);
        [SerializeField] private Light[] strobeLights = Array.Empty<Light>();
        [SerializeField] private Light backLight;

        private MaterialPropertyBlock _block;
        private float _backIntensity;
        private float _strobeUntil = -1f;
        private bool _flashing;
        private bool _boosted;

        private void Awake()
        {
            _block = new MaterialPropertyBlock();
            _backIntensity = backLight.intensity;
            SetFlash(false);
        }

        private void Update()
        {
            float time = Time.time;
            bool strobing = time < _strobeUntil;
            bool flash = strobing && Mathf.Repeat(time * data.strobeRate, 1f) < StrobeDuty && Mathf.PerlinNoise(time * 3f, .7f) > StrobeSkip;
            UpdateLeds(time, strobing, flash);
            if (flash != _flashing) SetFlash(flash);
            if (strobing != _boosted) SetBoost(strobing);
        }

        public void Strobe(float seconds) => _strobeUntil = Time.time + seconds;

        public void StopStrobe() => _strobeUntil = -1f;

        public void ResetShow() => StopStrobe();

        private void UpdateLeds(float time, bool strobing, bool flash)
        {
            float pulse = 1f - data.pulseAmount * .5f * (1f + Mathf.Sin(time * Mathf.PI * 2f * data.pulseSpeed));
            for (int i = 0; i < leds.Length; i++)
            {
                float chase = pulse * (.85f + .15f * Mathf.Sin(time * 2.3f + i * .9f));
                float level = strobing ? (flash ? data.strobeLedBoost : StrobeLedFloor) : chase;
                _block.SetColor(ColorId, ledColor * (data.ledIntensity * level));
                leds[i].SetPropertyBlock(_block);
            }
        }

        private void SetFlash(bool flash)
        {
            _flashing = flash;
            foreach (Light strobe in strobeLights) strobe.enabled = flash;
        }

        private void SetBoost(bool boost)
        {
            _boosted = boost;
            backLight.intensity = _backIntensity * (boost ? data.backLightBoost : 1f);
        }
    }
}
