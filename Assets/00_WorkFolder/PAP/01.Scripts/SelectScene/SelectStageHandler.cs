using System.Collections.Generic;
using _00_WorkFolder.PAP._01.Scripts.SelectScene.Stage;
using DG.Tweening;
using MoreMountains.Feedbacks;
using Mori.PoseDetection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace _00_WorkFolder.PAP._01.Scripts.SelectScene
{
    public class SelectStageHandler : MonoBehaviour
    {
        public static SelectStageHandler Instance;
        public List<MapStage> mapStages;

        [SerializeField] private DragAndDropMove moveDrag;
        [SerializeField] private PoseDetectionRunner runner;   // 스와이프·잽 인식은 PoseCatalog (MenuSwiped / PoseRecognized)
        [SerializeField] private MMF_Player swipeLeftFeedback;
        [SerializeField] private MMF_Player swipeRightFeedback;
        [SerializeField] private MMF_Player punchFeedback;
        [SerializeField] private SelectRecordView recordView;        // 고른 스테이지의 베스트 기록 표시

        private const string NextScene = "characterScene_toon";   // 입장 컷씬 → 배틀
        private const float LoadDelay = 0.6f;                     // 주먹 이펙트를 보여주고 넘어가기까지

        private MapStage currentStage;
        private int currentIndex;
        private bool _confirmed;

        private void Awake() => Instance = this;

        private void OnEnable()
        {
            if (runner == null) return;
            runner.Catalog.MenuSwiped += Step;
            runner.Catalog.PoseRecognized += OnPose;
        }

        private void OnDisable()
        {
            if (runner == null) return;
            runner.Catalog.MenuSwiped -= Step;
            runner.Catalog.PoseRecognized -= OnPose;
        }

        // 잽(왼손이든 오른손이든)이면 고르기
        private void OnPose(PoseAction action)
        {
            if (action == PoseAction.LeftPunch || action == PoseAction.RightPunch) Confirm();
        }

        private void Start()
        {
            if (mapStages.Count > 0)
                MoveStage(mapStages[0]);
        }

        public void MoveStage(MapStage targetStage)
        {
            int index = mapStages.IndexOf(targetStage);
            if (index >= 0)
                currentIndex = index;

            currentStage?.IsSelectObject(false);
            currentStage = targetStage;
            currentStage?.IsSelectObject(true);
            if (recordView != null) recordView.Show(StageName(targetStage));

            moveDrag.MoveCameraInstance(targetStage.transform.position);
        }

        private static string StageName(MapStage stage)
            => stage.GetStageData() != null ? stage.GetStageData().stageName : stage.name;

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;   // 키보드는 테스트용
            if (keyboard == null) return;
            if (keyboard.rightArrowKey.wasPressedThisFrame) Step(1);
            if (keyboard.leftArrowKey.wasPressedThisFrame) Step(-1);
            if (keyboard.enterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame) Confirm();
        }

        // 팔 스와이프: -1 이전, +1 다음
        private void Step(int direction)
        {
            if (_confirmed || mapStages.Count == 0) return;
            MoveStage(mapStages[(currentIndex + direction + mapStages.Count) % mapStages.Count]);
            (direction < 0 ? swipeLeftFeedback : swipeRightFeedback)?.PlayFeedbacks();
        }

        // 잽: 지금 스테이지로 결정
        private void Confirm()
        {
            if (_confirmed || currentStage == null) return;
            _confirmed = true;
            BattleRecords.CurrentStage = StageName(currentStage);   // 배틀 결과를 이 스테이지 기록으로 저장
            punchFeedback?.PlayFeedbacks();
            DOVirtual.DelayedCall(LoadDelay, () => SceneManager.LoadScene(NextScene)).SetLink(gameObject);
        }
    }
}
