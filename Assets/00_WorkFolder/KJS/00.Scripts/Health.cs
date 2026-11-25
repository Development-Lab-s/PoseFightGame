using System;
using _00_WorkFolder.KJS._00.Scripts.Patterns;
using TMPro;
using UnityEngine;

namespace _00_WorkFolder.KJS._00.Scripts
{
    public class Health : MonoBehaviour
    {
        TextMeshProUGUI _text;
        private int _health = 100;

        private void Awake()
        {
            _text = GetComponent<TextMeshProUGUI>();
            _text.text = $"{_health}";
            
        }

        private void Start()
        {
            PatternManager.Instance.OnMissed += HealthChange;
        }

        private void OnDisable()
        {
            PatternManager.Instance.OnMissed -= HealthChange;
            
        }

        private void HealthChange(int damage)
        {
            int afterdamage = _health -= damage;
            _text.text = $"{afterdamage}";
        }
    }
}