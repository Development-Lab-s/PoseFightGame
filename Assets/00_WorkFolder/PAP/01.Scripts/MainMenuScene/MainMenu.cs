using Mori.PoseDetection;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace _00_WorkFolder.PAP._01.Scripts.MainMenuScene
{
    // 메인 메뉴 (덴샤어택 타이틀 화면 배치): 들어오자마자 자세 보정 → 잽으로 시작.
    // 화면 안에 서기 → 두 주먹을 턱까지 1초 들기 (보정, 저장됨) → 잽 → 스테이지 선택
    // PLAY 띠 아래 한 줄(statusText)이 지금 할 일을 알려 줌
    public sealed class MainMenu : MonoBehaviour
    {
        [SerializeField] private PoseDetectionRunner runner;
        [SerializeField] private TMP_Text statusText;     // 지금 할 일 (PLAY 아래 줄)
        [SerializeField] private RectTransform holdBar;   // 주먹 들고 버틴 시간 게이지 (PLAY 띠 아래쪽)
        [SerializeField] private TMP_Text marquee;        // 아래에 흘러가는 글자

        private const string NextScene = "SelectScene";
        private const float TooClose = 0.45f;   // 어깨너비가 화면 너비의 이만큼보다 넓으면 너무 가까움
        private const string MarqueeWord = "·  POSE FIGHT  ";
        private const int MarqueeRepeat = 12;
        private const float MarqueeSpeed = 60f;  // 1초에 흘러가는 거리

        private bool _started;
        private float _marqueeLoop;   // 단어 하나 길이. 이만큼 가면 처음 자리로

        private void OnEnable() => runner.Catalog.MenuPunched += StartGame;

        private void OnDisable() => runner.Catalog.MenuPunched -= StartGame;

        private void Start()
        {
            runner.Catalog.Recalibrate();   // 메인 메뉴에 올 때마다 새로 잡음

            marquee.text = string.Concat(System.Linq.Enumerable.Repeat(MarqueeWord, MarqueeRepeat));
            _marqueeLoop = marquee.GetPreferredValues(MarqueeWord + MarqueeWord).x - marquee.GetPreferredValues(MarqueeWord).x;
        }

        private void Update()
        {
            PoseFrame frame = runner.Latest;
            PoseCatalog catalog = runner.Catalog;

            if (!frame.HasPerson) statusText.text = "STEP INTO THE FRAME";
            else if (frame.ShoulderWidth > frame.Width * TooClose) statusText.text = "STEP BACK";
            else if (!catalog.IsCalibrated) statusText.text = "GUARD UP";
            else statusText.text = "JAB!";

            float hold = catalog.IsCalibrated ? 1f : catalog.CalibrateProgress;
            holdBar.anchorMax = new Vector2(hold, 1f);

            RectTransform line = marquee.rectTransform;
            float x = line.anchoredPosition.x - MarqueeSpeed * Time.deltaTime;
            if (x < -_marqueeLoop) x += _marqueeLoop;
            line.anchoredPosition = new Vector2(x, line.anchoredPosition.y);

            // 키보드는 테스트용
            if (Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame) Load();
        }

        // 잽: 보정이 끝났을 때만 시작
        private void StartGame()
        {
            if (runner.Catalog.IsCalibrated) Load();
        }

        private void Load()
        {
            if (_started) return;
            _started = true;
            SceneManager.LoadScene(NextScene);
        }
    }
}
