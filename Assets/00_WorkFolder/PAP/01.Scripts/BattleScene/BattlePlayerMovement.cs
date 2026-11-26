using UnityEngine;

namespace _00_WorkFolder.PAP._01.Scripts.BattleScene
{
    public class BattlePlayerMovement : MonoBehaviour
    {
        [SerializeField] private float nearestDistance = 3f;
        private const int currentBPM = 120;
        private float waitTiming = 0;

        private float timer = 0;

        private void Awake()
        {
            waitTiming = 60f / currentBPM;
        }
        private void Update()
        {
            timer += Time.deltaTime;

            if (timer >= waitTiming)
            {
                timer = 0;
                Debug.Log("행동하기");
            }
        }

        private void PlayerMoveNow()
        {

        }
    }
}
