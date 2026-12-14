using _00_WorkFolder.SUH.TutorialUI.Scripts.Data;
using DG.Tweening;
using TMPro;
using UnityEngine;

namespace _00_WorkFolder.SUH.TutorialUI.Scripts
{
    public sealed class TutorialClearView : TutorialPanel
    {
        private const float PopTime = .22f;
        private const float PopGap = .09f;

        [SerializeField] private RectTransform[] _rows;
        [SerializeField] private TMP_Text[] _names;

        public void Open(TutorialMoveSO[] moves, bool review = false)
        {
            Show();
            transform.Find("Tab/Label").GetComponent<TMP_Text>().text = review ? "TRAINING REVIEW" : "TRAINING CLEAR";
            for (int i = 0; i < _rows.Length; i++)
            {
                _rows[i].gameObject.SetActive(i < moves.Length);
                if (i >= moves.Length) continue;
                _names[i].text = moves[i].title;
                _rows[i].Find("Done").GetComponent<TMP_Text>().text = review ? "REVIEW" : "CLEAR";
                _rows[i].DOKill();
                _rows[i].localScale = Vector3.zero;
                _rows[i].DOScale(1f, PopTime).SetDelay(i * PopGap).SetEase(Ease.OutBack).SetUpdate(true)
                    .SetLink(gameObject);
            }
        }
    }
}
