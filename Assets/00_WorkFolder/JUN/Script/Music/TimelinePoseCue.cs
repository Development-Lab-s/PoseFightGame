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
        private const double MinimumLeadSeconds = 0.5;
        private const float PulseSeconds = 0.14f;
        private static readonly Color UppercutBlue = new Color(0.13f, 0.55f, 1f);
        private static readonly Color HookPurple = new Color(0.66f, 0.36f, 1f);
        private static readonly Color DodgeRed = new Color(1f, 0.15f, 0.20f);

        [SerializeField] private PlayableDirector _director;
        [SerializeField, FormerlySerializedAs("_square")] private UnityEngine.UI.Image _region;
        [SerializeField] private UnityEngine.UI.Image _meter;
        [SerializeField] private TMP_Text _label;
        [SerializeField, Min(0f)] private float _lateSeconds = 0.32f;

        private enum Edge { Left, Right, Top, LowerLeft, LowerRight }

        private readonly System.Random _labelRandom = new();
        private double _labelMarkerTime = double.NaN;
        private Vector2 _labelOffset;
        private MusicPlayer _musicPlayer;
        private TimelineAsset _timeline;
        private (double Time, string Label, Edge Edge, Color Tint)[] _cues =
            Array.Empty<(double, string, Edge, Color)>();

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
                    ? Array.Empty<(double, string, Edge, Color)>()
                    : track.GetMarkers().OfType<PatternMarker>()
                        .Select(marker =>
                        {
                            var style = GetStyle(marker.Pattern);
                            return (Time: marker.time, style.Label, style.Edge, style.Tint);
                        })
                        .Where(cue => cue.Label != null)
                        .OrderBy(cue => cue.Time)
                        .ToArray();
            }

            if (track != null && !track.muted)
            {
                double time = _director.time;
                double leadSeconds = _musicPlayer != null
                    ? Math.Max(MinimumLeadSeconds, _musicPlayer.EarlyWindow)
                    : MinimumLeadSeconds;
                float lateSeconds = _musicPlayer != null ? _musicPlayer.LateWindow : _lateSeconds;
                foreach (var cue in _cues)
                {
                    double remaining = cue.Time - time;
                    if (remaining < -lateSeconds) continue;
                    if (remaining > leadSeconds) break;

                    ShowRegion(cue.Edge, cue.Tint, remaining, leadSeconds);
                    ShowLabel(cue.Label, cue.Time, remaining, leadSeconds, lateSeconds);
                    return;
                }
            }

            Hide();
        }

        private void ShowRegion(Edge edge, Color tint, double remaining, double leadSeconds)
        {
            var (min, max) = edge switch
            {
                Edge.Left => (Vector2.zero, new Vector2(0.44f, 1f)),
                Edge.Right => (new Vector2(0.56f, 0f), Vector2.one),
                Edge.Top => (new Vector2(0f, 0.62f), Vector2.one),
                Edge.LowerLeft => (Vector2.zero, new Vector2(0.44f, 0.38f)),
                _ => (new Vector2(0.56f, 0f), new Vector2(1f, 0.38f)),
            };
            Stretch(_region.rectTransform, min, max);

            float fill = Mathf.Clamp01(1f - (float)(remaining / leadSeconds));
            var (fillMin, fillMax) = edge switch
            {
                Edge.Left => (Vector2.zero, new Vector2(fill, 1f)),
                Edge.Right => (new Vector2(1f - fill, 0f), Vector2.one),
                Edge.Top => (new Vector2(0f, 1f - fill), Vector2.one),
                _ => (Vector2.zero, new Vector2(1f, fill)),
            };
            Stretch(_meter.rectTransform, fillMin, fillMax);

            float pulse = remaining <= 0.0 ? Mathf.Clamp01(1f + (float)remaining / PulseSeconds) : 0f;
            _region.color = new Color(tint.r, tint.g, tint.b, 0.10f);
            _meter.color = new Color(tint.r, tint.g, tint.b, 0.30f + pulse * 0.25f);
            _region.enabled = true;
            _meter.enabled = fill > 0f;
        }

        private void ShowLabel(string label, double markerTime, double remaining, double leadSeconds, float lateSeconds)
        {
            if (!_label.enabled || _labelMarkerTime != markerTime || _label.text != label)
            {
                _labelMarkerTime = markerTime;
                _label.text = label;
                _labelOffset = new Vector2(
                    ((float)_labelRandom.NextDouble() - 0.5f) * 160f,
                    ((float)_labelRandom.NextDouble() - 0.5f) * 48f + 42f);
            }

            float elapsed = (float)(leadSeconds - remaining);
            float jump = Mathf.Clamp01(elapsed / 0.70f);
            float height = Mathf.Sin(Mathf.PI * jump) * 84f - 60f * jump * jump;
            float pop = Mathf.Clamp01(elapsed / 0.24f);
            float scale = Mathf.Lerp(0.70f, 1f, pop) + Mathf.Sin(Mathf.PI * pop) * 0.30f;
            _label.rectTransform.anchoredPosition = _labelOffset + Vector2.up * height;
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

        private void Hide()
        {
            if (_region != null) _region.enabled = false;
            if (_meter != null) _meter.enabled = false;
            if (_label != null) _label.enabled = false;
        }

        private static (string Label, Edge Edge, Color Tint) GetStyle(Pattern pattern)
        {
            if (pattern == null) return default;
            return pattern.RequiredPoses switch
            {
                PoseAction.Duck => ("DUCK", Edge.Top, DodgeRed),
                PoseAction.LeftSlip => ("SLIP LEFT", Edge.Right, DodgeRed),
                PoseAction.RightSlip => ("SLIP RIGHT", Edge.Left, DodgeRed),
                PoseAction.LeftUppercut => ("UPPER LEFT", Edge.LowerLeft, UppercutBlue),
                PoseAction.RightUppercut => ("UPPER RIGHT", Edge.LowerRight, UppercutBlue),
                PoseAction.LeftHook => ("HOOK LEFT", Edge.Left, HookPurple),
                PoseAction.RightHook => ("HOOK RIGHT", Edge.Right, HookPurple),
                _ => default,
            };
        }
    }
}
