using System;
using System.Collections.Generic;
using Mori.PoseDetection;
using UnityEngine;

namespace _00_WorkFolder.JUN.Script.Music
{
    public static class PoseCueTiming
    {
        private const double CompletionHoldSeconds = 0.08;
        private const PoseAction PunchActions = PoseAction.LeftPunch | PoseAction.RightPunch;

        internal static bool IsPunch(Pattern pattern) => pattern != null && pattern.AcceptsPose(PunchActions);

        // MusicData가 없을 때 쓰는 박 길이 (MusicData 기본값 100 BPM과 같다).
        public const double FallbackBeatSeconds = 60.0 / 100.0;

        public static float RoundToHalfBeats(double beats)
            => Mathf.Max(0.5f, (float)(Math.Round(beats * 2.0, MidpointRounding.AwayFromZero) / 2.0));

        // 큐 리드(초) = 리드 박 수 × 박 길이. 노트가 반박 격자 위에 있으면 큐도 반박 격자 위에서 뜬다.
        // 판정 시작(earlyWindow)보다 늦게 뜨면 안 되니까, 짧으면 반박 단위로 올린다.
        internal static double GetLeadSeconds(PatternMarker marker, double beatSeconds, float earlyWindow)
        {
            double halfBeat = beatSeconds / 2.0;
            double lead = marker.GetCueLeadBeats(beatSeconds) * beatSeconds;
            return lead >= earlyWindow ? lead : Math.Ceiling(earlyWindow / halfBeat - 1e-6) * halfBeat;
        }

        internal static double GetStartTime(double targetTime, double leadSeconds)
            => Math.Max(0.0, targetTime - leadSeconds);

        internal static bool HasTimeToShow(double targetTime, double time, float lateSeconds, bool keepLateWindow)
        {
            double hold = keepLateWindow ? Math.Max(lateSeconds, CompletionHoldSeconds) : CompletionHoldSeconds;
            return time <= targetTime + hold;
        }

        internal static float GetProgress(double targetTime, double startTime, double time)
            => time >= targetTime ? 1f : Mathf.Clamp01((float)((time - startTime) / (targetTime - startTime)));

        public static double GetMarkerStartTime(PatternMarker marker, MusicPlayer player)
        {
            double lead = player != null
                ? player.GetCueLeadSeconds(marker)
                : GetLeadSeconds(marker, FallbackBeatSeconds, 0f);
            return GetStartTime(marker.time, lead);
        }

        internal static int SlotOffset(int index) => index % 2 == 0 ? -(index / 2) : (index + 1) / 2;
    }

    internal sealed class PoseCueViews<T> where T : class
    {
        private sealed class Slot
        {
            public T View;
            public PatternMarker Marker;
            public bool Used;
        }

        private readonly List<Slot> _slots = new();
        private readonly Func<int, T> _create;
        private readonly Action<T> _hide;

        public PoseCueViews(Func<int, T> create, Action<T> hide)
        {
            _create = create;
            _hide = hide;
        }

        public T Show(PatternMarker marker)
        {
            int free = -1;
            for (int i = 0; i < _slots.Count; i++)
            {
                var slot = _slots[i];
                if (slot.Marker == marker)
                {
                    slot.Used = true;
                    return slot.View;
                }
                if (free < 0 && slot.Marker == null) free = i;
            }

            if (free < 0)
            {
                free = _slots.Count;
                _slots.Add(new Slot { View = _create(free) });
            }

            var assigned = _slots[free];
            assigned.Marker = marker;
            assigned.Used = true;
            return assigned.View;
        }

        public void EndFrame()
        {
            foreach (var slot in _slots)
            {
                if (!slot.Used && slot.Marker != null)
                {
                    _hide(slot.View);
                    slot.Marker = null;
                }
                slot.Used = false;
            }
        }

        public void DestroyViews(Action<T> destroy)
        {
            foreach (var slot in _slots) destroy(slot.View);
            _slots.Clear();
        }
    }
}
