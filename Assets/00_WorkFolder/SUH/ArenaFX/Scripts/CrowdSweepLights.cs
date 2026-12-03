using System;
using System.Collections.Generic;
using UnityEngine;

namespace PoseFight.ArenaFX
{
    /// <summary>
    /// 링 위 트러스에 달린 무빙 라이트(파란 스포트라이트)가 관중석을 계속 훑는 연출.
    /// - 인스펙터 우클릭(⋮) 메뉴 "Rebuild Fixtures"로 조명 헤드를 다시 만든다 (개수/높이/반경 바꾼 뒤 실행).
    /// - 플레이 중에는 Sweep → Cross → Scatter 패턴을 돌아가며 관중석을 비춘다.
    /// - FocusRing(초)를 호출하면 모든 빔이 잠깐 링 중앙으로 모인다 (예: "FIGHT!" 순간).
    /// </summary>
    public class CrowdSweepLights : MonoBehaviour
    {
        public enum Pattern { Sweep, Cross, Scatter, Ring }

        [Serializable]
        public class Fixture
        {
            public Transform head;
            public Light light;
            public ArenaLightBeam beam;
            [NonSerialized] public float baseIntensity;
            [NonSerialized] public float baseBeam;
        }

        [Header("조명 헤드 배치 (바꾼 뒤 ⋮ > Rebuild Fixtures)")]
        [Range(2, 32)] public int count = 12;
        [Tooltip("링 중앙 기준 헤드가 놓일 원의 반지름(m)")]
        public float rigRadius = 16f;
        [Tooltip("헤드 높이(m)")]
        public float rigHeight = 34f;
        public Material beamMaterial;

        [Header("색 / 밝기")]
        [ColorUsage(false, true)] public Color color = new Color(0.22f, 0.45f, 1f);
        [Tooltip("N개마다 하나씩 이 색을 사용 (0 = 사용 안 함)")]
        public int accentEvery = 0;
        [ColorUsage(false, true)] public Color accentColor = new Color(0.55f, 0.85f, 1f);
        public float lightIntensity = 9000f;
        public float lightRange = 140f;
        [Range(1f, 30f)] public float spotAngle = 7f;
        public float beamIntensity = 1.6f;
        public float beamLength = 100f;

        [Header("플레어 (빛 이미지, 바꾼 뒤 ⋮ > Rebuild Flares)")]
        public Material starFlareMaterial;
        public Material streakFlareMaterial;
        public float starSize = 2.4f;
        public Vector2 streakSize = new Vector2(10f, 2.5f);

        [Header("관중석 영역 (빔이 겨누는 곳)")]
        public Vector3 arenaCenter = Vector3.zero;
        [Tooltip("관중석 가장 앞줄까지의 거리(m)")]
        public float standsMinRadius = 24f;
        [Tooltip("관중석 가장 뒷줄까지의 거리(m)")]
        public float standsMaxRadius = 80f;
        [Tooltip("앞줄 / 뒷줄 높이(m). 사이는 보간")]
        public Vector2 standsHeight = new Vector2(1.5f, 18f);
        [Tooltip("Ring 패턴(FocusRing)일 때 겨누는 높이")]
        public float ringTargetHeight = 3f;

        [Header("움직임")]
        public Pattern[] sequence = { Pattern.Sweep, Pattern.Cross, Pattern.Scatter };
        [Tooltip("패턴 하나가 유지되는 시간(초)")]
        [Min(0.5f)] public float patternDuration = 7f;
        [Tooltip("Sweep 왕복 속도")]
        public float sweepSpeed = 0.55f;
        [Tooltip("Sweep 좌우 폭(도)")]
        public float sweepArc = 55f;
        [Tooltip("헤드가 목표를 따라가는 속도. 높을수록 빠르고 딱딱하게 움직임")]
        public float aimSharpness = 3.5f;
        [Tooltip("밝기 미세 떨림")]
        [Range(0f, 0.5f)] public float shimmer = 0.08f;
        [Tooltip("패턴이 바뀔 때 잠깐 어두워지는 정도")]
        [Range(0f, 1f)] public float changeDip = 0.7f;

