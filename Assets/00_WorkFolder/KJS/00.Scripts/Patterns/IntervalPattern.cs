using System;
using DG.Tweening;
using UnityEngine;

namespace _00_WorkFolder.KJS._00.Scripts.Patterns
{
    [Serializable]
    public sealed class IntervalPattern : AbstractPattern
    {
        public override bool AcceptsTimingInput => false;

        public override bool Apply(Sequence sequence, PatternViews views)
        {
            if (DurationSecond <= 0f) return false;

            sequence.AppendInterval(DurationSecond);
            return true;
        }

        public override void ApplyTiming()
        {
            timing = Time.time;
        }
    }
}
