using UnityEngine;

namespace PoseFight.ArenaShow
{
    /// <summary>
    /// 선수 입장 게이트(관중석 위 통로 입구) 연출.
    /// 평소에는 LED 가 천천히 숨 쉬듯 밝아졌다 어두워지고, Strobe(초) 를 부르면 스트로브가 번쩍인다.
    /// LED 머티리얼은 PoseFight/Show Additive (색 속성 _Color).
    /// </summary>
    public class WalkoutGate : MonoBehaviour
    {
        [Header("LED")]
        public Renderer[] leds = new Renderer[0];
        [ColorUsage(false, true)] public Color ledColor = new Color(0.35f, 0.6f, 1f) * 2f;
        public float pulseSpeed = 0.5f;
        [Range(0f, 1f)] public float pulseAmount = 0.35f;

        [Header("스트로브")]
        public Light[] strobeLights = new Light[0];
        [Tooltip("초당 번쩍임 횟수")]
        public float strobeRate = 8f;
        [Tooltip("스트로브 중 LED 밝기 배율")]
        public float strobeLedBoost = 2.2f;

        [Header("역광")]
        public Light backLight;
        [Tooltip("입장 순간 역광을 이만큼 더 밝게")]
        public float backLightBoost = 1.6f;

        static readonly int ColorId = Shader.PropertyToID("_Color");
        MaterialPropertyBlock _mpb;
        float[] _strobeBase;
        float _backBase;
        float _strobeUntil = -1f;

        void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            _strobeBase = new float[strobeLights.Length];
            for (int i = 0; i < strobeLights.Length; i++)
            {
                if (strobeLights[i] == null) continue;
                _strobeBase[i] = strobeLights[i].intensity;
                strobeLights[i].enabled = false;
            }
            if (backLight != null) _backBase = backLight.intensity;
        }

        public void Strobe(float seconds) => _strobeUntil = Time.time + seconds;

        public void StopStrobe() => _strobeUntil = -1f;

        public bool IsStrobing => Time.time < _strobeUntil;

        void Update()
        {
            float t = Time.time;
            bool strobing = t < _strobeUntil;
            // 빠르게 켜졌다 꺼짐. 약간 불규칙하게
            bool on = strobing && Mathf.Repeat(t * strobeRate, 1f) < 0.28f && Mathf.PerlinNoise(t * 3f, 0.7f) > 0.2f;

            float pulse = 1f - pulseAmount * 0.5f * (1f + Mathf.Sin(t * Mathf.PI * 2f * pulseSpeed));
            for (int i = 0; i < leds.Length; i++)
            {
                Renderer r = leds[i];
                if (r == null) continue;
                // LED 띠마다 위상을 달리해 흐르는 느낌
                float chase = strobing ? (on ? strobeLedBoost : 0.35f) : pulse * (0.85f + 0.15f * Mathf.Sin(t * 2.3f + i * 0.9f));
                _mpb.SetColor(ColorId, ledColor * chase);
                r.SetPropertyBlock(_mpb);
            }

            for (int i = 0; i < strobeLights.Length; i++)
            {
                Light l = strobeLights[i];
                if (l == null) continue;
                l.enabled = on;
                l.intensity = _strobeBase[i];
            }

            if (backLight != null) backLight.intensity = _backBase * (strobing ? backLightBoost : 1f);
        }
    }
}
