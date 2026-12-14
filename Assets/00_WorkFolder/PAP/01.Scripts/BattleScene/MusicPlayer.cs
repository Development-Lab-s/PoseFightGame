using System;
using System.Collections.Generic;
using _00_WorkFolder.JUN.Script.Music;
using _00_WorkFolder.PAP._01.Scripts;
using _00_WorkFolder.PAP._01.Scripts.BattleScene.Patterns;
using DG.Tweening;
using Mori.PoseDetection;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

[RequireComponent(typeof(PlayableDirector))]
public class MusicPlayer : MonoBehaviour
{
    [SerializeField] private MusicData _musicData;
    [SerializeField] private bool _playOnStart = true;
    [SerializeField] private PoseDetectionRunner _poseRunner;
    [SerializeField] private PoseCueViews _views;

    private const float PerfectWindow = 0.25f;
    private const float EarlyWindow = 0.5f;
    private const float LateWindow = 0.75f;
    private const float SideEffectMargin = 0.15f;
    private const float PoseResultGrace = 0.15f;
    private const float DuckDelay = 0.3f;
    private const float HookDelay = 0.3f;
    private const float UppercutDelay = 0.15f;
    private const PoseAction Punches = PoseAction.LeftPunch | PoseAction.RightPunch |
                                       PoseAction.LeftHook | PoseAction.RightHook |
                                       PoseAction.LeftUppercut | PoseAction.RightUppercut;

    private sealed class Note
    {
        public Pattern Asset;
        public AbstractPosePattern Pattern;
        public Sequence Sequence;
    }

    private readonly List<PatternMarker> _upcoming = new();
    private readonly List<Note> _notes = new();
    private PlayableDirector _director;
    private bool _waitingForCalibration;

    public MusicData Data => _musicData;
    public double BeatSeconds => _musicData.BeatSeconds;
    internal double PlaybackTime => _director.time;

    public event Action<Pattern, PoseAction, TimingGrade, double?> PatternJudged;
    public event Action<PoseAction> PunchWhiffed;

    public enum TimingGrade { Miss, Good, Perfect }

    private void Reset() => GetComponent<PlayableDirector>().playOnAwake = false;

    private void Awake()
    {
        _director = GetComponent<PlayableDirector>();
        _director.playOnAwake = false;
        if (BattleRecords.CurrentMusic != null) _musicData = BattleRecords.CurrentMusic;
    }

    private void OnEnable()
    {
        if (_poseRunner != null) _poseRunner.Catalog.PoseRecognized += CheckTiming;
    }

    private void OnDisable()
    {
        if (_poseRunner != null) _poseRunner.Catalog.PoseRecognized -= CheckTiming;
        _waitingForCalibration = false;
        ClearNotes();
    }

    private void Start()
    {
        if (_playOnStart && _musicData != null) Play();
    }

    public void Play()
    {
        ClearNotes();
        _waitingForCalibration = false;
        _director.Stop();

        var timeline = _musicData != null ? _musicData.Timeline : null;
        if (timeline == null)
        {
            Debug.LogWarning("Assign MusicData with a Timeline before playing.", this);
            return;
        }

        _waitingForCalibration = _poseRunner != null && !_poseRunner.Catalog.IsCalibrated;
        if (_waitingForCalibration) return;

        StopAllCoroutines();
        StartCoroutine(PlayWhenLoaded(timeline));
    }

    private System.Collections.IEnumerator PlayWhenLoaded(TimelineAsset timeline)
    {
        foreach (TrackAsset track in timeline.GetOutputTracks())
            foreach (TimelineClip clip in track.GetClips())
                if (clip.asset is AudioPlayableAsset audio && audio.clip != null)
                {
                    audio.clip.LoadAudioData();
                    while (audio.clip.loadState == AudioDataLoadState.Loading) yield return null;
                }

        LoadMarkers(timeline);
        _director.playableAsset = timeline;
        _director.timeUpdateMode = DirectorUpdateMode.DSPClock;
        _director.extrapolationMode = DirectorWrapMode.None;
        _director.initialTime = 0.0;
        _director.time = 0.0;
        _director.Play();
    }

    private void LoadMarkers(TimelineAsset timeline)
    {
        _upcoming.Clear();
        var track = timeline.markerTrack;
        if (_poseRunner == null || track == null || track.muted) return;

        foreach (var marker in track.GetMarkers())
            if (marker is PatternMarker note && note.Pattern != null && note.Pattern.RequiredPoses != PoseAction.None)
                _upcoming.Add(note);
        _upcoming.Sort((first, second) => first.time.CompareTo(second.time));
    }

