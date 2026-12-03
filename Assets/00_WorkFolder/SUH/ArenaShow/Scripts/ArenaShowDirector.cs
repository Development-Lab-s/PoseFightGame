using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using _00_WorkFolder.SUH.ArenaShow.Scripts.Data;
using Cysharp.Threading.Tasks;
using PoseFight.ArenaShow;
using UnityEngine;
using UnityEngine.Events;

namespace _00_WorkFolder.SUH.ArenaShow.Scripts
{
    public sealed class ArenaShowDirector : MonoBehaviour
    {
        private const float MaxStep = .05f;
        private const float LookAhead = 20f;
        private const float SpotLead = 1.2f;
        private const int GizmoSteps = 40;

        [SerializeField] private ShowDirectorSO data;
        [SerializeField] private Camera targetCamera;
        [SerializeField] private ShowOverlay overlay;
        [SerializeField] private CrowdCameraFlashes crowdFlashes;
        [SerializeField] private Light followSpot;
        [SerializeField] private bool playOnStart = true;
        [SerializeField] private List<ShowShot> shots = new();
        [SerializeField] private GameObject[] hideDuringShow = Array.Empty<GameObject>();
        [SerializeField] private Behaviour[] disableDuringShow = Array.Empty<Behaviour>();
        [SerializeField] private UnityEvent onShowStarted = new();
        [SerializeField] private UnityEvent onShowFinished = new();

        // Scene values are used when no director settings asset is assigned.
        [SerializeField, HideInInspector] private bool allowSkip = true;
        [SerializeField, HideInInspector] private bool skipWithMouse;
        [SerializeField, HideInInspector] private float skipHoldTime = 1.2f;
        [SerializeField, HideInInspector] private float skipDrainSpeed = 2.5f;
        [SerializeField, HideInInspector] private float skipInputGrace = .6f;
        [SerializeField, HideInInspector] private float followSpotHeight = 15f;
        [SerializeField, HideInInspector] private float followSpotBack = 5f;
        [SerializeField, HideInInspector] private float followSpotTargetIntensity = .4f;
        [SerializeField, HideInInspector] private float eyeHeight = 1.75f;
        [SerializeField, HideInInspector] private float ambientFlashRate = 1.5f;
        [SerializeField, HideInInspector] private float letterboxOutTime = .9f;
        [SerializeField, HideInInspector] private float dipBlackHold = .35f;

        private readonly HashSet<IShowResettable> _actors = new();
        private ShotCamera _camera;
        private CancellationTokenSource _run;
        private Pose _home;
        private float _homeFov;
        private float _spotIntensity;
        private float _startTime;
        private float _skipHold;

        public event Action Finished;

        public bool IsPlaying { get; private set; }
        public int CurrentShot { get; private set; } = -1;
        public ShowShot ActiveShot { get; private set; }
        internal Camera TargetCamera => targetCamera;
        public Vector3 CameraPosition => targetCamera.transform.position;
        public List<ShowShot> Shots => shots;
        public UnityEvent ShowStarted => onShowStarted;
        public UnityEvent ShowFinished => onShowFinished;
        public float TotalDuration => shots.Sum(shot => shot.duration);

        private void Awake()
        {
            _camera = new ShotCamera(targetCamera);
            _spotIntensity = followSpot.intensity;
            foreach (ShowShot shot in shots)
                foreach (ShotEvent cue in shot.events)
                    CollectActors(cue.action);
        }

        private void Start()
        {
            if (playOnStart) Play();
        }

        private void Update()
        {
            if (!IsPlaying || !(data?.allowSkip ?? allowSkip)) return;
            float holdTime = data?.skipHoldTime ?? skipHoldTime;
            bool allowMouse = data?.skipWithMouse ?? skipWithMouse;
            bool ready = Application.isFocused && Time.unscaledTime - _startTime >= (data?.skipInputGrace ?? skipInputGrace);
            if (holdTime <= 0f)
            {
                if (ready && SkipInput.Pressed(allowMouse)) Skip();
                return;
            }

            float dt = Time.unscaledDeltaTime;
            bool held = ready && SkipInput.Held(allowMouse);
            _skipHold = held ? _skipHold + dt : Mathf.Max(0f, _skipHold - dt * (data?.skipDrainSpeed ?? skipDrainSpeed));
            overlay.SetSkipProgress(_skipHold / holdTime);
            if (_skipHold >= holdTime) Skip();
        }

