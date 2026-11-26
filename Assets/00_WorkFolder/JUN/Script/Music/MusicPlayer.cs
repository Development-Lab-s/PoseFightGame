using System;
using System.Collections.Generic;
using _00_WorkFolder.JUN.Script.Music;
using Mori.PoseDetection;
using UnityEngine;
using UnityEngine.Playables;

[RequireComponent(typeof(PlayableDirector))]
public class MusicPlayer : MonoBehaviour, INotificationReceiver
{
    [SerializeField] private MusicData _musicData;
    [SerializeField] private bool _playOnStart = true;
    [SerializeField] private PoseDetectionRunner _poseRunner;
    [SerializeField, Min(0f)] private float _perfectWindow = 0.13f;
    [SerializeField, Min(0f)] private float _earlyWindow = 0.40f;
    [SerializeField, Min(0f)] private float _lateWindow = 0.32f;
    [SerializeField] private RectTransform _punchTarget;
    [SerializeField] private RectTransform _punchApproach;
    [SerializeField, Min(0.01f)] private float _punchRingLead = 1.2f;

    private const double PoseResultGrace = 0.15;
    private const PoseAction PunchActions = PoseAction.LeftPunch | PoseAction.RightPunch;
    private readonly List<PatternMarker> _pending = new List<PatternMarker>();
    private PlayableDirector _director;
    private bool _waitingForCalibration;
    private Vector3 _punchApproachStartScale;

    public MusicData Data => _musicData;
    public event Action<Pattern, double> PatternReached;
    public event Action<Pattern, PoseAction, TimingGrade, double?> PatternJudged;

    public enum TimingGrade { Miss, Good, Perfect }

    // Use this player's Start or Play to begin playback.
    private void Reset() => GetComponent<PlayableDirector>().playOnAwake = false;
    private void Awake()
    {
        _director = GetComponent<PlayableDirector>();
        _director.playOnAwake = false;
        if (_punchApproach != null) _punchApproachStartScale = _punchApproach.localScale;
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
        if (_playOnStart && _musicData != null)
            Play();
    }

    public void Play()
    {
        _pending.Clear();
        _waitingForCalibration = false;
        _director.Stop(); // Reset one-shot markers before replaying.

        if (_musicData == null || _musicData.Timeline == null)
        {
            Debug.LogWarning("Assign MusicData with a Timeline before playing.", this);
            return;
        }

        if (_poseRunner != null && !_poseRunner.Catalog.IsCalibrated)
        {
            _waitingForCalibration = true;
            return;
        }

        var timeline = _musicData.Timeline;
        var markers = timeline.markerTrack;
        if (_poseRunner != null && markers != null && !markers.muted)
        {
            foreach (var marker in markers.GetMarkers())
                if (marker is PatternMarker note && note.Pattern != null && note.Pattern.RequiredPoses != PoseAction.None)
                    _pending.Add(note);
            _pending.Sort((first, second) => first.time.CompareTo(second.time));
        }

        _director.playableAsset = timeline;
        _director.timeUpdateMode = DirectorUpdateMode.DSPClock;
        _director.extrapolationMode = DirectorWrapMode.None;
        _director.initialTime = 0.0;
        _director.time = 0.0;
        _director.Play();
    }

    private void Update()
    {
        if (_waitingForCalibration && _poseRunner != null && _poseRunner.Catalog.IsCalibrated)
            Play();

        if (_director.state != PlayState.Playing) return;
        while (_pending.Count > 0 && _director.time - _pending[0].time > _lateWindow + PoseResultGrace)
            Resolve(0, PoseAction.None, TimingGrade.Miss, null);
    }

    private void LateUpdate()
    {
        if (_punchTarget == null || _punchApproach == null) return;

        if (_director.state == PlayState.Playing)
        {
            foreach (var note in _pending)
            {
                double remaining = note.time - _director.time;
                if (remaining > _punchRingLead) break;
                if ((note.Pattern.RequiredPoses & PunchActions) == 0) continue;

                float progress = 1f - Mathf.Clamp01((float)(remaining / _punchRingLead));
                _punchApproach.localScale = Vector3.Lerp(_punchApproachStartScale, Vector3.one, progress);
                if (!_punchTarget.gameObject.activeSelf) _punchTarget.gameObject.SetActive(true);
                return;
            }
        }

        if (_punchTarget.gameObject.activeSelf) _punchTarget.gameObject.SetActive(false);
    }

    private void JudgePose(PoseAction action, long timestamp)
    {
        if (_director.state != PlayState.Playing || _pending.Count == 0) return;

        double inputTime = _director.time - _poseRunner.SecondsSinceFrame(timestamp);
        if (inputTime < 0.0) return;
        int match = -1;
        double bestError = double.PositiveInfinity;
        double matchedDelta = 0.0;
        for (int i = 0; i < _pending.Count; i++)
        {
            var note = _pending[i];
            double delta = inputTime - note.time;
            if (delta < -_earlyWindow) break;
            double error = Math.Abs(delta);
            if (delta > _lateWindow || error >= bestError || (note.Pattern.RequiredPoses & action) == 0)
                continue;

            match = i;
            bestError = error;
            matchedDelta = delta;
        }

        if (match >= 0)
            Resolve(match, action, bestError <= _perfectWindow ? TimingGrade.Perfect : TimingGrade.Good, matchedDelta);
    }

    private void Resolve(int index, PoseAction action, TimingGrade grade, double? delta)
    {
        var note = _pending[index];
        _pending.RemoveAt(index);
        string input = delta.HasValue ? $" | {action} {delta.Value * 1000:+0;-0;0}ms" : "";
        Debug.Log($"[TimelinePose] {note.Pattern.name} {grade} | target {note.time:F3}s{input}", this);
        PatternJudged?.Invoke(note.Pattern, action, grade, delta);
    }

    // The main Markers track sends its notifications to the Director's GameObject.
    public void OnNotify(Playable origin, INotification notification, object context)
    {
        if (!Application.isPlaying || !isActiveAndEnabled || _musicData == null ||
            notification is not PatternMarker marker)
            return;

        Pattern pattern = marker.Pattern;
        if (pattern == null)
        {
            Debug.LogWarning($"Assign a pattern to the marker at {marker.time:F3}s.", this);
            return;
        }

        // Share the authored target time, even when the frame receives it slightly later.
        PatternReached?.Invoke(pattern, marker.time);
        Debug.Log($"{pattern.name} | target {marker.time:F3}s", this);
    }
}
