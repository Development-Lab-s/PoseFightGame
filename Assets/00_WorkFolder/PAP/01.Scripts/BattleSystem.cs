using System.Collections.Generic;
using DefaultNamespace;
using UnityEngine;

namespace _00_WorkFolder.PAP._01.Scripts
{
    public class BattleSystem : MonoBehaviour
    {
        private Dictionary<ActionEnum, int> damageAction = new Dictionary<ActionEnum, int>()
        {
            { ActionEnum.Bad, 1 },
            { ActionEnum.Good , 3},
            { ActionEnum.Perfect , 7 },
        };
        public static BattleSystem Instance;

        private void Awake() => Instance = this;

        public void Submit(RhythmDataSO rhythmData, IDamageable damageable )
        {
            ICommand commandBase = null;
            switch (rhythmData.rhythmBlock)
            {
                case BattleRhythm.Attack:
                    DamageCommand command = new DamageCommand(damageAction[rhythmData._actionEnum], damageable);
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
}
