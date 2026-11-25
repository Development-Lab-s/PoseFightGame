using System;
using _00_WorkFolder.KJS._00.Scripts.Patterns;
using TMPro;
using UnityEngine;

namespace _00_WorkFolder.KJS._00.Scripts
{
    public class Score : MonoBehaviour
    {
        TextMeshProUGUI _text;
        private int _score = 0;

        private void Awake()
        {
            _text = GetComponent<TextMeshProUGUI>();
            _text.text = $"{_score}";
        }

        private void Start()
        {
            PatternManager.Instance.OnScoreAdded += HealthChange;
        }

        private void OnDisable()
        {
            PatternManager.Instance.OnScoreAdded -= HealthChange;
            
        }

        private void HealthChange(int score)
        {
            _text.text = $"{_score += score}";
        }
    }
}