        public void Play(int first = 0)
        {
            if (!IsPlaying) CaptureHome();
            Cancel();
            IsPlaying = true;
            _startTime = Time.unscaledTime;
            _skipHold = 0f;
            _camera.Reseed();
            SetShowObjects(true);
            overlay.SetVisible(true);
            overlay.ClearAll();
            overlay.SetLetterbox(1f);
            overlay.ShowSkipHint(data?.allowSkip ?? allowSkip);
            onShowStarted.Invoke();
            _run = CancellationTokenSource.CreateLinkedTokenSource(destroyCancellationToken);
            RunAsync(Mathf.Clamp(first, 0, shots.Count - 1), _run.Token).Forget();
        }

        public void Skip()
        {
            if (IsPlaying) Finish(true);
        }

        private async UniTaskVoid RunAsync(int first, CancellationToken token)
        {
            for (int i = first; i < shots.Count; i++)
                await PlayShotAsync(i, token);
            Finish(false);
        }

        private async UniTask PlayShotAsync(int index, CancellationToken token)
        {
            ShowShot shot = shots[index];
            float dipAt = DipStart(index);
            float last = float.NegativeInfinity;
            float time = 0f;
            BeginShot(index);

            while (true)
            {
                _camera.Apply(shot, time);
                UpdateFlashFocus(shot);
                UpdateFollowSpot(shot);
                Cue(shot, last, time, dipAt);
                if (time >= shot.duration) break;
                await UniTask.Yield(token);
                last = time;
                time = Mathf.Min(time + Mathf.Min(Time.deltaTime, MaxStep), shot.duration);
            }

            if (dipAt <= shot.duration) overlay.SetFade(1f);
        }

        private void BeginShot(int index)
        {
            ShowShot shot = shots[index];
            CurrentShot = index;
            ActiveShot = shot;
            _camera.Begin(shot);
            Transition(shot, index == 0);

            crowdFlashes.rate = shot.flashRate;
            if (shot.flashFocus == FlashFocusMode.None) crowdFlashes.ClearFocus();
            if (shot.flashBurst > 0) crowdFlashes.Burst(shot.flashBurst);

            followSpot.enabled = shot.followSpot;
            followSpot.intensity = _spotIntensity * (shot.followSpotTarget != null ? (data?.followSpotTargetIntensity ?? followSpotTargetIntensity) : 1f);
        }

        private void Transition(ShowShot shot, bool first)
        {
            switch (shot.transition)
            {
                case ShotTransition.FadeFromBlack:
                    overlay.SetFade(1f);
                    overlay.FadeTo(0f, shot.transitionTime);
                    break;
                case ShotTransition.DipToBlack:
                    if (first) overlay.SetFade(1f);
                    overlay.FadeTo(0f, shot.transitionTime * .5f);
                    break;
                case ShotTransition.WhiteFlash:
                    overlay.Flash(Mathf.Max(.15f, shot.transitionTime));
                    ClearFade(.15f);
                    break;
                default:
                    ClearFade(.25f);
                    break;
            }
        }

        private void ClearFade(float duration)
        {
            if (overlay.FadeAlpha > .01f) overlay.FadeTo(0f, duration);
        }

        private float DipStart(int index)
        {
            if (index + 1 >= shots.Count) return float.PositiveInfinity;
            ShowShot next = shots[index + 1];
            if (next.transition != ShotTransition.DipToBlack) return float.PositiveInfinity;
            return shots[index].duration - next.transitionTime * .5f - (data?.dipBlackHold ?? dipBlackHold);
        }

        private void Cue(ShowShot shot, float last, float time, float dipAt)
        {
            foreach (ShotEvent cue in shot.events)
                if (Crossed(cue.time, last, time)) cue.action.Invoke();
            LowerThird card = shot.lowerThird;
            if (card.show && Crossed(card.delay, last, time))
                overlay.ShowLowerThird(card.label, card.title, card.subtitle, card.accent, card.hold);
            if (Crossed(dipAt, last, time))
                overlay.FadeTo(1f, Mathf.Max(.05f, shot.duration - (data?.dipBlackHold ?? dipBlackHold) - time));
        }

        private void UpdateFlashFocus(ShowShot shot)
        {
            if (shot.flashFocus == FlashFocusMode.None) return;
            Vector3 anchor = _camera.Anchor;
            Vector3 point = shot.flashFocus switch
            {
                FlashFocusMode.Camera => anchor,
                FlashFocusMode.Custom => shot.flashFocusTarget.position,
                _ => shot.lookAt != null ? shot.lookAt.position : anchor + _camera.Rotation * Vector3.forward * LookAhead
            };
            crowdFlashes.SetFocus(point, shot.flashFocusRadius, shot.flashFocusBias);
        }

