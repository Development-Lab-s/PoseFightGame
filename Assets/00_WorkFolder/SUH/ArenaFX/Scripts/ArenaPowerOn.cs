using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

namespace PoseFight.ArenaFX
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
        private Color _ambientColor;
        private Color _fogColor;
        private float _reflectionIntensity;

        private void Start()
        {
            _flashVolume = GetComponent<Volume>();
            PowerOnAsync(this.GetCancellationTokenOnDestroy()).Forget();
        }

        private async UniTaskVoid PowerOnAsync(CancellationToken token)
        {
            CutPower();
            await UniTask.Delay(TimeSpan.FromSeconds(_blackoutTime), cancellationToken: token);
            RestorePower();
            await FlashAsync(token);
        }

        private void CutPower()
        {
            foreach (Light lamp in FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (!lamp.enabled) continue;
                lamp.enabled = false;
                _lights.Add(lamp);
            }

            foreach (Renderer glow in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (!glow.enabled || Array.IndexOf(_glowShaders, glow.sharedMaterial.shader) < 0) continue;
                glow.enabled = false;
                _glows.Add(glow);
            }

            _ambientColor = RenderSettings.ambientLight;
            _fogColor = RenderSettings.fogColor;
            _reflectionIntensity = RenderSettings.reflectionIntensity;
            RenderSettings.ambientLight = Color.black;
            RenderSettings.fogColor = Color.black;
            RenderSettings.reflectionIntensity = 0f;
        }

        private void RestorePower()
        {
            foreach (Light lamp in _lights) lamp.enabled = true;
            foreach (Renderer glow in _glows) glow.enabled = true;
            RenderSettings.ambientLight = _ambientColor;
            RenderSettings.fogColor = _fogColor;
            RenderSettings.reflectionIntensity = _reflectionIntensity;
        }

        private async UniTask FlashAsync(CancellationToken token)
        {
            float duration = Mathf.Max(_flashTime, 0.01f);
            for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
            {
                _flashVolume.weight = _flashCurve.Evaluate(elapsed / duration);
                await UniTask.Yield(PlayerLoopTiming.Update, token);
            }
            _flashVolume.weight = 0f;
        }
    }
}
