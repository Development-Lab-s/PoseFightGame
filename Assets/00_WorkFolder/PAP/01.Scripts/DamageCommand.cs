using UnityEngine;

namespace _00_WorkFolder.PAP._01.Scripts
{
    public class DamageCommand : ICommand
    {
        private int _damage;
        private IDamageable _target;
        public DamageCommand(int damage, IDamageable damageable)
        {
            _damage = damage;
            _target = damageable;
        }
        public void Execute()
        {
            _target.TakeEnemyDamage(_damage);
        }
    }
}