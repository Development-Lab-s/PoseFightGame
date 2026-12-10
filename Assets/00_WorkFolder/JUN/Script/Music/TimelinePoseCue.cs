using System;
using System.Linq;
using Mori.PoseDetection;
using TMPro;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Serialization;
using UnityEngine.Timeline;

namespace _00_WorkFolder.JUN.Script.Music
{
    public sealed class TimelinePoseCue : MonoBehaviour
    {
        private const float PulseSeconds = 0.14f;
        private static readonly Color HookOrange = new Color32(255, 156, 86, 255);
        private static readonly Color DodgeRed = new Color(1f, 0.15f, 0.20f);

        [SerializeField] private PlayableDirector _director;
        [SerializeField, FormerlySerializedAs("_square")] private UnityEngine.UI.Image _region;
        [SerializeField] private UnityEngine.UI.Image _meter;
        [SerializeField] private TMP_Text _label;
        [SerializeField, Min(0f)] private float _lateSeconds = 0.32f;

        private enum Lane { DodgeLeft, DodgeRight, DodgeTop, HookLeft, HookRight, UppercutLeft, UppercutRight }

        private readonly System.Random _labelRandom = new();
        private double _labelMarkerTime = double.NaN;
        private Vector2 _labelOffset;
        private MusicPlayer _musicPlayer;
        private PoseTimingArrow _arrow;
        private TimelineAsset _timeline;
        private (double Time, string Label, Lane Lane, PatternMarker Marker)[] _cues =
            Array.Empty<(double, string, Lane, PatternMarker)>();

        private void Awake()
        {
            if (_director != null) _musicPlayer = _director.GetComponent<MusicPlayer>();
        }

        private void LateUpdate()
        {
            if (_label == null || _region == null || _meter == null) return;
            if (_director == null || _director.state != PlayState.Playing)
            {
                Hide();
                return;
            }

            var timeline = _director.playableAsset as TimelineAsset;
            var track = timeline == null ? null : timeline.markerTrack;
            if (_timeline != timeline)
            {
                _timeline = timeline;
                _cues = track == null
                    ? Array.Empty<(double, string, Lane, PatternMarker)>()
                    : track.GetMarkers().OfType<PatternMarker>()
                        .Select(marker =>
                        {
                            var style = GetStyle(marker.Pattern);
                            return (Time: marker.time, style.Label, style.Lane, Marker: marker);
                        })
                        .Where(cue => cue.Label != null)
                        .OrderBy(cue => cue.Time)
                        .ToArray();
            }

            if (track != null && !track.muted)
            {
                double time = _musicPlayer != null ? _musicPlayer.PlaybackTime : _director.time;
                float lateSeconds = _musicPlayer != null ? _musicPlayer.LateWindow : _lateSeconds;
                for (int i = _cues.Length - 1; i >= 0; i--)
                {
                    var cue = _cues[i];
                    float leadSeconds = _musicPlayer != null
                        ? _musicPlayer.GetCueLeadSeconds(cue.Marker)
                        : cue.Marker.MinimumCueLeadSeconds;
                    double previousTime = i > 0 ? _cues[i - 1].Time : -1.0;
                    double startTime = PoseCueTiming.GetStartTime(cue.Time, leadSeconds, previousTime);
                    if (time < startTime) continue;

                    bool pending = _musicPlayer == null || _musicPlayer.IsPending(cue.Marker);
                    if (!PoseCueTiming.HasTimeToShow(cue.Time, time, lateSeconds, pending)) break;

                    double remaining = cue.Time - time;
                    float progress = PoseCueTiming.GetProgress(cue.Time, startTime, time);
                    bool showsArrow = ShowCue(cue.Lane, remaining, progress);
                    ShowLabel(cue.Label, cue.Time, remaining, time - startTime, lateSeconds, showsArrow);
                    return;
                }
            }

            Hide();
        }

        private bool ShowCue(Lane lane, double remaining, float progress)
        {
            bool onBeat = remaining <= 0.0;
            var (start, target, tint) = lane switch
            {
                Lane.HookLeft => (new Vector2(0.21f, 0.43f), new Vector2(0.72f, 0.43f), HookOrange),
                Lane.HookRight => (new Vector2(0.79f, 0.43f), new Vector2(0.28f, 0.43f), HookOrange),
                Lane.UppercutLeft => (new Vector2(0.28f, 0.13f), new Vector2(0.28f, 0.67f), CameraPreviewView.SlipGuideColor),
                Lane.UppercutRight => (new Vector2(0.72f, 0.13f), new Vector2(0.72f, 0.67f), CameraPreviewView.SlipGuideColor),
                _ => (Vector2.zero, Vector2.zero, Color.clear),
            };

            if (start != target)
            {
                _region.enabled = false;
                _meter.enabled = false;
                if (_arrow == null) _arrow = CreateArrow();
                _arrow.Show(start, target, progress, onBeat, tint);
                return true;
            }

            if (_arrow != null) _arrow.enabled = false;
            float pulse = onBeat ? Mathf.Clamp01(1f + (float)remaining / PulseSeconds) : 0f;
            ShowDodgeRegion(lane, progress, pulse);
            return false;
        }

