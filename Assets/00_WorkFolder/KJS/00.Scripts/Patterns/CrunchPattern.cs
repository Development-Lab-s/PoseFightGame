using System;
using DG.Tweening;
using UnityEngine;

namespace _00_WorkFolder.KJS._00.Scripts.Patterns
{
    [Serializable]
    
    public class CrunchPattern : AbstractPattern
    {
        public override bool Apply(Sequence sequence, PatternViews views)
        {
            return views.ShowCrunch(sequence, DurationSecond);
        }
 
        public override void ApplyTiming()
        {
            timing = Time.time;
        }
        
    }
}
