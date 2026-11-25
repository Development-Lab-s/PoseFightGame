using System.Collections.Generic;
using UnityEngine;

namespace PoseFight.ArenaShow
{
    /// <summary>
    /// 관중석 카메라 플래시(섬광). 좌석 위치에서 짧게 터지는 빌보드 파티클.
    /// - rate: 초당 플래시 수 (ArenaShowDirector 가 샷마다 바꾼다. 연출이 끝나면 ambient 값으로 돌아감)
    /// - Burst(n): 한 번에 n개를 짧은 시간에 몰아서 터뜨림 (선수 등장, 컷 전환 순간)
    /// - SetFocus(위치): 그 근처 좌석에서 더 많이 터지게 (선수가 지나가는 쪽)
    /// 파티클 시스템은 자식 "Flashes" 에 자동으로 만들어진다.
    /// </summary>
    public class CrowdCameraFlashes : MonoBehaviour
    {
        [Header("좌석 위치")]
        [Tooltip("Audience/Cards/SeatAnchors.csv (stand,padTop,backX,backZ,fx,fz,row). 비우면 원형 관중석 범위에 무작위로 뿌림")]
        public TextAsset seatAnchors;
        [Tooltip("좌석 쿠션 위에서 카메라(머리) 높이")]
        public float headHeight = 0.95f;
        [Tooltip("CSV 가 없을 때: 관중석 반지름 min/max")]
        public Vector2 fallbackRadius = new Vector2(22f, 86f);
        [Tooltip("CSV 가 없을 때: 관중석 높이 min/max")]
        public Vector2 fallbackHeight = new Vector2(1.9f, 18f);
        public Vector3 arenaCenter = Vector3.zero;

        [Header("모양")]
        public Material flashMaterial;
        [Tooltip("플래시 크기(m) 범위")]
        public Vector2 sizeRange = new Vector2(0.7f, 1.35f);
        [Tooltip("플래시 지속 시간(초) 범위")]
        public Vector2 lifetimeRange = new Vector2(0.08f, 0.15f);
        [Tooltip("두 번 연속 터지는(프리플래시) 확률")]
        [Range(0f, 1f)] public float doubleFlashChance = 0.3f;
        [Tooltip("따뜻한 색 플래시 비율 (폰 플래시 느낌)")]
        [Range(0f, 1f)] public float warmChance = 0.15f;
        public Color coolColor = new Color(0.9f, 0.95f, 1f, 1f);
        public Color warmColor = new Color(1f, 0.86f, 0.7f, 1f);
        [Tooltip("화면 대비 최소 크기. 멀리 있는 플래시도 점으로 보이게")]
        [Range(0f, 0.02f)] public float minScreenSize = 0.0035f;
        [Range(0.05f, 1f)] public float maxScreenSize = 0.35f;
        [Tooltip("이 거리(m)보다 먼 플래시는 크기를 키워서 멀리서도 반짝이는 게 보이게 (비우면 Camera.main)")]
        public Camera viewCamera;
        public float distanceScaleStart = 12f;
        [Range(0f, 1f)] public float distanceScalePower = 0.8f;

        [Header("빈도")]
        [Tooltip("초당 플래시 수 (연출 중에는 샷 설정이 덮어씀)")]
        public float rate = 2f;
        [Tooltip("포커스 근처 좌석을 고를 확률")]
        [Range(0f, 1f)] public float focusBias = 0.6f;
        public float focusRadius = 22f;

        readonly List<Vector3> _seats = new List<Vector3>();
        readonly List<int> _focusSeats = new List<int>();
        readonly List<Pending> _pending = new List<Pending>();
        ParticleSystem _ps;
        float _accum;
        bool _hasFocus;
        Vector3 _focus;
        Vector3 _focusBuiltAt = new Vector3(float.MaxValue, 0, 0);
        float _focusBuiltRadius;

        struct Pending { public float time; public Vector3 pos; public float size; public bool warm; public bool echo; }

        public ParticleSystem Particles => _ps;
        public int SeatCount => _seats.Count;

        void Awake()
        {
            EnsureParticleSystem();
            BuildSeats();
        }

        void OnEnable()
        {
            if (_ps != null) _ps.Play();
        }

