using System;
using DG.Tweening;
using UnityEngine;

namespace _00_WorkFolder.KJS._00.Scripts.Patterns
{
    [Serializable]
    public class FadePattern : AbstractPattern
    {
        public override bool Apply(Sequence sequence, PatternViews views)
        {
            return views.ShowFade(sequence, DurationSecond);
        }

        public override void ApplyTiming()
        {
            timing = Time.time;
        }
    }
}
