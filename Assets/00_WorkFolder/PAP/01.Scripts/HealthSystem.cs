using System;
using UnityEngine;

namespace _00_WorkFolder.PAP._01.Scripts
{
    public class HealthSystem : MonoBehaviour, IDamageable
    {
        [field:SerializeField] public int MaxHealth { get; private set; }
        public Action<int> OnTakeDamaged;
        private int _health;

        private void Start()
        {
            Initialize();
        }

        public void Initialize()
        {
            _health = MaxHealth;
        }

        public void TakeHeal(int heal)
        {
            _health = Mathf.Clamp(_health + heal, 0, MaxHealth);
        }
        
        public void TakeDamage(int damage)
        {
            _health = Mathf.Clamp(_health - damage, 0, MaxHealth);
            Debug.Log(_health);
        }
    }
}