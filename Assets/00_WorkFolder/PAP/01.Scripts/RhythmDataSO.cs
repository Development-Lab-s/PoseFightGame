using _00_WorkFolder.PAP._01.Scripts;
using DefaultNamespace;
using UnityEngine;

[CreateAssetMenu(fileName = "RhythmDataSO", menuName = "SO/Data")]
public class RhythmDataSO : ScriptableObject
{
    public BattleRhythm rhythmBlock;
    public ActionEnum _actionEnum;
}
