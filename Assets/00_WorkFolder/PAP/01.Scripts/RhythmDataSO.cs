using System;
using _00_WorkFolder.PAP._01.Scripts;
using DefaultNamespace;
using UnityEngine;

[CreateAssetMenu(fileName = "RhythmDataSO", menuName = "SO/Data")]
public class RhythmDataSO : ScriptableObject
{
    public string AnimationName;
    public int AnimationHash;
    public BattleRhythm rhythmBlock;
    public ActionEnum _actionEnum;

    private void OnValidate()
    {
        if (!string.IsNullOrEmpty(AnimationName))
        {
            AnimationHash = Animator.StringToHash(AnimationName);
        }
    }
}
