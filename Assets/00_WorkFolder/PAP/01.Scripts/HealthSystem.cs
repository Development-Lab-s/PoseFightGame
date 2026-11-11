using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace _00_WorkFolder.PAP._01.Scripts
{
    public class HealthSystem : MonoBehaviour, IDamageable
    {
        [field:SerializeField] public int MaxHealth { get; private set; }
        public UnityEvent<int, int> OnTakeDamaged;
        private int _health;

        private void Start()
        {
            Initialize();
        }

        public void Initialize()
        {
            _health = MaxHealth/2;
            OnTakeDamaged.Invoke(_health, MaxHealth);
        }

        public void TakeEnemyDamage(int heal)
        {
            _health = Mathf.Clamp(_health - heal, 0, MaxHealth);
            OnTakeDamaged?.Invoke(_health, MaxHealth);
            if (_health <= 0)
            {
                Debug.Log("패배");
            }
        }
        
        public void TakeDamage(int damage)
        {
            _health = Mathf.Clamp(_health + damage, 0, MaxHealth);
            OnTakeDamaged?.Invoke(_health, MaxHealth);

            if (_health >= MaxHealth)
            {
                Debug.Log("승리");
            }
        }
    }
}