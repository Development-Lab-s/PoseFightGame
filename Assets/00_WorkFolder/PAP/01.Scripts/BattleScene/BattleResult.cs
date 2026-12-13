using _00_WorkFolder.PAP._01.Scripts.UI;
using DG.Tweening;
using Mori.PoseDetection;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Playables;

namespace _00_WorkFolder.PAP._01.Scripts.BattleScene
{
    // 노래가 끝나면 결과창(점수 · 플러스/마이너스 · 정확도 · 등급)을 띄우고 기록을 저장한 뒤 선택 화면으로 돌아간다.
    // 주먹을 지르거나(또는 Enter) 시간이 지나면 넘어간다.
    public sealed class BattleResult : MonoBehaviour
    {
        [SerializeField] private MusicPlayer music;
        [SerializeField] private BattleScore score;
        [SerializeField] private PoseDetectionRunner runner;
        [SerializeField] private GameObject hud;                // 결과창이 뜨면 숨길 전투 HUD
        [SerializeField] private GameObject cameraPreview;      // 결과창이 뜨면 숨길 웹캠 화면
        [SerializeField] private CanvasGroup resultCanvas;
        [SerializeField] private RectTransform[] popInOrder;    // 차례로 튀어나올 프레임들
        [SerializeField] private TMP_Text scoreText;
        [SerializeField] private TMP_Text plusText;
        [SerializeField] private TMP_Text minusText;
        [SerializeField] private TMP_Text accuracyText;
        [SerializeField] private TMP_Text gradeText;
        [SerializeField] private GameObject newBest;            // "NEW BEST!"

        private const string SelectSceneName = "SelectScene";
        private const float EndTolerance = 0.5f;     // 노래 끝에서 이 시간 안에 멈췄으면 끝까지 들은 것
        private const float FadeTime = 0.4f;
        private const float PopTime = 0.3f;
        private const float CountTime = 1.2f;        // 점수가 0부터 올라가는 시간
        private const float GradeStampScale = 3f;    // 등급이 이 크기에서 쾅 찍힌다
        private const float GradeStampTime = 0.3f;
        private const float SkipAfter = 2.5f;        // 이 시간이 지나야 주먹으로 넘길 수 있음
        private const float AutoReturn = 10f;        // 가만히 있어도 이 시간 뒤엔 선택 화면으로

        private PlayableDirector _director;
        private double _lastTime;
        private bool _shown;
        private bool _leaving;
        private float _shownAt;

        private void Awake()
        {
            _director = music.GetComponent<PlayableDirector>();
            resultCanvas.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            _director.stopped += OnStopped;
            runner.Catalog.MenuPunched += OnPunch;
        }

        private void OnDisable()
        {
            _director.stopped -= OnStopped;
            runner.Catalog.MenuPunched -= OnPunch;
        }

        private void Update()
        {
            if (_director.state == PlayState.Playing) _lastTime = _director.time;
            if (!_shown) return;

            float elapsed = Time.unscaledTime - _shownAt;
            bool enter = Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame;
            if ((enter && elapsed >= SkipAfter) || elapsed >= AutoReturn) Leave();
        }

        // 음악이 멈췄을 때: 끝까지 들었으면 결과창 (처음 재생할 때 Stop()으로 멈추는 건 무시)
        private void OnStopped(PlayableDirector director)
        {
            if (_shown || _lastTime < director.duration - EndTolerance) return;
            Show();
        }

        // 확실한 잽으로 넘어가기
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

            // 페이드 → 프레임 하나씩 튀어나옴 → 점수 올라감 → 등급 쾅 → (베스트면) NEW BEST!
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
