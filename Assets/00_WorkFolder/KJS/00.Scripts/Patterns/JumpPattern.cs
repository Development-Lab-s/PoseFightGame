using System;
using UnityEngine;

namespace _00_WorkFolder.KJS._00.Scripts.Patterns
{
    [Serializable]
    public class JumpPattern : AbstractPattern
    {
        public override bool Apply(DG.Tweening.Sequence sequence, PatternViews views)
        {
            return views.ShowJump(sequence, DurationSecond);
        }
 
        public override void ApplyTiming()
        {
            timing = Time.time;
        }
    }
}
