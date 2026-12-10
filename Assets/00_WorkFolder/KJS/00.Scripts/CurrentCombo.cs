using _00_WorkFolder.KJS._00.Scripts.Patterns;
using TMPro;
using UnityEngine;




namespace _00_WorkFolder.KJS._00.Scripts
{
    public class CurrentCombo : MonoBehaviour
    {
        TextMeshProUGUI _text;
        private int _currentCombo = 0;

        private void Awake()
        {
            _text = GetComponent<TextMeshProUGUI>();
            _text.text = $"{_currentCombo}";
        }

        private void Start()
        {
            _currentCombo = PatternManager.Instance.perfectCombo;
            PatternManager.Instance.OnScoreAdded += UpdateCombo;
        }

        private void OnDisable()
        {
            if (PatternManager.Instance != null)
            {
                PatternManager.Instance.OnScoreAdded -= UpdateCombo;
            }
        }

        private void UpdateCombo(int score)
        {
            if (score >= 2)
                _currentCombo += 1;
            else 
                _currentCombo = 0;
            _text.text = _currentCombo.ToString();
        }
    }
}
