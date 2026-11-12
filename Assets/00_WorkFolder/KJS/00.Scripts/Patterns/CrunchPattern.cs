using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Object = UnityEngine.Object;

namespace _00_WorkFolder.KJS._00.Scripts.Patterns
{
    [Serializable]
    
    public class CrunchPattern : AbstractPattern
    {
        public override bool Apply(DG.Tweening.Sequence sequence, PatternViews views)
        {
            return views.ShowCrunchWarning(sequence, DurationSecond, DeclineSecond);
        }
 
        public override void ApplyTiming()
        {
            timing = Time.time;
        }
        
    }
}
