using System;
using _00_WorkFolder.PAP._01.Scripts;
using DefaultNamespace;
using UnityEngine;

public class BattleSystem : MonoBehaviour
{
    public static BattleSystem Instance;

    private void Awake() => Instance = this;

    public void Submit(RhythmDataSO rhythmData, IDamageable damageable)
    {
        ICommand commandBase = null;
        switch (rhythmData.rhythmBlock)
        {
            case BattleRhythm.Attack:
                DamageCommand command = new DamageCommand(1, damageable);
                commandBase = command;
                break;
            case BattleRhythm.Defense:
                break;
            case BattleRhythm.Hit:
                break;
            case BattleRhythm.Evade:
                break;
        }
        commandBase?.Execute();
    }
}
