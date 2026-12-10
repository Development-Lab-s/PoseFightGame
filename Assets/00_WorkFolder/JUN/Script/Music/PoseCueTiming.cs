using System;
using Mori.PoseDetection;
using UnityEngine;
using UnityEngine.Timeline;

namespace _00_WorkFolder.JUN.Script.Music
{
    public static class PoseCueTiming
    {
        private const double CompletionHoldSeconds = 0.08;
        private const PoseAction PunchActions = PoseAction.LeftPunch | PoseAction.RightPunch;

        internal static bool IsPunch(Pattern pattern) => pattern != null && pattern.AcceptsPose(PunchActions);

        internal static double GetStartTime(double targetTime, float leadSeconds, double previousTargetTime)
        {
            double start = Math.Max(0.0, targetTime - leadSeconds);
            if (previousTargetTime >= 0.0)
            {
                double gap = targetTime - previousTargetTime;
                start = Math.Max(start, previousTargetTime + Math.Min(CompletionHoldSeconds, gap * 0.5));
            }

            return Math.Min(start, targetTime);
        }

        internal static bool HasTimeToShow(double targetTime, double time, float lateSeconds, bool pending)
        {
            double hold = pending ? Math.Max(lateSeconds, CompletionHoldSeconds) : CompletionHoldSeconds;
            return time <= targetTime + hold;
        }

        internal static float GetProgress(double targetTime, double startTime, double time)
            => time >= targetTime ? 1f : Mathf.Clamp01((float)((time - startTime) / (targetTime - startTime)));

        public static double GetMarkerStartTime(PatternMarker marker, MusicPlayer player)
        {
            var track = marker.parent;
            bool isPunch = IsPunch(marker.Pattern);
            double previous = -1.0;
            if (track != null)
            {
                foreach (var item in track.GetMarkers())
                {
                    if (item is not PatternMarker other || other.time >= marker.time || other.time <= previous)
                        continue;
                    if (isPunch ? IsPunch(other.Pattern) : TimelinePoseCue.HasDirectionalCue(other.Pattern))
                        previous = other.time;
                }
            }

            float lead = player != null ? player.GetCueLeadSeconds(marker) : marker.MinimumCueLeadSeconds;
            return GetStartTime(marker.time, lead, previous);
        }
    }
}