        public List<Fixture> fixtures = new List<Fixture>();

        public Pattern CurrentPattern { get; private set; }

        float _t;
        float _focusUntil = -1f;
        float _focusStart = -1f;
        float _patternChangedAt = -10f;
        int _patternIndex = -1;

        void OnEnable()
        {
            foreach (Fixture f in fixtures)
            {
                if (f == null) continue;
                if (f.light != null) f.baseIntensity = f.light.intensity;
                if (f.beam != null) f.baseBeam = f.beam.intensity;
            }
        }

        void OnDisable()
        {
            foreach (Fixture f in fixtures)
            {
                if (f == null) continue;
                if (f.light != null) f.light.intensity = f.baseIntensity;
                if (f.beam != null) f.beam.runtimeMultiplier = 1f;
            }
        }

        /// <summary>모든 빔을 seconds 동안 링 중앙으로 모은다.</summary>
        public void FocusRing(float seconds)
        {
            _focusTarget = null;
            _focusStart = Time.time;
            _focusUntil = Time.time + Mathf.Max(0f, seconds);
        }

        [Tooltip("FocusOn(대상) 으로 빔을 모을 때 유지 시간(초)")]
        [Min(0f)] public float targetFocusSeconds = 6f;
        [Tooltip("FocusOn(대상) 으로 모일 때 조명 밝기 배율. 12개가 한 사람에게 모이면 너무 밝아서 낮춤")]
        [Range(0f, 1f)] public float targetFocusIntensity = 0.22f;
        [Tooltip("FocusOn(대상) 으로 모일 때 빔(광선) 밝기 배율")]
        [Range(0f, 1f)] public float targetFocusBeam = 0.55f;
        Transform _focusTarget;

        /// <summary>모든 빔을 targetFocusSeconds 동안 움직이는 대상(예: 입장하는 보스)에 모은다.</summary>
        public void FocusOn(Transform target)
        {
            if (target == null) { FocusRing(0f); return; }
            _focusTarget = target;
            _focusStart = Time.time;
            _focusUntil = Time.time + targetFocusSeconds;
        }

        void Update()
        {
            if (fixtures.Count == 0) return;
            float dt = Time.deltaTime;
            _t += dt;

            Pattern active;
            if (Time.time < _focusUntil)
            {
                active = Pattern.Ring;
            }
            else
            {
                int idx = sequence != null && sequence.Length > 0
                    ? Mathf.FloorToInt(_t / patternDuration) % sequence.Length
                    : -1;
                active = idx >= 0 ? sequence[idx] : Pattern.Sweep;
                if (idx != _patternIndex)
                {
                    if (_patternIndex >= 0) _patternChangedAt = Time.time;
                    _patternIndex = idx;
                }
            }
            if (active != CurrentPattern && active == Pattern.Ring) _patternChangedAt = Time.time;
            CurrentPattern = active;

            float k = 1f - Mathf.Exp(-aimSharpness * (active == Pattern.Ring ? 2.2f : 1f) * dt);

            // 패턴 전환 직후 짧게 어두워졌다가 다시 켜짐
            float since = Time.time - _patternChangedAt;
            float dip = since < 0.45f ? 1f - changeDip * Mathf.Sin(Mathf.Clamp01(since / 0.45f) * Mathf.PI) : 1f;
            // 링 포커스 직후 번쩍
            float flash = active == Pattern.Ring ? 1f + 0.8f * Mathf.Exp(-(Time.time - _focusStart) * 3f) : 1f;
            // 사람(보스)에게 모일 때는 번쩍임 없이 밝기를 낮춤
            bool onTarget = active == Pattern.Ring && _focusTarget != null;
            if (onTarget) flash = 1f;
            float lightScale = onTarget ? targetFocusIntensity : 1f;
            float beamScale = onTarget ? targetFocusBeam : 1f;

            for (int i = 0; i < fixtures.Count; i++)
            {
                Fixture f = fixtures[i];
                if (f == null || f.head == null) continue;

                Vector3 target = TargetFor(active, i, _t);
                Vector3 dir = target - f.head.position;
                if (dir.sqrMagnitude > 1e-4f)
                {
                    Quaternion want = Quaternion.LookRotation(dir, Vector3.up);
                    f.head.rotation = Quaternion.Slerp(f.head.rotation, want, k);
                }

                float m = (1f + shimmer * Mathf.Sin(_t * 9f + i * 1.7f)) * dip * flash;
                if (f.light != null) f.light.intensity = f.baseIntensity * m * lightScale;
                if (f.beam != null) f.beam.runtimeMultiplier = m * beamScale;
            }
        }