        /// <summary>자식 "Flashes" 파티클 시스템을 만들거나 설정을 다시 맞춘다 (에디터 빌더에서도 호출).</summary>
        public ParticleSystem EnsureParticleSystem()
        {
            Transform child = transform.Find("Flashes");
            if (child == null)
            {
                child = new GameObject("Flashes").transform;
                child.SetParent(transform, false);
            }
            _ps = child.GetComponent<ParticleSystem>();
            if (_ps == null) _ps = child.gameObject.AddComponent<ParticleSystem>();

            _ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = _ps.main;
            main.loop = true;
            main.duration = 1f;
            main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startSpeed = 0f;
            main.startLifetime = 0.12f;
            main.startSize = 1f;
            main.maxParticles = 1500;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.gravityModifier = 0f;

            ParticleSystem.EmissionModule emission = _ps.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = _ps.shape;
            shape.enabled = false;

            ParticleSystem.SizeOverLifetimeModule size = _ps.sizeOverLifetime;
            size.enabled = true;
            AnimationCurve sizeCurve = new AnimationCurve(
                new Keyframe(0f, 0.55f), new Keyframe(0.12f, 1f), new Keyframe(0.45f, 0.7f), new Keyframe(1f, 0.15f));
            size.size = new ParticleSystem.MinMaxCurve(1f, sizeCurve);

            ParticleSystem.ColorOverLifetimeModule color = _ps.colorOverLifetime;
            color.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.85f, 0.25f), new GradientAlphaKey(0f, 1f) });
            color.color = new ParticleSystem.MinMaxGradient(g);

            ParticleSystemRenderer r = _ps.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.alignment = ParticleSystemRenderSpace.View;
            r.sortMode = ParticleSystemSortMode.None;
            r.minParticleSize = minScreenSize;
            r.maxParticleSize = maxScreenSize;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            if (flashMaterial != null) r.sharedMaterial = flashMaterial;

            if (Application.isPlaying) _ps.Play();
            return _ps;
        }

        void BuildSeats()
        {
            _seats.Clear();
            if (seatAnchors != null) ParseCsv(seatAnchors.text);
            if (_seats.Count == 0)
            {
                // CSV 가 없으면 원뿔 모양 관중석을 가정
                for (int i = 0; i < 2500; i++)
                {
                    float a = Random.value * Mathf.PI * 2f;
                    float t = Random.value;
                    float rad = Mathf.Lerp(fallbackRadius.x, fallbackRadius.y, t);
                    float h = Mathf.Lerp(fallbackHeight.x, fallbackHeight.y, t) + headHeight;
                    _seats.Add(arenaCenter + new Vector3(Mathf.Sin(a) * rad, h, Mathf.Cos(a) * rad));
                }
            }
        }

        void ParseCsv(string text)
        {
            string[] lines = text.Split('\n');
            for (int i = 1; i < lines.Length; i++)
            {
                string[] c = lines[i].Trim().Split(',');
                if (c.Length < 6) continue;
                if (!TryF(c[1], out float padTop) || !TryF(c[2], out float bx) || !TryF(c[3], out float bz) ||
                    !TryF(c[4], out float fx) || !TryF(c[5], out float fz)) continue;
                // 등받이에서 앞쪽(얼굴 방향)으로 조금, 머리 높이로
                _seats.Add(new Vector3(bx + fx * 0.3f, padTop + headHeight, bz + fz * 0.3f));
            }
        }

        static bool TryF(string s, out float v) =>
            float.TryParse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v);

        // ---------- API ----------

        public void SetFocus(Vector3 worldPoint, float radius, float bias)
        {
            _hasFocus = true;
            _focus = worldPoint;
            focusRadius = radius;
            focusBias = bias;
        }

        public void ClearFocus() => _hasFocus = false;

        /// <summary>count 개를 spread 초 동안 몰아서 터뜨림.</summary>
        public void Burst(int count, float spread = 0.45f)
        {
            for (int i = 0; i < count; i++)
                Queue(Time.time + Random.value * Random.value * spread);
        }

        void Queue(float time)
        {
            Vector3 p = PickSeat();
            _pending.Add(new Pending
            {
                time = time,
                pos = p,
                size = Random.Range(sizeRange.x, sizeRange.y),
                warm = Random.value < warmChance
            });
        }

        Vector3 PickSeat()
        {
            if (_seats.Count == 0) return arenaCenter;
            if (_hasFocus && Random.value < focusBias)
            {
                RefreshFocusSeats();
                if (_focusSeats.Count > 0) return _seats[_focusSeats[Random.Range(0, _focusSeats.Count)]];
            }
            return _seats[Random.Range(0, _seats.Count)];
        }

        void RefreshFocusSeats()
        {
            if ((_focus - _focusBuiltAt).sqrMagnitude < 9f && Mathf.Approximately(_focusBuiltRadius, focusRadius)) return;
            _focusBuiltAt = _focus;
            _focusBuiltRadius = focusRadius;
            _focusSeats.Clear();
            float r2 = focusRadius * focusRadius;
            for (int i = 0; i < _seats.Count; i++)
                if ((_seats[i] - _focus).sqrMagnitude <= r2) _focusSeats.Add(i);
        }

        void Update()
        {
            if (_ps == null) return;
            if (!_ps.isPlaying) _ps.Play();

            _accum += Mathf.Max(0f, rate) * Time.deltaTime;
            while (_accum >= 1f)
            {
                _accum -= 1f;
                Queue(Time.time + Random.value * Time.deltaTime);
            }

            float now = Time.time;
            for (int i = _pending.Count - 1; i >= 0; i--)
            {
                Pending p = _pending[i];
                if (p.time > now) continue;
                _pending.RemoveAt(i);
                Emit(p.pos, p.size, p.warm);
                if (!p.echo && Random.value < doubleFlashChance)
                {
                    // 프리플래시 느낌: 아주 짧게 한 번 더
                    _pending.Add(new Pending { time = now + Random.Range(0.07f, 0.12f), pos = p.pos, size = p.size * 0.8f, warm = p.warm, echo = true });
                }
            }
        }

        void Emit(Vector3 pos, float size, bool warm)
        {
            Camera cam = viewCamera != null ? viewCamera : Camera.main;
            if (cam != null && distanceScaleStart > 0f)
            {
                float dist = Vector3.Distance(cam.transform.position, pos);
                size *= Mathf.Pow(Mathf.Max(1f, dist / distanceScaleStart), distanceScalePower);
            }

            var ep = new ParticleSystem.EmitParams
            {
                position = pos,
                startSize = size,
                startLifetime = Random.Range(lifetimeRange.x, lifetimeRange.y),
                startColor = warm ? warmColor : coolColor,
                applyShapeToPosition = false
            };
            _ps.Emit(ep, 1);
        }

        void OnDrawGizmosSelected()
        {
            if (!_hasFocus) return;
            Gizmos.color = new Color(1f, 1f, 1f, 0.4f);
            Gizmos.DrawWireSphere(_focus, focusRadius);
        }
    }
}
