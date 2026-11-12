using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Serialization;
using Object = UnityEngine.Object;

namespace _00_WorkFolder.KJS._00.Scripts.Patterns
{
    [Serializable]
    public abstract class AbstractPattern
    {
        [SerializeField] private string displayName;

        [Header("Time")]
        [field:SerializeField]public int DurationSecond{get;private set;}
        [field:SerializeField]public int DeclineSecond{get;private set;}
        [FormerlySerializedAs("Timing")] public float timing;
        public abstract void ApplyTiming();
        public abstract bool Apply(Sequence sequence, PatternViews views);
        public virtual bool MissOnTimeout => false;

    }
}