    private void Update()
    {
        if (_waitingForCalibration && _poseRunner.Catalog.IsCalibrated)
            Play();

        if (_director.state != PlayState.Playing) return;
        double time = PlaybackTime;

        while (_upcoming.Count > 0 && time >= _upcoming[0].time - CueLead(_upcoming[0]))
        {
            StartPattern(_upcoming[0], (float)(_upcoming[0].time - time));
            _upcoming.RemoveAt(0);
        }
        CheckHeldDodge();
    }

    private float CueLead(PatternMarker marker) => (float)_musicData.BeatSeconds;

    private void StartPattern(PatternMarker marker, float duration)
    {
        var pattern = AbstractPosePattern.Create(marker.Pattern.RequiredPoses, duration);
        Sequence sequence = DOTween.Sequence().Pause().SetAutoKill(false).SetUpdate(true).SetLink(gameObject);
        if (_views == null || !pattern.Apply(sequence, _views))
        {
            sequence.Kill();
            return;
        }

        var note = new Note { Asset = marker.Pattern, Pattern = pattern, Sequence = sequence };
        sequence.AppendInterval(LateWindow + PoseResultGrace);
        sequence.OnComplete(() =>
        {
            if (!_notes.Contains(note)) return;
            NoteStop(note);
            if (pattern.MissOnTimeout) Judge(note, PoseAction.None, TimingGrade.Miss, null);
        });
        _notes.Add(note);
        sequence.Play();
    }

    private void CheckTiming(PoseAction action)
    {
        if (_director.state != PlayState.Playing) return;

        Note best = null;
        float bestDifference = 0f;
        float otherDifference = float.MaxValue;
        bool isPunch = (action & Punches) != 0;

        float delay = 0f;
        if (action == PoseAction.Duck) delay = DuckDelay;
        if ((action & (PoseAction.LeftHook | PoseAction.RightHook)) != 0) delay = HookDelay;
        if ((action & (PoseAction.LeftUppercut | PoseAction.RightUppercut)) != 0) delay = UppercutDelay;

        foreach (var note in _notes)
        {
            float difference = note.Pattern.DurationSecond - note.Sequence.Elapsed() + delay;
            if (difference > EarlyWindow || difference < -LateWindow) continue;
            if (!note.Pattern.AcceptsPose(action))
            {
                otherDifference = Mathf.Min(otherDifference, Mathf.Abs(difference));
                continue;
            }
            bool bestIsPerfect = best != null && Mathf.Abs(bestDifference) <= PerfectWindow;
            bool isPerfect = Mathf.Abs(difference) <= PerfectWindow;
            if (best != null && bestIsPerfect) continue;
            if (best != null && !isPerfect && difference >= bestDifference) continue;
            best = note;
            bestDifference = difference;
        }

        if (best != null && !isPunch && otherDifference + SideEffectMargin < Mathf.Abs(bestDifference))
        {
            Debug.Log($"[Timing] {action} ignored (side effect of another note)");
            best = null;
        }

        if (best == null)
        {
            if (isPunch) PunchWhiffed?.Invoke(action);
            return;
        }

        NoteStop(best);
        var grade = Mathf.Abs(bestDifference) <= PerfectWindow ? TimingGrade.Perfect : TimingGrade.Good;
        Judge(best, action, grade, -bestDifference);
    }

    private void CheckHeldDodge()
    {
        if (_poseRunner == null) return;
        PoseAction held = _poseRunner.Catalog.HeldPoses;
        if (held == PoseAction.None) return;
        foreach (var note in _notes)
        {
            float late = note.Sequence.Elapsed() - note.Pattern.DurationSecond;
            if (late < 0f || !note.Pattern.AcceptsPose(held)) continue;
            NoteStop(note);
            Judge(note, held, TimingGrade.Good, late);
            return;
        }
    }

    private void Judge(Note note, PoseAction action, TimingGrade grade, double? delta)
    {
        Debug.Log($"[Pattern] {note.Asset.name} {grade} {(delta.HasValue ? delta.Value.ToString("+0.00;-0.00") + "s" : "")} t={Time.unscaledTime:0.00}", this);
        PatternJudged?.Invoke(note.Asset, action, grade, delta);
    }

    private void NoteStop(Note note)
    {
        _notes.Remove(note);
        if (_views != null) _views.Hide(note.Sequence);
        note.Sequence.Kill();
    }

    private void ClearNotes()
    {
        while (_notes.Count > 0) NoteStop(_notes[0]);
        _upcoming.Clear();
    }
}
