using _00_WorkFolder.PAP._01.Scripts.UI;
using Mori.PoseDetection;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace _00_WorkFolder.PAP._01.Scripts.MainMenuScene
{
    // 메인 메뉴 (덴샤어택 타이틀 화면 배치): 들어오자마자 자세 보정 → 잽으로 시작.
    // 화면 안에 서기 → 두 주먹을 턱까지 1초 들기 (보정, 저장됨) → 잽 → 스테이지 선택
    // PLAY 띠 아래 한 줄(statusText)이 지금 할 일을 알려 줌
    public sealed class MainMenu : MonoBehaviour
    {
        [SerializeField] private PoseDetectionRunner runner;
        [SerializeField] private RectTransform holdBar;   // 주먹 들고 버틴 시간 게이지 (PLAY 띠 아래쪽)
        [SerializeField] private AudioSource startSound;       // 시작할 때 "뾰로롱"
        [SerializeField] private AudioSource calibratedSound;  // 보정이 끝났을 때 "띵"

        private const string NextScene = "SelectScene";
        private const float StartDelay = 0.6f;   // 뾰로롱이 들리고 나서 화면이 어두워지게
        private const float TooClose = 0.45f;   // 어깨너비가 화면 너비의 이만큼보다 넓으면 너무 가까움
        private const string MarqueeWord = "·  ZAP ZAP HOOK  ";
        private const int MarqueeRepeat = 12;
        private const float MarqueeSpeed = 60f;  // 1초에 흘러가는 거리

        private bool _started;
        private bool _wasCalibrated;
        private float _marqueeLoop;   // 단어 하나 길이. 이만큼 가면 처음 자리로

        private void OnEnable() => runner.Catalog.MenuPunched += StartGame;

        private void OnDisable() => runner.Catalog.MenuPunched -= StartGame;

        private void Start()
        {
            runner.Catalog.Recalibrate();   // 메인 메뉴에 올 때마다 새로 잡음
        }

        private void Update()
        {
            PoseCatalog catalog = runner.Catalog;

            float hold = catalog.IsCalibrated ? 1f : catalog.CalibrateProgress;
            holdBar.anchorMax = new Vector2(hold, 1f);

            if (catalog.IsCalibrated && !_wasCalibrated) calibratedSound.Play();
            _wasCalibrated = catalog.IsCalibrated;

            if (Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame) Load();
        }

        // 잽: 바로 시작. 보정이 아직이면 저장해 둔 보정값을 다시 씀 (저장된 게 없으면 전투 씬에서 주먹 들기를 기다림)
        private void StartGame()
        {
            if (!runner.Catalog.IsCalibrated) runner.Catalog.LoadCalibration();
            Load();
        }

        private void Load()
        {
            if (_started) return;
            _started = true;
            startSound.Play();
            Invoke(nameof(GoNext), StartDelay);
        }

        private void GoNext() => SceneFader.Load(NextScene);
    }
}
