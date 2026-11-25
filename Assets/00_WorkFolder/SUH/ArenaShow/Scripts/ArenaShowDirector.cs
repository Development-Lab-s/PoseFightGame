using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace PoseFight.ArenaShow
{
    public enum ShotTransition
    {
        [Tooltip("바로 컷")] Cut,
        [Tooltip("검은 화면에서 밝아짐")] FadeFromBlack,
        [Tooltip("앞 샷 끝에서 어두워졌다가 이 샷에서 밝아짐")] DipToBlack,
        [Tooltip("섬광(하얀 플래시)과 함께 컷")] WhiteFlash,
        [Tooltip("앞 샷 카메라에서 부드럽게 이어짐")] Blend
    }

    public enum FlashFocusMode { None, Camera, LookTarget, Custom }

    [Serializable]
    public class ShotEvent
    {
        [Tooltip("샷 시작 후 몇 초에 실행")]
        [Min(0f)] public float time;
        public UnityEvent action = new UnityEvent();
    }

    [Serializable]
    public class LowerThird
    {
        public bool show;
        [Min(0f)] public float delay = 0.6f;
        [Min(0.5f)] public float hold = 3.5f;
        public string label = "CHALLENGER";
        public string title = "PLAYER";
        public string subtitle = "";
        public Color accent = new Color(0.25f, 0.55f, 1f);
    }

    [Serializable]
    public class ShowShot
    {
        public string name = "Shot";
        [Min(0.1f)] public float duration = 4f;

        [Tooltip("카메라 마커(위치+회전). 2개 이상이면 그 사이를 곡선으로 지나감.\nScene 뷰에서 마커를 옮기거나, 원하는 화면을 잡고 마커 선택 → GameObject > Align With View")]
        public Transform[] path = Array.Empty<Transform>();
        [Tooltip("진행 곡선 (가로: 샷 시간 0~1, 세로: 경로 진행 0~1)")]
        public AnimationCurve ease = AnimationCurve.EaseInOut(0, 0, 1, 1);
        [Tooltip("지정하면 마커 회전 대신 이 대상을 계속 바라봄")]
        public Transform lookAt;
        [Tooltip("시야각 (시작, 끝)")]
        public Vector2 fov = new Vector2(50, 50);

        [Header("카메라 흔들림")]
        [Tooltip("걸을 때 머리 흔들림(m). 1인칭 걷기 샷에서 사용 (0 = 없음)")]
        [Min(0f)] public float walkBob;
        public float stepsPerSecond = 1.8f;
        [Tooltip("손으로 든 카메라 흔들림(도)")]
        [Min(0f)] public float handheld = 0.2f;

        [Header("전환 (이 샷이 시작될 때)")]
        public ShotTransition transition = ShotTransition.Cut;
        [Min(0f)] public float transitionTime = 0.5f;

        [Header("관중 카메라 플래시")]
        [Tooltip("초당 플래시 수")]
        [Min(0f)] public float flashRate = 4f;
        [Tooltip("샷이 시작될 때 한꺼번에 터지는 수")]
        [Min(0)] public int flashBurst;
        [Tooltip("플래시가 몰리는 곳: Camera = 카메라(선수) 주변, LookTarget = 바라보는 대상 주변")]
        public FlashFocusMode flashFocus = FlashFocusMode.None;
        public Transform flashFocusTarget;
        public float flashFocusRadius = 22f;
        [Range(0f, 1f)] public float flashFocusBias = 0.6f;

        [Header("기타")]
        [Tooltip("카메라(선수) 발밑을 따라다니는 팔로우 스포트라이트")]
        public bool followSpot;
        [Tooltip("지정하면 카메라 대신 이 대상(예: 보스)의 발밑을 비춤")]
        public Transform followSpotTarget;
        public LowerThird lowerThird = new LowerThird();
        public ShotEvent[] events = Array.Empty<ShotEvent>();
    }

    /// <summary>
    /// 경기 시작 전 연출 (아레나 오프닝 → 선수 입장(남쪽 게이트) → 보스 입장(북쪽 게이트) → 대치 → 게임 시점).
    /// 샷 목록(shots)을 순서대로 재생한다. 각 샷의 카메라는 자식 "Shots" 아래 마커 오브젝트로 정해진다.
    /// - 샷 수정: 마커를 Scene 뷰에서 옮기거나 회전. 길이/전환/플래시/자막은 인스펙터에서.
    /// - 아무 키로 스킵. 끝나면 카메라는 원래(게임플레이) 위치로 돌아가고 Finished 이벤트가 불린다.
    /// </summary>
    public class ArenaShowDirector : MonoBehaviour
    {
        [Tooltip("연출에 쓰는 카메라 (게임플레이 카메라). 끝나면 원래 위치/시야각으로 돌려놓음")]
        public Camera targetCamera;
        public List<ShowShot> shots = new List<ShowShot>();

        [Header("재생")]
        public bool playOnStart = true;
        [Tooltip("아무 키 / 패드 버튼을 길게 눌러 스킵")]
        public bool allowSkip = true;
        [Tooltip("이 시간(초) 동안 계속 누르고 있어야 스킵 (원형 게이지가 다 차면). 0 = 누르자마자 스킵")]
        [Min(0f)] public float skipHoldTime = 1.2f;
        [Tooltip("손을 떼면 게이지가 줄어드는 속도 (채우는 속도의 배수)")]
        [Min(0.1f)] public float skipDrainSpeed = 2.5f;
        [Tooltip("마우스 클릭으로도 스킵 (에디터에서 Game 뷰 클릭만 해도 스킵되므로 기본 끔)")]
        public bool skipWithMouse = false;
        [Min(0f)] public float skipInputGrace = 0.6f;

        [Header("연결")]
        public ShowOverlay overlay;
        public CrowdCameraFlashes crowdFlashes;
        [Tooltip("1인칭 걷기 샷에서 선수 발밑을 비추는 스포트라이트")]
        public Light followSpot;
        public float followSpotHeight = 15f;
        public float followSpotBack = 5f;
        [Tooltip("팔로우 스포트가 대상(보스)을 비출 때 밝기 배율 (선수 1인칭 샷은 원래 밝기)")]
        [Range(0f, 1f)] public float followSpotTargetIntensity = 0.4f;
        float _followSpotBase = -1f;
        [Tooltip("카메라 높이에서 발까지 거리 (팔로우 스포트 조준용)")]
        public float eyeHeight = 1.75f;

        [Header("끝난 뒤")]
        [Tooltip("연출이 끝난 뒤 관중 플래시 빈도 (초당)")]
        public float ambientFlashRate = 1.5f;
        public float letterboxOutTime = 0.9f;
        [Tooltip("암전(DipToBlack) 때 완전히 검은 화면을 유지하는 시간(초)")]
        [Min(0f)] public float dipBlackHold = 0.35f;

        [Header("연출 중 끌 것 (HUD, 조작 스크립트 등)")]
        public GameObject[] hideDuringShow = Array.Empty<GameObject>();
        public Behaviour[] disableDuringShow = Array.Empty<Behaviour>();

        [Header("이벤트")]
        public UnityEvent onShowStarted = new UnityEvent();
        [Tooltip("끝나거나 스킵되면 호출 (문 닫기, 보스 아이들 등 정리)")]
        public UnityEvent onShowFinished = new UnityEvent();

        [Header("에디터")]
        public bool drawGizmos = true;

        /// <summary>코드에서 구독용 (예: 라운드 시작).</summary>
        public event Action Finished;

        public bool IsPlaying { get; private set; }
        public int CurrentShot { get; private set; } = -1;
        public float ShotTime { get; private set; }

        readonly ShotPath _path = new ShotPath();
        Pose _home;
        float _homeFov;
        Coroutine _run;
        float _startTime;
        float _seed;
        Vector3 _prevPos;
        Quaternion _prevRot = Quaternion.identity;
        float _prevFov;

        void Start()
        {
            if (playOnStart) Play();
        }

        void Update()
        {
            if (!allowSkip || !IsPlaying) return;
            bool ready = Application.isFocused && Time.unscaledTime - _startTime >= skipInputGrace;

            if (skipHoldTime <= 0f)
            {
                if (ready && SkipPressed(skipWithMouse)) Skip();
                return;
            }

            // 누르고 있는 동안 게이지가 차고, 떼면 줄어듦. 다 차면 스킵
            float dt = Time.unscaledDeltaTime;
            bool held = ready && SkipHeld(skipWithMouse);
            _skipHold = held ? _skipHold + dt : Mathf.Max(0f, _skipHold - dt * skipDrainSpeed);
            if (overlay != null) overlay.SetSkipProgress(_skipHold / skipHoldTime);
            if (_skipHold >= skipHoldTime)
            {
                _skipHold = 0f;
                Skip();
            }
        }

        float _skipHold;

        public void Play() => PlayFrom(0);

        [Header("미리보기")]
        [Tooltip("Play 모드에서 컴포넌트 메뉴(⋮) > Play From Preview Shot 으로 이 번호(0부터) 샷부터 재생")]
        [Min(0)] public int previewFromShot;

        [ContextMenu("Play From Preview Shot")]
        void PlayFromPreviewShot()
        {
            if (Application.isPlaying) PlayFrom(previewFromShot);
        }

        /// <summary>startShot 번째 샷부터 재생 (확인/미리보기용. 앞 샷의 이벤트는 실행되지 않음).</summary>
        public void PlayFrom(int startShot)
        {
            if (IsPlaying) StopRun();
            if (shots.Count == 0 || targetCamera == null)
            {
                Debug.LogWarning($"[{nameof(ArenaShowDirector)}] 샷이나 카메라가 없어 연출을 건너뜁니다.", this);
                IsPlaying = true;
                Finish(true);
                return;
            }

            if (!IsPlaying)
            {
                Transform ct = targetCamera.transform;
                _home = new Pose(ct.position, ct.rotation);
                _homeFov = targetCamera.fieldOfView;
            }

            IsPlaying = true;
            _startTime = Time.unscaledTime;
            _skipHold = 0f;
            _seed = UnityEngine.Random.value * 100f;
            SetShowObjects(true);

            if (overlay != null)
            {
                overlay.SetVisible(true);
                overlay.ClearAll();
                overlay.SetLetterbox(1f);
                overlay.ShowSkipHint(allowSkip);
            }

            onShowStarted.Invoke();
            _run = StartCoroutine(Run(Mathf.Clamp(startShot, 0, shots.Count - 1)));
        }

        /// <summary>바로 게임플레이로 넘어감.</summary>
        public void Skip()
        {
            if (!IsPlaying) return;
            Finish(true);
        }

        IEnumerator Run(int startShot)
        {
            for (int i = startShot; i < shots.Count; i++)
            {
                ShowShot shot = shots[i];
                ShowShot next = i + 1 < shots.Count ? shots[i + 1] : null;
                BeginShot(i);

                bool[] fired = new bool[shot.events != null ? shot.events.Length : 0];
                bool lowerShown = false;
                bool dipStarted = false;
                float t = 0f;

                while (true)
                {
                    ShotTime = t;
                    ApplyCamera(shot, t);

                    for (int e = 0; e < fired.Length; e++)
                    {
                        if (fired[e] || shot.events[e] == null || t < shot.events[e].time) continue;
                        fired[e] = true;
                        shot.events[e].action?.Invoke();
                    }

                    if (!lowerShown && shot.lowerThird != null && shot.lowerThird.show && t >= shot.lowerThird.delay)
                    {
                        lowerShown = true;
                        LowerThird lt = shot.lowerThird;
                        if (overlay != null) overlay.ShowLowerThird(lt.label, lt.title, lt.subtitle, lt.accent, lt.hold);
                    }

                    // 암전: 샷 끝나기 전에 완전히 검게 만든 뒤 dipBlackHold 동안 검은 화면 유지 → 다음 샷에서 밝아짐
                    bool dipNext = next != null && next.transition == ShotTransition.DipToBlack;
                    if (dipNext && !dipStarted && t >= shot.duration - next.transitionTime * 0.5f - dipBlackHold)
                    {
                        dipStarted = true;
                        if (overlay != null) overlay.FadeTo(1f, Mathf.Max(0.05f, shot.duration - dipBlackHold - t));
                    }

                    if (t >= shot.duration)
                    {
                        if (dipNext && overlay != null) overlay.SetFade(1f); // 프레임 타이밍과 상관없이 완전히 검게
                        break;
                    }
                    yield return null;
                    // 첫 프레임 렉 등으로 샷이 건너뛰지 않게 한 프레임 최대 0.05초
                    t = Mathf.Min(t + Mathf.Min(Time.deltaTime, 0.05f), shot.duration);
                }
            }

            _run = null;
            Finish(false);
        }

        void BeginShot(int index)
        {
            ShowShot shot = shots[index];
            CurrentShot = index;
            _path.Build(shot.path);

            Transform ct = targetCamera.transform;
            _prevPos = ct.position;
            _prevRot = ct.rotation;
            _prevFov = targetCamera.fieldOfView;

            if (overlay != null)
            {
                switch (shot.transition)
                {
                    case ShotTransition.FadeFromBlack:
                        overlay.SetFade(1f);
                        overlay.FadeTo(0f, shot.transitionTime);
                        break;
                    case ShotTransition.DipToBlack:
                        if (index == 0) overlay.SetFade(1f);
                        overlay.FadeTo(0f, shot.transitionTime * 0.5f);
                        break;
                    case ShotTransition.WhiteFlash:
                        overlay.Flash(Mathf.Max(0.15f, shot.transitionTime));
                        if (overlay.FadeAlpha > 0.01f) overlay.FadeTo(0f, 0.15f);
                        break;
                    default:
                        if (overlay.FadeAlpha > 0.01f) overlay.FadeTo(0f, 0.25f);
                        break;
                }
            }

            if (crowdFlashes != null)
            {
                crowdFlashes.rate = shot.flashRate;
                if (shot.flashFocus == FlashFocusMode.None) crowdFlashes.ClearFocus();
                if (shot.flashBurst > 0) crowdFlashes.Burst(shot.flashBurst);
            }

            if (followSpot != null)
            {
                if (_followSpotBase < 0f) _followSpotBase = followSpot.intensity;
                followSpot.enabled = shot.followSpot;
                followSpot.intensity = _followSpotBase * (shot.followSpotTarget != null ? followSpotTargetIntensity : 1f);
            }
        }

        void ApplyCamera(ShowShot shot, float t)
        {
            float u01 = Mathf.Clamp01(t / shot.duration);
            float u = shot.ease != null && shot.ease.length > 0 ? Mathf.Clamp01(shot.ease.Evaluate(u01)) : u01;

            Vector3 pos;
            Quaternion rot;
            if (_path.Count > 0) _path.Evaluate(u, out pos, out rot);
            else { pos = _prevPos; rot = _prevRot; }

            if (shot.lookAt != null)
            {
                Vector3 d = shot.lookAt.position - pos;
                if (d.sqrMagnitude > 1e-4f) rot = Quaternion.LookRotation(d, Vector3.up);
            }

            float fov = Mathf.Lerp(shot.fov.x, shot.fov.y, u);
            Vector3 basePos = pos;

            if (shot.walkBob > 0f)
            {
                float ph = t * shot.stepsPerSecond * Mathf.PI;     // 걸음 하나 = 반 주기
                float k = shot.walkBob / 0.04f;
                pos += Vector3.up * (shot.walkBob * 0.5f * Mathf.Cos(2f * ph))
                       + rot * Vector3.right * (shot.walkBob * 0.6f * Mathf.Sin(ph));
                rot *= Quaternion.Euler(0.35f * k * Mathf.Cos(2f * ph), 0f, 0.5f * k * Mathf.Sin(ph));
            }

            if (shot.handheld > 0f)
            {
                float tt = Time.time;
                float px = Noise(_seed, tt * 0.55f) + 0.3f * Noise(_seed + 3.1f, tt * 2.2f);
                float py = Noise(_seed + 7.7f, tt * 0.5f) + 0.3f * Noise(_seed + 9.3f, tt * 1.9f);
                float pz = Noise(_seed + 12.4f, tt * 0.4f);
                rot *= Quaternion.Euler(px * shot.handheld, py * shot.handheld, pz * shot.handheld * 0.5f);
            }

            if (shot.transition == ShotTransition.Blend && shot.transitionTime > 0f && t < shot.transitionTime)
            {
                float k = t / shot.transitionTime;
                k = k * k * (3f - 2f * k);
                pos = Vector3.Lerp(_prevPos, pos, k);
                rot = Quaternion.Slerp(_prevRot, rot, k);
                fov = Mathf.Lerp(_prevFov, fov, k);
            }

            targetCamera.transform.SetPositionAndRotation(pos, rot);
            targetCamera.fieldOfView = fov;

            UpdateFlashFocus(shot, basePos, rot);
            UpdateFollowSpot(shot, basePos, rot);
        }

        void UpdateFlashFocus(ShowShot shot, Vector3 camPos, Quaternion camRot)
        {
            if (crowdFlashes == null) return;
            switch (shot.flashFocus)
            {
                case FlashFocusMode.Camera:
                    crowdFlashes.SetFocus(camPos, shot.flashFocusRadius, shot.flashFocusBias);
                    break;
                case FlashFocusMode.LookTarget:
                    Vector3 p = shot.lookAt != null ? shot.lookAt.position : camPos + camRot * Vector3.forward * 20f;
                    crowdFlashes.SetFocus(p, shot.flashFocusRadius, shot.flashFocusBias);
                    break;
                case FlashFocusMode.Custom:
                    if (shot.flashFocusTarget != null)
                        crowdFlashes.SetFocus(shot.flashFocusTarget.position, shot.flashFocusRadius, shot.flashFocusBias);
                    else crowdFlashes.ClearFocus();
                    break;
            }
        }

        void UpdateFollowSpot(ShowShot shot, Vector3 camPos, Quaternion camRot)
        {
            if (followSpot == null || !shot.followSpot) return;
            Vector3 fwd = camRot * Vector3.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward;
            fwd.Normalize();
            Vector3 feet = shot.followSpotTarget != null
                ? shot.followSpotTarget.position
                : camPos - Vector3.up * eyeHeight + fwd * 1.2f;
            Vector3 lightPos = feet - fwd * followSpotBack + Vector3.up * followSpotHeight;
            followSpot.transform.SetPositionAndRotation(lightPos, Quaternion.LookRotation(feet - lightPos));
        }

        void Finish(bool skipped)
        {
            StopRun();

            if (targetCamera != null && CurrentShot >= 0)
            {
                targetCamera.transform.SetPositionAndRotation(_home.position, _home.rotation);
                targetCamera.fieldOfView = _homeFov;
            }

            if (followSpot != null)
            {
                followSpot.enabled = false;
                if (_followSpotBase >= 0f) followSpot.intensity = _followSpotBase;
            }
            if (crowdFlashes != null)
            {
                crowdFlashes.rate = ambientFlashRate;
                crowdFlashes.ClearFocus();
            }

            if (overlay != null)
            {
                if (skipped)
                {
                    overlay.ClearAll();
                    overlay.SetLetterbox(0f);
                }
                else
                {
                    overlay.ShowSkipHint(false);
                    overlay.SetSkipProgress(0f);
                    overlay.HideLowerThird();
                    overlay.AnimateLetterbox(false, letterboxOutTime);
                }
            }

            SetShowObjects(false);
            bool wasPlaying = IsPlaying;
            IsPlaying = false;
            CurrentShot = -1;
            if (!wasPlaying) return;
            onShowFinished.Invoke();
            Finished?.Invoke();
        }

        void StopRun()
        {
            if (_run != null) StopCoroutine(_run);
            _run = null;
        }

        void SetShowObjects(bool showActive)
        {
            foreach (GameObject go in hideDuringShow)
                if (go != null) go.SetActive(!showActive);
            foreach (Behaviour b in disableDuringShow)
                if (b != null) b.enabled = !showActive;
        }

        static float Noise(float seed, float t) => (Mathf.PerlinNoise(seed, t) - 0.5f) * 2f;

        static bool SkipPressed(bool includeMouse)
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame) return true;
            if (includeMouse && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) return true;
            return Gamepad.current != null &&
                   (Gamepad.current.buttonSouth.wasPressedThisFrame || Gamepad.current.startButton.wasPressedThisFrame);
#else
            if (!Input.anyKeyDown) return false;
            bool mouse = Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1) || Input.GetMouseButtonDown(2);
            return !mouse || includeMouse;
