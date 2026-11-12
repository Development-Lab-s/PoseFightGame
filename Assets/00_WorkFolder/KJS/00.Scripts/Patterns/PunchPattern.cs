using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using UnityEngine;
using Object = UnityEngine.Object;

namespace _00_WorkFolder.KJS._00.Scripts.Patterns
{
    [Serializable]
    public class PunchPattern : AbstractPattern
    {
        public override bool Apply(DG.Tweening.Sequence sequence, PatternViews views)
        {
            return views.ShowPunch(sequence, DurationSecond);
        }

        public override bool MissOnTimeout => true;

        public override void ApplyTiming()
        {
            timing = Time.time;
        }
        
    }
}
