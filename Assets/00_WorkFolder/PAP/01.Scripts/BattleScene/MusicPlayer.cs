using System;
using System.Collections.Generic;
using _00_WorkFolder.JUN.Script.Music;
using _00_WorkFolder.PAP._01.Scripts.BattleScene.Patterns;
using DG.Tweening;
using Mori.PoseDetection;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

// 음악(타임라인) 재생 + 패턴 관리. KJS PatternManager와 같은 흐름이다.
//  1. 마커 시간보다 큐 시간만큼 먼저 패턴을 만들고 Apply(sequence, views)로 화면에 띄운다
//  2. 포즈 신호가 오면 CheckTiming: 남은 시간(difference)으로 PERFECT / GOOD
//  3. 시퀀스가 끝날 때까지 못 맞추면 MISS
//  펀치는 패턴이 없어도 신호만 오면 쏜다 (PunchWhiffed, 판정 없음)
[RequireComponent(typeof(PlayableDirector))]
public class MusicPlayer : MonoBehaviour
{
    [SerializeField] private MusicData _musicData;
    [SerializeField] private bool _playOnStart = true;
    [SerializeField] private PoseDetectionRunner _poseRunner;
    [SerializeField] private PoseCueViews _views;

    // 판정 시간 (초). 일찍 받아 주는 시간이 길면 큐가 뜨자마자 엉뚱한 동작에 노트가 먹혀서 사라짐
    // 인식은 실제 동작보다 0.1~0.2초 늦게 들어와서 늦은 쪽을 더 넉넉하게
    private const float PerfectWindow = 0.25f;   // 타이밍과 이 안으로 차이 나면 PERFECT
    private const float EarlyWindow = 0.3f;      // 이만큼 일찍까지 GOOD
    private const float LateWindow = 0.5f;       // 이만큼 늦게까지 GOOD
    private const float PoseResultGrace = 0.15f;   // 카메라·인식이 늦게 들어오는 것까지 기다려 주는 시간
    private const PoseAction Punches = PoseAction.LeftPunch | PoseAction.RightPunch |
                                       PoseAction.LeftHook | PoseAction.RightHook |
                                       PoseAction.LeftUppercut | PoseAction.RightUppercut;

    private sealed class Note
    {
        public Pattern Asset;
        public AbstractPosePattern Pattern;
        public Sequence Sequence;
    }

    private readonly List<PatternMarker> _upcoming = new();   // 아직 안 뜬 마커 (시간순)
    private readonly List<Note> _notes = new();               // 화면에 떠서 판정 기다리는 패턴
    private PlayableDirector _director;
    private bool _waitingForCalibration;
    private double _lastTime;

    public MusicData Data => _musicData;
    public double BeatSeconds => _musicData.BeatSeconds;   // 한 박 길이 (JUN CueLeadTimeDrawer가 씀)
    internal double PlaybackTime
    {
        get
        {
            double time = _director.time;
            double duration = _director.duration;
            return _director.extrapolationMode == DirectorWrapMode.Loop && duration > 0.0 ? time % duration : time;
        }
    }

    public event Action<Pattern, PoseAction, TimingGrade, double?> PatternJudged;
    public event Action<PoseAction> PunchWhiffed;   // 패턴 없이 지른 펀치

    public enum TimingGrade { Miss, Good, Perfect }

    private void Reset() => GetComponent<PlayableDirector>().playOnAwake = false;

    private void Awake()
    {
        _director = GetComponent<PlayableDirector>();
        _director.playOnAwake = false;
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

        LoadMarkers(timeline);
        _lastTime = 0.0;
        _director.playableAsset = timeline;
        _director.timeUpdateMode = DirectorUpdateMode.DSPClock;
        _director.extrapolationMode = _musicData.Loop ? DirectorWrapMode.Loop : DirectorWrapMode.None;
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
        // 루프로 처음으로 돌아감. 시간이 살짝 뒤로 튀는 걸로 다시 불러오면 노트가 두 번 떠서 1초 이상 돌아갔을 때만
        if (time + 1.0 < _lastTime && _director.playableAsset is TimelineAsset timeline) LoadMarkers(timeline);
        _lastTime = time;

        while (_upcoming.Count > 0 && time >= _upcoming[0].time - CueLead(_upcoming[0]))
        {
            StartPattern(_upcoming[0], (float)(_upcoming[0].time - time));
            _upcoming.RemoveAt(0);
        }
        CheckHeldDodge();
    }

    // 큐는 모든 노트가 똑같이 한 박 전에 뜬다 (마커마다 따로 적은 값은 안 씀)
    private float CueLead(PatternMarker marker) => (float)_musicData.BeatSeconds;

    // KJS StartGame의 패턴 하나 부분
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
        sequence.AppendInterval(LateWindow + PoseResultGrace);   // 늦게 맞춘 것까지 받아 주는 시간
        sequence.OnComplete(() =>
        {
            if (!_notes.Contains(note)) return;
            NoteStop(note);
            if (pattern.MissOnTimeout) Judge(note, PoseAction.None, TimingGrade.Miss, null);
        });
        _notes.Add(note);
        sequence.Play();
    }

    // 포즈 신호가 왔을 때 (KJS CheckTiming)
    private void CheckTiming(PoseAction action)
    {
        if (_director.state != PlayState.Playing) return;

        Note best = null;
        float bestDifference = 0f;
        foreach (var note in _notes)
        {
            if (!note.Pattern.AcceptsPose(action)) continue;
            float difference = note.Pattern.DurationSecond - note.Sequence.Elapsed();   // + 일찍 / - 늦게
            if (difference > EarlyWindow || difference < -LateWindow) continue;
            if (best != null && Mathf.Abs(difference) >= Mathf.Abs(bestDifference)) continue;
            best = note;
            bestDifference = difference;
        }

        if (best == null)
        {
            if ((action & Punches) != 0) PunchWhiffed?.Invoke(action);   // 판정 없이 쏘기만
            return;
        }

        NoteStop(best);
        var grade = Mathf.Abs(bestDifference) <= PerfectWindow ? TimingGrade.Perfect : TimingGrade.Good;
        Judge(best, action, grade, -bestDifference);
    }

    // 보정: 덕/슬립을 미리 하고 버티고 있어도 타이밍이 지나면 피한 걸로 인정 (GOOD)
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
        Debug.Log($"[Pattern] {note.Asset.name} {grade}", this);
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
