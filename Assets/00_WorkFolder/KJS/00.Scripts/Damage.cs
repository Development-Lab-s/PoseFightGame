using System;
using _00_WorkFolder.KJS._00.Scripts.Patterns;
using TMPro;
using UnityEngine;

namespace _00_WorkFolder.KJS._00.Scripts
{
    public class Damage : MonoBehaviour
    {
        TextMeshProUGUI _text;
        private string _damage;

        private void Awake()
        {
            _text = GetComponent<TextMeshProUGUI>();
            _text.text = $"{_damage}";
            
        }

        private void Start()
        {
            PatternManager.Instance.OnFitted += HealthChange;
        }

        private void OnDisable()
        {
            PatternManager.Instance.OnFitted -= HealthChange;
            
        }

        private void HealthChange(string damage)
        {
            _text.text = damage;
        }
    }
}