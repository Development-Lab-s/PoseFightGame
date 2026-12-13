using System.Collections;
using _00_WorkFolder.PAP._01.Scripts;
using _00_WorkFolder.PAP._01.Scripts.SelectScene;
using DG.Tweening;
using MoreMountains.Feedbacks;
using Mori.PoseDetection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace _00_WorkFolder.SUH.StageSelect.Scripts
{
    public sealed class AlbumSelection : MonoBehaviour
    {
        [SerializeField] private AlbumChoice[] choices;
        [SerializeField] private Camera viewCamera;
        [SerializeField] private DragAndDropMove moveDrag;
        [SerializeField, Min(4f)] private float radius = 10.4f;
        [SerializeField] private float frontAngle = -7f;
        [SerializeField] private float widthScale = 1.12f;
        [SerializeField, Min(0.1f)] private float turnDuration = 0.65f;
        [SerializeField] private CanvasGroup hud;
        [SerializeField] private Image blackout;
        [SerializeField] private PoseDetectionRunner runner;
        [SerializeField] private MMF_Player swipeLeftFeedback;
        [SerializeField] private MMF_Player swipeRightFeedback;
        [SerializeField] private MMF_Player punchFeedback;
        [SerializeField] private SelectRecordView recordView;

        private const string NextScene = "characterScene_toon";
        private int _index;
        private float _angle;
        private Tween _turn;
        private float StepAngle => 360f / choices.Length;
        private bool _confirmed;

        private void OnEnable()
        {
            if (runner == null) return;
            runner.Catalog.MenuSwiped += Step;
            runner.Catalog.MenuPunched += Confirm;   // 확실한 잽만 (손 살짝 든 건 무시)
        }

        private void OnDisable()
        {
            if (runner == null) return;
            runner.Catalog.MenuSwiped -= Step;
            runner.Catalog.MenuPunched -= Confirm;
        }

        private void Start()
        {
            moveDrag.enabled = false;
            if (choices.Length == 0) return;
            Layout(0f);
            if (recordView != null) recordView.Show(choices[0].StageName, 1);
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (_confirmed || keyboard == null) return;
            if (keyboard.rightArrowKey.wasPressedThisFrame || keyboard.eKey.wasPressedThisFrame) Step(1);
            if (keyboard.leftArrowKey.wasPressedThisFrame || keyboard.qKey.wasPressedThisFrame) Step(-1);
            if (keyboard.enterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame) Confirm();
        }

        // 모든 스테이지 베스트 점수 합 (왼쪽 아래 TOTAL SCORED POINTS)
        private int TotalScore()
        {
            int total = 0;
            foreach (AlbumChoice choice in choices)
                total += BattleRecords.Load(choice.StageName).Score;
            return total;
        }

        private void Step(int direction)
        {
            if (_confirmed || choices.Length == 0) return;
            int next = (_index + direction + choices.Length) % choices.Length;
            RotateTo(next, direction);
            (direction < 0 ? swipeLeftFeedback : swipeRightFeedback)?.PlayFeedbacks();
        }

        public void Select(AlbumChoice choice)
        {
            if (_confirmed) return;
            int index = System.Array.IndexOf(choices, choice);
            if (index < 0 || index == _index) return;
            RotateTo(index, index - _index);
        }

        private void RotateTo(int index, int direction)
        {
            _turn?.Kill();
            _index = index;
            if (recordView != null) recordView.Show(choices[index].StageName, index + 1);

            float delta = Mathf.DeltaAngle(_angle, index * StepAngle);
            if (Mathf.Approximately(Mathf.Abs(delta), 180f))
                delta = Mathf.Sign(direction) * 180f;
            _turn = DOTween.To(() => _angle, Layout, _angle + delta, turnDuration)
                .SetEase(Ease.InOutCubic).SetUpdate(true).SetLink(gameObject);
        }

        private void Layout(float angle)
        {
            _angle = angle;
            for (int i = 0; i < choices.Length; i++)
            {
                float offset = Mathf.DeltaAngle(angle, i * StepAngle);
                float focus = Mathf.SmoothStep(1f, 0f, Mathf.Abs(offset) / (StepAngle * 0.5f));
                float radians = (offset + frontAngle) * Mathf.Deg2Rad;
                var position = new Vector3(Mathf.Sin(radians) * widthScale, 0f, -Mathf.Cos(radians)) * radius;
                choices[i].Place(position, focus);
            }
        }

        private void Confirm()
        {
            if (_confirmed || choices.Length == 0) return;
            _confirmed = true;
            var selected = choices[_index];
            BattleRecords.CurrentStage = selected.StageName;
            BattleRecords.CurrentMusic = selected.Music;
            punchFeedback?.PlayFeedbacks();
            viewCamera.transform.DOKill();
            moveDrag.enabled = false;
            hud.blocksRaycasts = false;
            StartCoroutine(EnterArena(selected));
        }

        private IEnumerator EnterArena(AlbumChoice selected)
        {
            AsyncOperation load = SceneManager.LoadSceneAsync(NextScene);
            load.allowSceneActivation = false;
            // A quick confirm during rotation must still enter from the front slot.
            if (_turn != null && _turn.IsActive()) yield return _turn.WaitForCompletion();
            foreach (var choice in choices) choice.BeginReveal(choice == selected);
            var album = selected.Album;
            yield return album.Play(viewCamera, hud);
            // Wait at the full-disc shot so loading never stalls the dive.
            while (load.progress < 0.9f) yield return null;
            yield return album.DiveThroughDisc(viewCamera);
            blackout.color = Color.black;
            load.allowSceneActivation = true;
        }
    }
}
