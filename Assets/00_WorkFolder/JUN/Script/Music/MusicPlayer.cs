using System;
using System.Collections.Generic;
using _00_WorkFolder.JUN.Script.Music;
using _00_WorkFolder.KJS._00.Scripts.Patterns;
using Mori.PoseDetection;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

[RequireComponent(typeof(PlayableDirector))]
public class MusicPlayer : MonoBehaviour, INotificationReceiver
{
    [SerializeField] private MusicData _musicData;
    [SerializeField] private bool _playOnStart = true;
    [SerializeField] private PoseDetectionRunner _poseRunner;
    [SerializeField, Min(0f)] private float _perfectWindow = 0.22f;
    [SerializeField, Min(0f)] private float _earlyWindow = 0.55f;
    [SerializeField, Min(0f)] private float _lateWindow = 0.50f;
    [SerializeField] private RectTransform _punchTarget;
    [SerializeField] private RectTransform _punchApproach;

    private const double PoseResultGrace = 0.15;
    private const PoseAction PunchActions = PoseAction.LeftPunch | PoseAction.RightPunch;
    private readonly List<PatternMarker> _pending = new();
    private PlayableDirector _director;
    private bool _waitingForCalibration;
    private bool _pausedForSettings;
    private double _lastPlaybackTime;
    private Vector3 _punchApproachStartScale;
    private PunchTimingRing _punchApproachRing;

    public MusicData Data => _musicData;
    internal double PlaybackTime
    {
        get
        {
            double time = _director.time;
            double duration = _director.duration;
            return _director.extrapolationMode == DirectorWrapMode.Loop && duration > 0.0
                ? time % duration
                : time;
        }
    }
    internal float GetCueLeadSeconds(PatternMarker marker) => Mathf.Max(marker.MinimumCueLeadSeconds, _earlyWindow);
    internal float LateWindow => _lateWindow;
    internal bool IsPending(PatternMarker marker) => _pending.Contains(marker);   // 판정 끝난 큐는 화면에서 바로 뺀다 (연타용)
    public event Action<Pattern, double> PatternReached;
    public event Action<Pattern, PoseAction, TimingGrade, double?> PatternJudged;

    public enum TimingGrade { Miss, Good, Perfect }

    private void Reset() => GetComponent<PlayableDirector>().playOnAwake = false;

    private void Awake()
    {
        _director = GetComponent<PlayableDirector>();
        _director.playOnAwake = false;
        if (_punchApproach != null)
        {
            _punchApproachStartScale = _punchApproach.localScale;
            _punchApproachRing = _punchApproach.GetComponent<PunchTimingRing>();
        }
        if (_punchTarget != null) _punchTarget.gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        if (_poseRunner != null) _poseRunner.Catalog.PoseRecognized += JudgePose;
    }

    private void OnDisable()
    {
        if (_poseRunner != null) _poseRunner.Catalog.PoseRecognized -= JudgePose;
        _waitingForCalibration = false;
        _pending.Clear();
        if (_punchTarget != null) _punchTarget.gameObject.SetActive(false);
    }

    private void Start()
    {
        if (_playOnStart && _musicData != null) Play();
    }

    public void Play()
    {
        _pending.Clear();
        _waitingForCalibration = false;
        _pausedForSettings = false;
        _director.Stop(); // Reset one-shot markers before replaying.

        var timeline = _musicData != null ? _musicData.Timeline : null;
        if (timeline == null)
        {
            Debug.LogWarning("Assign MusicData with a Timeline before playing.", this);
            return;
        }

        _waitingForCalibration = _poseRunner != null && !_poseRunner.Catalog.IsCalibrated;
        if (_waitingForCalibration) return;

        LoadPendingMarkers(timeline);
        _lastPlaybackTime = 0.0;
        _director.playableAsset = timeline;
        _director.timeUpdateMode = DirectorUpdateMode.DSPClock;
        _director.extrapolationMode = _musicData.Loop ? DirectorWrapMode.Loop : DirectorWrapMode.None;
        _director.initialTime = 0.0;
        _director.time = 0.0;
        _director.Play();
    }

    private void LoadPendingMarkers(TimelineAsset timeline)
    {
        var track = timeline.markerTrack;
        if (_poseRunner == null || track == null || track.muted) return;

        foreach (var marker in track.GetMarkers())
            if (marker is PatternMarker note && note.Pattern != null && note.Pattern.RequiredPoses != PoseAction.None)
                _pending.Add(note);
        _pending.Sort((first, second) => first.time.CompareTo(second.time));
    }

