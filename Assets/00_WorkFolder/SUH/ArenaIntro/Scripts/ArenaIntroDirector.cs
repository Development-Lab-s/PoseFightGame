using System;
using _00_WorkFolder.SUH.ArenaShow.Scripts;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Playables;

namespace _00_WorkFolder.SUH.ArenaIntro.Scripts
{
    public sealed class ArenaIntroDirector : MonoBehaviour
    {
        [SerializeField] private Camera targetCamera;
        [SerializeField] private bool playOnStart = true;
        [SerializeField] private bool allowSkip = true;
        [SerializeField] private bool skipWithMouse;
        [SerializeField] private float skipInputGrace = .5f;
        [SerializeField] private GameObject[] hideDuringIntro = Array.Empty<GameObject>();
        [SerializeField] private Behaviour[] disableDuringIntro = Array.Empty<Behaviour>();
        [SerializeField] private UnityEvent onIntroStarted = new();
        [SerializeField] private UnityEvent onIntroFinished = new();

        private PlayableDirector _timeline;
        private Pose _cameraPose;
        private float _cameraFov;
        private float _startTime;

        public event Action Finished;

        public bool IsPlaying { get; private set; }

        private void Awake()
        {
            _timeline = GetComponent<PlayableDirector>();
            _timeline.playOnAwake = false;
            _timeline.extrapolationMode = DirectorWrapMode.None;
            _timeline.stopped += OnTimelineStopped;
        }

        private void Start()
        {
            if (playOnStart) Play();
        }

        private void Update()
        {
            if (!allowSkip || !IsPlaying) return;
            if (!Application.isFocused || Time.unscaledTime - _startTime < skipInputGrace) return;
            if (SkipInput.Pressed(skipWithMouse)) Skip();
        }

        private void OnDestroy() => _timeline.stopped -= OnTimelineStopped;

        public void Play()
        {
            if (!IsPlaying) CaptureCamera();
            if (_timeline.playableAsset == null)
            {
                Debug.LogWarning("타임라인 없음", this);
                Finish();
                return;
            }

            IsPlaying = true;
            _startTime = Time.unscaledTime;
            SetIntroObjects(true);
            onIntroStarted.Invoke();
            _timeline.time = 0;
            _timeline.Play();
        }

        public void Skip()
        {
            if (!IsPlaying) return;
            _timeline.time = _timeline.duration;
            _timeline.Evaluate();
            _timeline.Stop();
        }

        private void OnTimelineStopped(PlayableDirector _)
        {
            if (IsPlaying) Finish();
        }

        private void Finish()
        {
            targetCamera.transform.SetLocalPositionAndRotation(_cameraPose.position, _cameraPose.rotation);
            targetCamera.fieldOfView = _cameraFov;
            SetIntroObjects(false);
            IsPlaying = false;
            onIntroFinished.Invoke();
            Finished?.Invoke();
        }

        private void CaptureCamera()
        {
            Transform view = targetCamera.transform;
            _cameraPose = new Pose(view.localPosition, view.localRotation);
            _cameraFov = targetCamera.fieldOfView;
        }

        private void SetIntroObjects(bool playing)
        {
            foreach (GameObject hidden in hideDuringIntro) hidden.SetActive(!playing);
            foreach (Behaviour paused in disableDuringIntro) paused.enabled = !playing;
        }
    }
}
