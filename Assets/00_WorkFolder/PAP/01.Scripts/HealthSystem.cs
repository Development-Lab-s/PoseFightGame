using UnityEngine;
using UnityEngine.Events;

namespace _00_WorkFolder.PAP._01.Scripts
{
    public class HealthSystem : MonoBehaviour, IDamageable
    {
        [field:SerializeField] public int MaxHealth { get; private set; }
        public UnityEvent<int, int> OnHealthBarChanged;
        public UnityEvent OnTakeDamaged;
        public UnityEvent<int> OnPlayerHit = new UnityEvent<int>();
        private int _health;

        private void Start()
        {
            Initialize();
        }

        public void Initialize()
        {
            _health = MaxHealth/2;
            OnHealthBarChanged?.Invoke(_health, MaxHealth);
        }

        public void TakeEnemyDamage(int heal)
        {
            int previousHealth = _health;
            _health = Mathf.Clamp(_health - heal, 0, MaxHealth);
            int damageTaken = previousHealth - _health;
            OnHealthBarChanged?.Invoke(_health, MaxHealth);
            if (damageTaken > 0)
                OnPlayerHit?.Invoke(damageTaken);
            OnTakeDamaged?.Invoke();
            if (_health <= 0)
            {
                Debug.Log("패배");
            }
        }

        public void TakeDamage(int damage)
        {
            _health = Mathf.Clamp(_health + damage, 0, MaxHealth);
            OnHealthBarChanged?.Invoke(_health, MaxHealth);
            OnTakeDamaged?.Invoke();

            if (_health >= MaxHealth)
            {
                Debug.Log("승리");
            }
        }
    }
}
