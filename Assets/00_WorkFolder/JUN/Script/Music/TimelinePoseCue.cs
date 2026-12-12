using System;
using System.Linq;
using Mori.PoseDetection;
using TMPro;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Serialization;
using UnityEngine.Timeline;
using UnityEngine.UI;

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

        private sealed class CueView
        {
            public int Index;
            public TMP_Text Label;
            public Image Region;
            public Image Meter;
            public PoseTimingArrow Arrow;
        }

        private MusicPlayer _musicPlayer;
        private PoseCueViews<CueView> _views;
        private TimelineAsset _timeline;
        private (double Time, string Label, Lane Lane, PatternMarker Marker)[] _cues =
            Array.Empty<(double, string, Lane, PatternMarker)>();

        private void Awake()
        {
            if (_director != null) _musicPlayer = _director.GetComponent<MusicPlayer>();
            _views = new PoseCueViews<CueView>(CreateView, Hide);
        }

        private void LateUpdate()
        {
            if (_label == null || _region == null || _meter == null) return;
            if (_director == null || _director.state != PlayState.Playing)
            {
                _views.EndFrame();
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
                bool hasLaterCue = false;
                for (int i = _cues.Length - 1; i >= 0; i--)
                {
                    var cue = _cues[i];
                    float leadSeconds = _musicPlayer != null
                        ? _musicPlayer.GetCueLeadSeconds(cue.Marker)
                        : cue.Marker.MinimumCueLeadSeconds;
                    double startTime = PoseCueTiming.GetStartTime(cue.Time, leadSeconds, cue.Marker.CueStartAdvanceSeconds);
                    if (time < startTime) continue;

                    bool keepLateWindow = !hasLaterCue && (_musicPlayer == null || _musicPlayer.IsPending(cue.Marker));
                    hasLaterCue = true;
                    if (!PoseCueTiming.HasTimeToShow(cue.Time, time, lateSeconds, keepLateWindow)) continue;

                    double remaining = cue.Time - time;
                    float progress = PoseCueTiming.GetProgress(cue.Time, startTime, time);
                    var view = _views.Show(cue.Marker);
                    ShowCue(view, cue.Lane, remaining, progress);
                    ShowLabel(view, cue.Label, time - startTime);
                }
            }

            _views.EndFrame();
        }

        private void ShowCue(CueView view, Lane lane, double remaining, float progress)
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
                view.Region.enabled = false;
                view.Meter.enabled = false;
                float spacing = 0.13f * PoseCueTiming.SlotOffset(view.Index);
                bool horizontal = lane == Lane.HookLeft || lane == Lane.HookRight;
                float axis = horizontal ? start.y : start.x;
                spacing = Mathf.Clamp(spacing, 0.08f - axis, 0.92f - axis);
                Vector2 shift = horizontal ? new Vector2(0f, spacing) : new Vector2(spacing, 0f);
                if (view.Arrow == null) view.Arrow = CreateArrow(view.Label);
                view.Arrow.Show(start + shift, target + shift, progress, onBeat, tint);
                return;
            }

            if (view.Arrow != null) view.Arrow.enabled = false;
            float pulse = onBeat ? Mathf.Clamp01(1f + (float)remaining / PulseSeconds) : 0f;
            ShowDodgeRegion(view, lane, progress, pulse);
        }

        private CueView CreateView(int index)
        {
            if (index == 0) return new CueView { Label = _label, Region = _region, Meter = _meter };

            var region = Instantiate(_region, _region.transform.parent, false);
            var meter = _meter.transform.parent == _region.transform
                ? region.transform.GetChild(_meter.transform.GetSiblingIndex()).GetComponent<Image>()
                : Instantiate(_meter, region.transform, false);
            var label = CreateLabel();
            return new CueView { Index = index, Label = label, Region = region, Meter = meter };
        }

        private TextMeshProUGUI CreateLabel()
        {
            // In BattleScene the source label's GameObject also owns this renderer.
            var labelObject = new GameObject("Pose Timing Cue Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            labelObject.layer = _label.gameObject.layer;
            var label = labelObject.GetComponent<TextMeshProUGUI>();
            var rect = label.rectTransform;
            rect.SetParent(_label.transform.parent, false);
            rect.anchorMin = _label.rectTransform.anchorMin;
            rect.anchorMax = _label.rectTransform.anchorMax;
            rect.pivot = _label.rectTransform.pivot;

            label.font = _label.font;
            label.fontSharedMaterial = _label.fontSharedMaterial;
            label.fontStyle = _label.fontStyle;
            label.fontSize = _label.fontSize;
            label.fontSizeMin = _label.fontSizeMin;
            label.fontSizeMax = _label.fontSizeMax;
            label.alignment = _label.alignment;
            label.color = _label.color;
            label.raycastTarget = false;
            label.enabled = false;
            return label;
        }

        private static PoseTimingArrow CreateArrow(TMP_Text label)
        {
            var cue = new GameObject("Pose Timing Arrow", typeof(RectTransform), typeof(PoseTimingArrow));
            cue.layer = label.gameObject.layer;
            var arrow = cue.GetComponent<PoseTimingArrow>();
            arrow.raycastTarget = false;
            var rect = arrow.rectTransform;
            rect.SetParent(label.transform.parent, false);
            rect.SetSiblingIndex(label.transform.GetSiblingIndex());
            Stretch(rect, Vector2.zero, Vector2.one);
            return arrow;
        }

        private static void ShowDodgeRegion(CueView view, Lane lane, float fill, float pulse)
        {
            var (min, max) = lane switch
            {
                Lane.DodgeLeft => (Vector2.zero, new Vector2(0.44f, 1f)),
                Lane.DodgeRight => (new Vector2(0.56f, 0f), Vector2.one),
                _ => (new Vector2(0f, 0.62f), Vector2.one),
            };
            Stretch(view.Region.rectTransform, min, max);
            var (fillMin, fillMax) = lane switch
            {
                Lane.DodgeLeft => (Vector2.zero, new Vector2(fill, 1f)),
                Lane.DodgeRight => (new Vector2(1f - fill, 0f), Vector2.one),
                _ => (new Vector2(0f, 1f - fill), Vector2.one),
            };
            Stretch(view.Meter.rectTransform, fillMin, fillMax);
            view.Region.color = new Color(DodgeRed.r, DodgeRed.g, DodgeRed.b, 0.10f);
            view.Meter.color = new Color(DodgeRed.r, DodgeRed.g, DodgeRed.b, 0.30f + pulse * 0.25f);
            view.Region.enabled = true;
            view.Meter.enabled = fill > 0f;
        }

        private static void ShowLabel(CueView view, string label, double elapsedSeconds)
        {
            var text = view.Label;
            if (text.text != label) text.text = label;
            float pop = Mathf.Clamp01((float)elapsedSeconds / 0.24f);
            var parent = (RectTransform)text.transform.parent;
            int column = PoseCueTiming.SlotOffset(view.Index % 3);
            float row = 0.24f + 0.10f * (view.Index / 3);
            text.rectTransform.anchoredPosition = new Vector2(parent.rect.width * 0.29f * column, parent.rect.height * row);
            text.rectTransform.sizeDelta = new Vector2(parent.rect.width * 0.33f, parent.rect.height * 0.12f);
            text.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.65f, 0.80f, pop);
            text.enableAutoSizing = true;
            text.alpha = 1f;
            text.enabled = true;
        }

        private static void Stretch(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private void OnDisable() => _views?.EndFrame();

        private void OnDestroy()
        {
            _views?.DestroyViews(view =>
            {
                if (view.Arrow != null) Destroy(view.Arrow.gameObject);
                if (view.Index == 0) return;
                if (view.Label != null) Destroy(view.Label.gameObject);
                if (view.Region != null) Destroy(view.Region.gameObject);
            });
        }

        private static void Hide(CueView view)
        {
            if (view.Region != null) view.Region.enabled = false;
            if (view.Meter != null) view.Meter.enabled = false;
            if (view.Label != null) view.Label.enabled = false;
            if (view.Arrow != null) view.Arrow.enabled = false;
        }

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
