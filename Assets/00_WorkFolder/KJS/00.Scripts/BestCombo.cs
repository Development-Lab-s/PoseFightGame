using _00_WorkFolder.KJS._00.Scripts.Patterns;
using TMPro;
using UnityEngine;




namespace _00_WorkFolder.KJS._00.Scripts
{
    public class BestCombo : MonoBehaviour
    {
        TextMeshProUGUI _text;
        private int _combo = 0;

        private void Awake()
        {
            _text = GetComponent<TextMeshProUGUI>();
            _text.text = $"{_combo}";
        }

        private void Start()
        {
            _combo = PatternManager.Instance.perfectCombo;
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
            if (score >= 10)
                _combo += 1;
            _text.text = _combo.ToString();
        }
    }
}
