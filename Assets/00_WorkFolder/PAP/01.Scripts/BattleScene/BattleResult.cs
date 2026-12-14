using _00_WorkFolder.PAP._01.Scripts.UI;
using DG.Tweening;
using Mori.PoseDetection;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Playables;

namespace _00_WorkFolder.PAP._01.Scripts.BattleScene
{
    public sealed class BattleResult : MonoBehaviour
    {
        [SerializeField] private MusicPlayer music;
        [SerializeField] private BattleScore score;
        [SerializeField] private PoseDetectionRunner runner;
        [SerializeField] private GameObject hud;
        [SerializeField] private GameObject cameraPreview;
        [SerializeField] private CanvasGroup resultCanvas;
        [SerializeField] private RectTransform[] popInOrder;
        [SerializeField] private TMP_Text scoreText;
        [SerializeField] private TMP_Text plusText;
        [SerializeField] private TMP_Text minusText;
        [SerializeField] private TMP_Text accuracyText;
        [SerializeField] private TMP_Text gradeText;
        [SerializeField] private GameObject newBest;

        private const string SelectSceneName = "SelectScene";
        private const float EndTolerance = 0.25f;
        private const float FadeTime = 0.4f;
        private const float PopTime = 0.3f;
        private const float CountTime = 1.2f;
        private const float GradeStampScale = 3f;
        private const float GradeStampTime = 0.3f;
        private const float SkipAfter = 2.5f;
        private const float AutoReturn = 10f;

        private PlayableDirector _director;
        private bool _shown;
        private bool _leaving;
        private float _shownAt;

        private void Awake()
        {
            _director = music.GetComponent<PlayableDirector>();
            resultCanvas.gameObject.SetActive(false);
        }

        private void OnEnable() => runner.Catalog.MenuPunched += OnPunch;

        private void OnDisable() => runner.Catalog.MenuPunched -= OnPunch;

        private void Update()
        {
            if (!_shown && _director.state == PlayState.Playing) CheckSongEnd();
            if (!_shown) return;

            float elapsed = Time.unscaledTime - _shownAt;
            bool enter = Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame;
            if ((enter && elapsed >= SkipAfter) || elapsed >= AutoReturn) Leave();
        }

        private void CheckSongEnd()
        {
            if (_director.time >= _director.duration - EndTolerance) Show();
        }

        private void OnPunch()
        {
            if (_shown && Time.unscaledTime - _shownAt >= SkipAfter) Leave();
        }

        private void Show()
        {
            _shown = true;
            _shownAt = Time.unscaledTime;
            string grade = BattleRecords.GradeFor(score.Accuracy);
            bool isBest = BattleRecords.SaveIfBest(BattleRecords.CurrentStage, score.Total, score.Accuracy);

            hud.SetActive(false);
            cameraPreview.SetActive(false);
            resultCanvas.gameObject.SetActive(true);
            resultCanvas.alpha = 0f;
            scoreText.text = "0";
            plusText.text = $"+{score.Plus:N0}";
            minusText.text = $"-{score.Minus:N0}";
            accuracyText.text = $"{score.Accuracy:0.0}%";
            gradeText.text = grade;
            gradeText.color = BattleRecords.GradeColor(grade);
            gradeText.transform.localScale = Vector3.zero;
            newBest.SetActive(false);

            Sequence show = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
            show.Append(resultCanvas.DOFade(1f, FadeTime));
            foreach (RectTransform frame in popInOrder)
            {
                frame.localScale = Vector3.zero;
                show.Append(frame.DOScale(1f, PopTime).SetEase(Ease.OutBack));
            }
            int total = score.Total;
            show.Append(DOVirtual.Float(0f, total, CountTime, value => scoreText.text = Mathf.RoundToInt(value).ToString("N0")));
            show.AppendCallback(() => gradeText.transform.localScale = Vector3.one * GradeStampScale);
            show.Append(gradeText.transform.DOScale(1f, GradeStampTime).SetEase(Ease.InQuad));
            show.Append(gradeText.transform.DOPunchScale(Vector3.one * 0.2f, 0.3f, 6));
            if (isBest)
            {
                show.AppendCallback(() => newBest.SetActive(true));
                show.Append(newBest.transform.DOPunchScale(Vector3.one * 0.4f, 0.4f, 6));
            }
        }

        private void Leave()
        {
            if (_leaving) return;
            _leaving = true;
            SceneFader.Load(SelectSceneName);
        }
    }
}
