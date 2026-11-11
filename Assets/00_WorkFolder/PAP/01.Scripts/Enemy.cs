using UnityEngine;

namespace _00_WorkFolder.PAP._01.Scripts
{
    public class Enemy : MonoBehaviour
    {
        private HealthSystem _health;

        private void Awake()
        {
            _health = GetComponentInChildren<HealthSystem>();
        }
        
        
    }
}