        float BaseAngle(int i) => (i + 0.5f) / Mathf.Max(1, fixtures.Count > 0 ? fixtures.Count : count) * Mathf.PI * 2f;

        /// <summary>패턴/헤드 번호/시간에 따른 겨눌 위치 (월드 좌표).</summary>
        public Vector3 TargetFor(Pattern p, int i, float t)
        {
            Vector3 c = transform.TransformPoint(arenaCenter);
            float th = BaseAngle(i);
            float az, r01;
            switch (p)
            {
                case Pattern.Ring:
                {
                    float a = t * 1.5f + th;
                    if (_focusTarget != null)
                        return _focusTarget.position + new Vector3(Mathf.Cos(a) * 0.8f, 0f, Mathf.Sin(a) * 0.8f);
                    return c + new Vector3(Mathf.Cos(a) * 1.5f, ringTargetHeight, Mathf.Sin(a) * 1.5f);
                }
                case Pattern.Cross:
                    // 링 위에서 서로 교차해 반대편 관중석을 비춘다
                    az = th + Mathf.PI * ((i & 1) == 0 ? 0.8f : -0.8f) + Mathf.Sin(t * sweepSpeed * 0.8f) * 0.45f;
                    r01 = 0.5f + 0.5f * Mathf.Sin(t * sweepSpeed * 1.3f + i * 0.6f);
                    break;
                case Pattern.Scatter:
                    az = th + (Mathf.PerlinNoise(t * 0.22f, i * 3.17f) - 0.5f) * Mathf.PI * 1.4f;
                    r01 = Mathf.PerlinNoise(i * 1.73f + 11f, t * 0.3f);
                    break;
                default: // Sweep: 파도처럼 좌우로 훑기
                    az = th + Mathf.Sin(t * sweepSpeed + i * 0.35f) * sweepArc * Mathf.Deg2Rad;
                    r01 = 0.5f + 0.5f * Mathf.Sin(t * sweepSpeed * 0.63f + i * 0.9f);
                    break;
            }
            r01 = Mathf.Clamp01(r01);
            float r = Mathf.Lerp(standsMinRadius, standsMaxRadius, r01);
            float h = Mathf.Lerp(standsHeight.x, standsHeight.y, r01);
            return c + new Vector3(Mathf.Cos(az) * r, h, Mathf.Sin(az) * r);
        }

        /// <summary>헤드 위치/조명 설정은 그대로 두고 플레어만 다시 붙인다.</summary>
        [ContextMenu("Rebuild Flares")]
        public void RebuildFlares()
        {
            foreach (Fixture f in fixtures)
                if (f != null && f.head != null) AddFlares(f.head);
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                UnityEditor.EditorUtility.SetDirty(this);
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
            }
#endif
        }