    private void RefreshLoop(double time)
    {
        if (time < _lastPlaybackTime && _director.extrapolationMode == DirectorWrapMode.Loop &&
            _director.playableAsset is TimelineAsset timeline)
        {
            while (_pending.Count > 0)
                Resolve(0, PoseAction.None, TimingGrade.Miss, null);
            LoadPendingMarkers(timeline);
        }

        _lastPlaybackTime = time;
    }

    private void Update()
    {
        if (_poseRunner != null && _poseRunner.Catalog.IsSettingsOpen)
        {
            if (_director.state == PlayState.Playing)
            {
                _director.Pause();
                _pausedForSettings = true;
            }
            return;
        }

        if (_pausedForSettings)
        {
            _pausedForSettings = false;
            _director.Resume();
        }

        if (_waitingForCalibration && _poseRunner != null && _poseRunner.Catalog.IsCalibrated)
            Play();

        if (_director.state != PlayState.Playing) return;
        double time = PlaybackTime;
        RefreshLoop(time);
        while (_pending.Count > 0 && time - _pending[0].time > _lateWindow + PoseResultGrace)
            Resolve(0, PoseAction.None, TimingGrade.Miss, null);
        JudgeHeldDodge(time);
    }

    // 보정: 덕/슬립을 미리 해두고 버티고 있어도 타격 시점이 되면 피한 걸로 인정 (GOOD)
    // HeldPoses엔 덕/슬립만 들어가서 펀치 마커엔 영향 없음
    private void JudgeHeldDodge(double time)
    {
        if (_poseRunner == null) return;
        PoseAction held = _poseRunner.Catalog.HeldPoses;
        if (held == PoseAction.None) return;
        for (int i = 0; i < _pending.Count; i++)
        {
            double delta = time - _pending[i].time;
            if (delta < 0.0) break;
            if (!_pending[i].Pattern.AcceptsPose(held)) continue;
            Resolve(i, held, TimingGrade.Good, delta);
            return;
        }
    }

    private void LateUpdate()
    {
        if (_punchTarget == null || _punchApproach == null) return;

        var target = _punchTarget.gameObject;
        if (_director.state == PlayState.Playing)
        {
            double time = PlaybackTime;
            foreach (var note in _pending)
            {
                double remaining = note.time - time;
                if (remaining < -_lateWindow || !note.Pattern.AcceptsPose(PunchActions)) continue;
                float leadSeconds = GetCueLeadSeconds(note);
                if (remaining > leadSeconds) continue;

                float progress = remaining <= 0.0 ? 1f : 1f - Mathf.Clamp01((float)(remaining / leadSeconds));
                _punchApproach.localScale = Vector3.Lerp(_punchApproachStartScale, Vector3.one, progress);
                if (_punchApproachRing != null) _punchApproachRing.SetAligned(remaining <= 0.0);
                target.SetActive(true);
                return;
            }
        }

        target.SetActive(false);
    }

    private void JudgePose(PoseAction action, long timestamp)
    {
        if (_director.state != PlayState.Playing) return;

        double time = PlaybackTime;
        RefreshLoop(time);
        double inputTime = time - _poseRunner.SecondsSinceFrame(timestamp);
        if (inputTime < 0.0) return;
        int closestMarker = -1;
        double closestDelta = double.PositiveInfinity;
        for (int i = 0; i < _pending.Count; i++)
        {
            var note = _pending[i];
            double delta = inputTime - note.time;
            if (delta < -_earlyWindow) break;
            if (delta > _lateWindow || Math.Abs(delta) >= Math.Abs(closestDelta) || !note.Pattern.AcceptsPose(action))
                continue;

            closestMarker = i;
            closestDelta = delta;
        }

        if (closestMarker < 0) return;

        var grade = Math.Abs(closestDelta) <= _perfectWindow ? TimingGrade.Perfect : TimingGrade.Good;
        Resolve(closestMarker, action, grade, closestDelta);
    }

    private void Resolve(int index, PoseAction action, TimingGrade grade, double? delta)
    {
        var note = _pending[index];
        _pending.RemoveAt(index);
        Debug.Log($"[TimelinePose] {note.Pattern.name} {grade} | target {note.time:F3}s", this);
        PatternJudged?.Invoke(note.Pattern, action, grade, delta);
    }

    // The main Markers track sends its notifications to the Director's GameObject.
    public void OnNotify(Playable origin, INotification notification, object context)
    {
        if (!Application.isPlaying || !isActiveAndEnabled || notification is not PatternMarker marker)
            return;

        Pattern pattern = marker.Pattern;
        if (pattern == null)
        {
            Debug.LogWarning($"Assign a pattern to the marker at {marker.time:F3}s.", this);
            return;
        }

        // Share the authored target time, even when the frame receives it slightly later.
        PatternReached?.Invoke(pattern, marker.time);
    }
}
