using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Playables;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace PoseFight.ArenaIntro
{
    /// <summary>
    /// 게임 시작 연출. 카메라 이동과 문 열림은 전부 Timeline(같은 오브젝트의 PlayableDirector)에 들어 있다.
    /// 수정: 이 오브젝트 선택 → Window > Sequencing > Timeline → 녹화(●) 켜고 카메라/문을 움직여 키 찍기.
    /// 이 스크립트는 재생 / 스킵 / 연출 중 HUD 끄기 / 끝난 뒤 카메라 원위치만 담당.
    /// </summary>
    [RequireComponent(typeof(PlayableDirector))]
    public class ArenaIntroDirector : MonoBehaviour
    {
        [Tooltip("연출이 끝나면 원래 위치로 돌려놓을 게임플레이 카메라 (Timeline이 움직이는 카메라)")]
        public Camera targetCamera;

        [Header("재생")]
        public bool playOnStart = true;
        [Tooltip("아무 키 / 패드 버튼으로 스킵")]
        public bool allowSkip = true;
        [Tooltip("마우스 클릭으로도 스킵. 에디터에서 Game 뷰를 클릭해 포커스만 줘도 스킵되므로 기본은 꺼둠")]
        public bool skipWithMouse = false;
        [Tooltip("연출 시작 후 이 시간(초) 동안은 스킵 입력 무시")]
        [Min(0f)] public float skipInputGrace = 0.5f;

        [Header("연출 중 끌 것 (HUD, 조작 스크립트 등)")]
        public GameObject[] hideDuringIntro = Array.Empty<GameObject>();
        public Behaviour[] disableDuringIntro = Array.Empty<Behaviour>();

        [Header("이벤트")]
        public UnityEvent onIntroStarted = new UnityEvent();
        public UnityEvent onIntroFinished = new UnityEvent();

        /// <summary>코드에서 구독용 (예: 라운드 시작).</summary>
        public event Action Finished;

        public bool IsPlaying { get; private set; }

        PlayableDirector _timeline;
        Vector3 _camPos;
        Quaternion _camRot;
        float _camFov;
        float _playStartTime;

        void Awake()
        {
            _timeline = GetComponent<PlayableDirector>();
            _timeline.playOnAwake = false;
            _timeline.extrapolationMode = DirectorWrapMode.None;
            _timeline.stopped += OnTimelineStopped;
        }

        void OnDestroy()
        {
            if (_timeline != null) _timeline.stopped -= OnTimelineStopped;
        }

        void Start()
        {
            if (playOnStart) Play();
        }

        void Update()
        {
            if (!allowSkip || !IsPlaying) return;
            if (!Application.isFocused || Time.unscaledTime - _playStartTime < skipInputGrace) return;
            if (SkipPressed(skipWithMouse)) Skip();
        }

        public void Play()
        {
            if (_timeline.playableAsset == null)
            {
                Debug.LogWarning($"[{nameof(ArenaIntroDirector)}] PlayableDirector에 Timeline이 없어 연출을 건너뜁니다.", this);
                Finish();
                return;
            }

            if (!IsPlaying && targetCamera != null)
            {
                _camPos = targetCamera.transform.localPosition;
                _camRot = targetCamera.transform.localRotation;
                _camFov = targetCamera.fieldOfView;
            }

            IsPlaying = true;
            _playStartTime = Time.unscaledTime;
            SetIntroObjects(true);
            onIntroStarted.Invoke();

            _timeline.time = 0;
            _timeline.Play();
        }

        /// <summary>바로 게임플레이 카메라로 넘어감. 문 등은 Timeline 마지막 프레임 상태로 맞춤.</summary>
        public void Skip()
        {
            if (!IsPlaying) return;
            _timeline.time = _timeline.duration;
            _timeline.Evaluate();
            _timeline.Stop(); // → OnTimelineStopped → Finish
        }

        void OnTimelineStopped(PlayableDirector _)
        {
            if (IsPlaying) Finish();
        }

        void Finish()
        {
            if (targetCamera != null)
            {
                targetCamera.transform.SetLocalPositionAndRotation(_camPos, _camRot);
                targetCamera.fieldOfView = _camFov;
            }
            SetIntroObjects(false);
            IsPlaying = false;
            onIntroFinished.Invoke();
            Finished?.Invoke();
        }

        void SetIntroObjects(bool introActive)
        {
            foreach (GameObject go in hideDuringIntro)
                if (go != null) go.SetActive(!introActive);
            foreach (Behaviour b in disableDuringIntro)
                if (b != null) b.enabled = !introActive;
        }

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
    }
}
