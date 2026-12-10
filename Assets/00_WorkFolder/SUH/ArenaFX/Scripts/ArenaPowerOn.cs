using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

namespace _00_WorkFolder.SUH.ArenaFX.Scripts
{
    public sealed class ArenaPowerOn : MonoBehaviour
    {
        [SerializeField] private Shader[] _glowShaders;
        [SerializeField] private float _blackoutTime = 1f;
        [SerializeField] private float _flashTime = 3f;
        [SerializeField] private AnimationCurve _flashCurve = new(new Keyframe(0f, 1f, 0f, -2f), new Keyframe(1f, 0f, 0f, 0f));

        private readonly List<Light> _lights = new();
        private readonly List<Renderer> _glows = new();
        private Volume _flashVolume;
        private SphericalHarmonicsL2 _ambientProbe;
        private Color _ambientColor;
        private Color _fogColor;
        private float _reflectionIntensity;

        private void Start()
        {
            _flashVolume = GetComponent<Volume>();
            PowerOnAsync(destroyCancellationToken).Forget();
        }

        private async UniTaskVoid PowerOnAsync(CancellationToken token)
        {
            try
            {
                CutPower();
                await UniTask.Delay(TimeSpan.FromSeconds(_blackoutTime), cancellationToken: token);
            }
            finally
            {
                RestorePower();
            }

            await FlashAsync(token);
        }

        private void CutPower()
        {
            _ambientProbe = RenderSettings.ambientProbe;
            _ambientColor = RenderSettings.ambientLight;
            _fogColor = RenderSettings.fogColor;
            _reflectionIntensity = RenderSettings.reflectionIntensity;
            RenderSettings.ambientProbe = new SphericalHarmonicsL2();
            RenderSettings.ambientLight = Color.black;
            RenderSettings.fogColor = Color.black;
            RenderSettings.reflectionIntensity = 0f;

            foreach (Light lamp in FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (!lamp.enabled) continue;
                lamp.enabled = false;
                _lights.Add(lamp);
            }

            foreach (Renderer glow in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (!IsGlow(glow)) continue;
                glow.enabled = false;
                _glows.Add(glow);
            }
        }

        private void RestorePower()
        {
            RenderSettings.ambientProbe = _ambientProbe;
            RenderSettings.ambientLight = _ambientColor;
            RenderSettings.fogColor = _fogColor;
            RenderSettings.reflectionIntensity = _reflectionIntensity;
            foreach (Light lamp in _lights)
                if (lamp != null) lamp.enabled = true;
            foreach (Renderer glow in _glows)
                if (glow != null) glow.enabled = true;
        }

        private bool IsGlow(Renderer glow)
        {
            Material material = glow.sharedMaterial;
            return glow.enabled && material != null && Array.IndexOf(_glowShaders, material.shader) >= 0;
        }

        private async UniTask FlashAsync(CancellationToken token)
        {
            float duration = Mathf.Max(_flashTime, .01f);
            for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
            {
                _flashVolume.weight = _flashCurve.Evaluate(elapsed / duration);
                await UniTask.Yield(PlayerLoopTiming.Update, token);
            }

            _flashVolume.weight = 0f;
        }
    }
}