        void AddFlares(Transform head)
        {
            for (int i = head.childCount - 1; i >= 0; i--)
            {
                Transform ch = head.GetChild(i);
                if (!ch.name.StartsWith("Flare")) continue;
                if (Application.isPlaying) Destroy(ch.gameObject);
                else DestroyImmediate(ch.gameObject);
            }
            WallSpotRig.MakeFlare(head, "Flare Star", starFlareMaterial, new Vector2(starSize, starSize));
            WallSpotRig.MakeFlare(head, "Flare Streak", streakFlareMaterial, streakSize);
        }

        [ContextMenu("Rebuild Fixtures")]
        public void RebuildFixtures()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Transform ch = transform.GetChild(i);
                if (!ch.name.StartsWith("Sweep Head")) continue;
                if (Application.isPlaying) Destroy(ch.gameObject);
                else DestroyImmediate(ch.gameObject);
            }
            fixtures.Clear();

            float beamRadius = Mathf.Tan(spotAngle * 0.5f * Mathf.Deg2Rad) * beamLength;
            for (int i = 0; i < count; i++)
            {
                float th = (i + 0.5f) / count * Mathf.PI * 2f;
                var head = new GameObject($"Sweep Head {i + 1}");
                head.transform.SetParent(transform, false);
                head.transform.localPosition = arenaCenter + new Vector3(Mathf.Cos(th) * rigRadius, rigHeight, Mathf.Sin(th) * rigRadius);

                Color c = accentEvery > 0 && i % accentEvery == accentEvery - 1 ? accentColor : color;

                var light = head.AddComponent<Light>();
                light.type = LightType.Spot;
                light.color = c;
                light.intensity = lightIntensity;
                light.range = lightRange;
                light.spotAngle = spotAngle * 1.6f;
                light.innerSpotAngle = spotAngle * 0.6f;
                light.shadows = LightShadows.None;

                var beamGo = new GameObject("Beam");
                beamGo.transform.SetParent(head.transform, false);
                beamGo.AddComponent<MeshFilter>();
                var mr = beamGo.AddComponent<MeshRenderer>();
                mr.sharedMaterial = beamMaterial;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
                mr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                mr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
                var beam = beamGo.AddComponent<ArenaLightBeam>();
                beam.length = beamLength;
                beam.startRadius = 0.3f;
                beam.endRadius = beamRadius;
                beam.radialSegments = 24;
                beam.lengthSegments = 6;
                beam.color = c;
                beam.intensity = beamIntensity;
                beam.Rebuild();

                fixtures.Add(new Fixture { head = head.transform, light = light, beam = beam });
                AddFlares(head.transform);
            }
            // 초기 자세 (fixtures 개수가 다 정해진 뒤에 계산해야 각도가 맞음)
            for (int i = 0; i < fixtures.Count; i++)
                fixtures[i].head.rotation = Quaternion.LookRotation(TargetFor(Pattern.Sweep, i, 0f) - fixtures[i].head.position, Vector3.up);
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                UnityEditor.EditorUtility.SetDirty(this);
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
            }
#endif
        }

#if UNITY_EDITOR
        void OnDrawGizmosSelected()
        {
            Vector3 c = transform.TransformPoint(arenaCenter);
            Gizmos.color = new Color(0.3f, 0.6f, 1f, 0.8f);
            DrawCircle(c + Vector3.up * rigHeight, rigRadius);
            Gizmos.color = new Color(0.3f, 0.6f, 1f, 0.4f);
            DrawCircle(c + Vector3.up * standsHeight.x, standsMinRadius);
            DrawCircle(c + Vector3.up * standsHeight.y, standsMaxRadius);
        }

        static void DrawCircle(Vector3 center, float r)
        {
            const int n = 64;
            Vector3 prev = center + new Vector3(r, 0f, 0f);
            for (int i = 1; i <= n; i++)
            {
                float a = i / (float)n * Mathf.PI * 2f;
                Vector3 cur = center + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                Gizmos.DrawLine(prev, cur);
                prev = cur;
            }
        }
#endif
    }
}