        private void UpdateFollowSpot(ShowShot shot)
        {
            if (!shot.followSpot) return;
            Vector3 forward = Vector3.ProjectOnPlane(_camera.Rotation * Vector3.forward, Vector3.up);
            forward = forward.sqrMagnitude < 1e-4f ? Vector3.forward : forward.normalized;
            Vector3 feet = shot.followSpotTarget != null
                ? shot.followSpotTarget.position
                : _camera.Anchor - Vector3.up * (data?.eyeHeight ?? eyeHeight) + forward * SpotLead;
            Vector3 lamp = feet - forward * (data?.followSpotBack ?? followSpotBack) + Vector3.up * (data?.followSpotHeight ?? followSpotHeight);
            followSpot.transform.SetPositionAndRotation(lamp, Quaternion.LookRotation(feet - lamp));
        }

        private void Finish(bool skipped)
        {
            Cancel();
            targetCamera.transform.SetPositionAndRotation(_home.position, _home.rotation);
            targetCamera.fieldOfView = _homeFov;
            followSpot.enabled = false;
            followSpot.intensity = _spotIntensity;
            crowdFlashes.rate = data?.ambientFlashRate ?? ambientFlashRate;
            crowdFlashes.ClearFocus();
            CloseOverlay(skipped);
            foreach (IShowResettable actor in _actors) actor.ResetShow();
            SetShowObjects(false);
            IsPlaying = false;
            CurrentShot = -1;
            ActiveShot = null;
            onShowFinished.Invoke();
            Finished?.Invoke();
        }

        private void CloseOverlay(bool skipped)
        {
            overlay.ShowSkipHint(false);
            overlay.SetSkipProgress(0f);
            if (skipped)
            {
                overlay.ClearAll();
                overlay.SetLetterbox(0f);
                return;
            }

            overlay.HideLowerThird(false);
            overlay.AnimateLetterbox(false, data?.letterboxOutTime ?? letterboxOutTime);
        }

        private void CaptureHome()
        {
            Transform view = targetCamera.transform;
            _home = new Pose(view.position, view.rotation);
            _homeFov = targetCamera.fieldOfView;
        }

        private void Cancel()
        {
            if (_run == null) return;
            _run.Cancel();
            _run.Dispose();
            _run = null;
        }

        private void SetShowObjects(bool showing)
        {
            foreach (GameObject hidden in hideDuringShow) hidden.SetActive(!showing);
            foreach (Behaviour paused in disableDuringShow) paused.enabled = !showing;
        }

        private void CollectActors(UnityEventBase action)
        {
            for (int i = 0; i < action.GetPersistentEventCount(); i++)
                if (action.GetPersistentTarget(i) is IShowResettable actor) _actors.Add(actor);
        }

        private static bool Crossed(float mark, float last, float time) => last < mark && time >= mark;

        private void OnDrawGizmos()
        {
            ShotPath path = new();
            for (int i = 0; i < shots.Count; i++)
            {
                ShowShot shot = shots[i];
                if (shot.path.Length == 0) continue;
                Gizmos.color = Color.HSVToRGB(i * .13f % 1f, .75f, 1f);
                DrawShot(path, shot);
#if UNITY_EDITOR
                UnityEditor.Handles.color = Gizmos.color;
                UnityEditor.Handles.Label(shot.path[0].position + Vector3.up * .4f, $"{i + 1}. {shot.name}");
#endif
            }
        }

        private static void DrawShot(ShotPath path, ShowShot shot)
        {
            path.Build(shot.path);
            path.Evaluate(0f, out Vector3 prev, out _);
            for (int step = 1; step <= GizmoSteps; step++)
            {
                path.Evaluate(step / (float)GizmoSteps, out Vector3 point, out _);
                Gizmos.DrawLine(prev, point);
                prev = point;
            }

            foreach (Transform marker in shot.path)
            {
                Gizmos.matrix = Matrix4x4.TRS(marker.position, marker.rotation, Vector3.one);
                Gizmos.DrawFrustum(Vector3.zero, shot.fov.x, 1.2f, .05f, 16f / 9f);
            }

            Gizmos.matrix = Matrix4x4.identity;
        }
    }
}