#endif
        }

        static bool SkipHeld(bool includeMouse)
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.anyKey.isPressed) return true;
            if (includeMouse && Mouse.current != null && Mouse.current.leftButton.isPressed) return true;
            return Gamepad.current != null &&
                   (Gamepad.current.buttonSouth.isPressed || Gamepad.current.startButton.isPressed);
#else
            if (!Input.anyKey) return false;
            bool mouse = Input.GetMouseButton(0) || Input.GetMouseButton(1) || Input.GetMouseButton(2);
            return !mouse || includeMouse;
#endif
        }

        /// <summary>샷 하나의 길이 합.</summary>
        public float TotalDuration
        {
            get
            {
                float d = 0f;
                foreach (ShowShot s in shots) if (s != null) d += s.duration;
                return d;
            }
        }

        // ---------- 에디터: 샷 경로 표시 ----------

        void OnDrawGizmos()
        {
            if (!drawGizmos) return;
            var path = new ShotPath();
            for (int i = 0; i < shots.Count; i++)
            {
                ShowShot s = shots[i];
                if (s == null || s.path == null || s.path.Length == 0) continue;
                path.Build(s.path);
                if (path.Count == 0) continue;
                Color c = Color.HSVToRGB((i * 0.13f) % 1f, 0.75f, 1f);
                Gizmos.color = c;

                Vector3 prev = default;
                for (int k = 0; k <= 40; k++)
                {
                    path.Evaluate(k / 40f, out Vector3 p, out _);
                    if (k > 0) Gizmos.DrawLine(prev, p);
                    prev = p;
                }

                foreach (Transform m in s.path)
                {
                    if (m == null) continue;
                    Gizmos.matrix = Matrix4x4.TRS(m.position, m.rotation, Vector3.one);
                    Gizmos.DrawFrustum(Vector3.zero, s.fov.x, 1.2f, 0.05f, 16f / 9f);
                    Gizmos.matrix = Matrix4x4.identity;
                }
#if UNITY_EDITOR
                Transform first = null;
                foreach (Transform m in s.path) if (m != null) { first = m; break; }
                if (first != null)
                {
                    UnityEditor.Handles.color = c;
                    UnityEditor.Handles.Label(first.position + Vector3.up * 0.4f, $"{i + 1}. {s.name}");
                }
#endif
            }
        }
    }

    /// <summary>마커들을 지나는 카메라 경로 (위치: centripetal Catmull-Rom, 일정 속도 / 회전: 방향 벡터 보간).</summary>
    public class ShotPath
    {
        const int Samples = 24;

        readonly List<Vector3> _p = new List<Vector3>();
        readonly List<Vector3> _f = new List<Vector3>();
        readonly List<Vector3> _u = new List<Vector3>();
        float[] _cum = new float[1];
        float _total;

        public int Count => _p.Count;
        public float Length => _total;

        public void Build(Transform[] markers)
        {
            _p.Clear(); _f.Clear(); _u.Clear();
            if (markers != null)
            {
                foreach (Transform m in markers)
                {
                    if (m == null) continue;
                    _p.Add(m.position);
                    _f.Add(m.forward);
                    _u.Add(m.up);
                }
            }

            int segs = Mathf.Max(0, _p.Count - 1);
            _cum = new float[segs * Samples + 1];
            _total = 0f;
            Vector3 prev = _p.Count > 0 ? _p[0] : Vector3.zero;
            for (int s = 0; s < segs; s++)
            {
                for (int k = 1; k <= Samples; k++)
                {
                    Vector3 p = Pos(s, k / (float)Samples);
                    _total += Vector3.Distance(prev, p);
                    _cum[s * Samples + k] = _total;
                    prev = p;
                }
            }
        }

        public void Evaluate(float u, out Vector3 pos, out Quaternion rot)
        {
            if (_p.Count == 0) { pos = Vector3.zero; rot = Quaternion.identity; return; }
            if (_p.Count == 1) { pos = _p[0]; rot = Look(_f[0], _u[0]); return; }

            int segs = _p.Count - 1;
            u = Mathf.Clamp01(u);
            int seg;
            float t;

            if (_total < 1e-3f)
            {
                // 제자리에서 회전만 하는 샷
                float x = u * segs;
                seg = Mathf.Min((int)x, segs - 1);
                t = x - seg;
            }
            else
            {
                float d = u * _total;
                int lo = 0, hi = _cum.Length - 1;
                while (hi - lo > 1)
                {
                    int mid = (lo + hi) >> 1;
                    if (_cum[mid] <= d) lo = mid; else hi = mid;
                }
                float span = _cum[hi] - _cum[lo];
                float frac = span > 1e-6f ? (d - _cum[lo]) / span : 0f;
                seg = Mathf.Min(lo / Samples, segs - 1);
                t = ((lo - seg * Samples) + frac) / Samples;
            }

            pos = Pos(seg, t);

            Vector3 f = Uniform(_f, seg, t);
            Vector3 up = Uniform(_u, seg, t);
            if (f.sqrMagnitude < 0.09f || up.sqrMagnitude < 0.09f)
                rot = Quaternion.Slerp(Look(_f[seg], _u[seg]), Look(_f[seg + 1], _u[seg + 1]), t);
            else
                rot = Look(f, up);
        }

        static Quaternion Look(Vector3 f, Vector3 up) =>
            f.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(f.normalized, up.sqrMagnitude > 1e-6f ? up.normalized : Vector3.up) : Quaternion.identity;

        Vector3 Pos(int seg, float t)
        {
            int n = _p.Count;
            Vector3 p1 = _p[seg], p2 = _p[seg + 1];
            Vector3 p0 = seg > 0 ? _p[seg - 1] : p1 + (p1 - p2);
            Vector3 p3 = seg + 2 < n ? _p[seg + 2] : p2 + (p2 - p1);
            return Centripetal(p0, p1, p2, p3, t);
        }

        static Vector3 Uniform(List<Vector3> v, int seg, float t)
        {
            int n = v.Count;
            Vector3 p1 = v[seg], p2 = v[seg + 1];
            Vector3 p0 = seg > 0 ? v[seg - 1] : p1;
            Vector3 p3 = seg + 2 < n ? v[seg + 2] : p2;
            float t2 = t * t, t3 = t2 * t;
            return 0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }

        static Vector3 Centripetal(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float t0 = 0f;
            float t1 = t0 + Mathf.Max(1e-3f, Mathf.Sqrt(Vector3.Distance(p0, p1)));
            float t2 = t1 + Mathf.Max(1e-3f, Mathf.Sqrt(Vector3.Distance(p1, p2)));
            float t3 = t2 + Mathf.Max(1e-3f, Mathf.Sqrt(Vector3.Distance(p2, p3)));
            float tt = Mathf.Lerp(t1, t2, t);

            Vector3 a1 = (t1 - tt) / (t1 - t0) * p0 + (tt - t0) / (t1 - t0) * p1;
            Vector3 a2 = (t2 - tt) / (t2 - t1) * p1 + (tt - t1) / (t2 - t1) * p2;
            Vector3 a3 = (t3 - tt) / (t3 - t2) * p2 + (tt - t2) / (t3 - t2) * p3;
            Vector3 b1 = (t2 - tt) / (t2 - t0) * a1 + (tt - t0) / (t2 - t0) * a2;
            Vector3 b2 = (t3 - tt) / (t3 - t1) * a2 + (tt - t1) / (t3 - t1) * a3;
            return (t2 - tt) / (t2 - t1) * b1 + (tt - t1) / (t2 - t1) * b2;
        }
    }
}
