using _00_WorkFolder.PAP._01.Scripts.UI;
using Mori.PoseDetection;
using UnityEngine;
using UnityEngine.InputSystem;

namespace _00_WorkFolder.PAP._01.Scripts.MainMenuScene
{
    public sealed class MainMenu : MonoBehaviour
    {
        [SerializeField] private PoseDetectionRunner runner;
        [SerializeField] private RectTransform holdBar;
        [SerializeField] private AudioSource startSound;
        [SerializeField] private AudioSource calibratedSound;

        private const string NextScene = "SelectScene";
        private const float StartDelay = 0.6f;
        private const float TooClose = 0.45f;
        private const string MarqueeWord = "·  ZAP ZAP HOOK  ";
        private const int MarqueeRepeat = 12;
        private const float MarqueeSpeed = 60f;

        private bool _started;
        private bool _wasCalibrated;
        private float _marqueeLoop;

        private void OnEnable() => runner.Catalog.MenuPunched += StartGame;

        private void OnDisable() => runner.Catalog.MenuPunched -= StartGame;

        private void Start()
        {
            runner.Catalog.Recalibrate();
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
