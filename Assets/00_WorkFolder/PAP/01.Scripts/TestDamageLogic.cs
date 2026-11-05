using UnityEngine;

namespace _00_WorkFolder.PAP._01.Scripts
{
    public class TestDamageLogic : MonoBehaviour
    {
        [SerializeField] private RhythmDataSO rhythmData;
        [SerializeField] private HealthSystem healthCompo;
        [ContextMenu("TestDamage")]
        public void TestDamageCharacter()
        {
            BattleSystem.Instance.Submit(rhythmData, healthCompo);
        }
        
        
    }
}