        private PoseTimingArrow CreateArrow()
        {
            var cue = new GameObject("Pose Timing Arrow", typeof(RectTransform), typeof(PoseTimingArrow));
            cue.layer = _label.gameObject.layer;
            var arrow = cue.GetComponent<PoseTimingArrow>();
            arrow.raycastTarget = false;
            var rect = arrow.rectTransform;
            rect.SetParent(_label.transform.parent, false);
            rect.SetSiblingIndex(_label.transform.GetSiblingIndex());
            Stretch(rect, Vector2.zero, Vector2.one);
            return arrow;
        }

        private void ShowDodgeRegion(Lane lane, float fill, float pulse)
        {
            var (min, max) = lane switch
            {
                Lane.DodgeLeft => (Vector2.zero, new Vector2(0.44f, 1f)),
                Lane.DodgeRight => (new Vector2(0.56f, 0f), Vector2.one),
                _ => (new Vector2(0f, 0.62f), Vector2.one),
            };
            Stretch(_region.rectTransform, min, max);
            var (fillMin, fillMax) = lane switch
            {
                Lane.DodgeLeft => (Vector2.zero, new Vector2(fill, 1f)),
                Lane.DodgeRight => (new Vector2(1f - fill, 0f), Vector2.one),
                _ => (new Vector2(0f, 1f - fill), Vector2.one),
            };
            Stretch(_meter.rectTransform, fillMin, fillMax);
            _region.color = new Color(DodgeRed.r, DodgeRed.g, DodgeRed.b, 0.10f);
            _meter.color = new Color(DodgeRed.r, DodgeRed.g, DodgeRed.b, 0.30f + pulse * 0.25f);
            _region.enabled = true;
            _meter.enabled = fill > 0f;
        }

        private void ShowLabel(string label, double markerTime, double remaining, double elapsedSeconds, float lateSeconds, bool showsArrow)
        {
            if (!_label.enabled || _labelMarkerTime != markerTime || _label.text != label)
            {
                _labelMarkerTime = markerTime;
                _label.text = label;
                _labelOffset = new Vector2(
                    ((float)_labelRandom.NextDouble() - 0.5f) * 160f,
                    ((float)_labelRandom.NextDouble() - 0.5f) * 48f + 42f);
            }

            float elapsed = (float)elapsedSeconds;
            float jump = Mathf.Clamp01(elapsed / 0.70f);
            float height = Mathf.Sin(Mathf.PI * jump) * 84f - 60f * jump * jump;
            float pop = Mathf.Clamp01(elapsed / 0.24f);
            float scale = Mathf.Lerp(0.70f, 1f, pop) + Mathf.Sin(Mathf.PI * pop) * 0.30f;
            _label.rectTransform.anchoredPosition = showsArrow
                ? Vector2.up * (_arrow.rectTransform.rect.height * 0.22f)
                : _labelOffset + Vector2.up * height;
            _label.rectTransform.localScale = Vector3.one * scale;
            _label.alpha = Mathf.Clamp01((float)(remaining + lateSeconds) / 0.16f);
            _label.enabled = true;
        }

        private static void Stretch(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private void OnDisable() => Hide();

        private void OnDestroy()
        {
            if (_arrow != null) Destroy(_arrow.gameObject);
        }

        private void Hide()
        {
            if (_region != null) _region.enabled = false;
            if (_meter != null) _meter.enabled = false;
            if (_label != null) _label.enabled = false;
            if (_arrow != null) _arrow.enabled = false;
        }

        internal static bool HasDirectionalCue(Pattern pattern) => GetStyle(pattern).Label != null;

        private static (string Label, Lane Lane) GetStyle(Pattern pattern)
        {
            if (pattern == null) return default;
            return pattern.RequiredPoses switch
            {
                PoseAction.Duck => ("DUCK", Lane.DodgeTop),
                PoseAction.LeftSlip => ("SLIP LEFT", Lane.DodgeRight),
                PoseAction.RightSlip => ("SLIP RIGHT", Lane.DodgeLeft),
                PoseAction.LeftUppercut => ("UPPER LEFT", Lane.UppercutLeft),
                PoseAction.RightUppercut => ("UPPER RIGHT", Lane.UppercutRight),
                PoseAction.LeftHook => ("HOOK LEFT", Lane.HookLeft),
                PoseAction.RightHook => ("HOOK RIGHT", Lane.HookRight),
                _ => default,
            };
        }
    }
}
