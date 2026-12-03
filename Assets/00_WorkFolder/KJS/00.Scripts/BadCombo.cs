using _00_WorkFolder.KJS._00.Scripts.Patterns;
using TMPro;
using UnityEngine;

namespace _00_WorkFolder.KJS._00.Scripts
{
    public class GoodCombo : MonoBehaviour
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
            PatternManager.Instance.OnScoreAdded += UpdateCombo;
            _combo = PatternManager.Instance.perfectCombo;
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
            if (score == 5)
                _combo += 1;
            _text.text = _combo.ToString();
        }
    }
}
