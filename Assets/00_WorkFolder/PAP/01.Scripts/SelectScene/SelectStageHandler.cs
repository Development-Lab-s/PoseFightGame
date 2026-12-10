using System.Collections.Generic;
using _00_WorkFolder.PAP._01.Scripts.SelectScene.Stage;
using DG.Tweening;
using MoreMountains.Feedbacks;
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
        [SerializeField] private SelectPoseInput poseInput;
        [SerializeField] private MMF_Player swipeLeftFeedback;
        [SerializeField] private MMF_Player swipeRightFeedback;
        [SerializeField] private MMF_Player punchFeedback;

        private const string NextScene = "characterScene_toon";   // 입장 컷씬 → 배틀
        private const float LoadDelay = 0.45f;                    // 주먹 이펙트를 보여주고 넘어가기까지

        private MapStage currentStage;
        private int currentIndex;
        private bool _confirmed;

        private void Awake() => Instance = this;

        private void OnEnable()
        {
            if (poseInput == null) return;
            poseInput.Swiped += Step;
            poseInput.Punched += Confirm;
        }

        private void OnDisable()
        {
            if (poseInput == null) return;
            poseInput.Swiped -= Step;
            poseInput.Punched -= Confirm;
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

            moveDrag.MoveCameraInstance(targetStage.transform.position);
        }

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

        // 주먹 지르기: 지금 스테이지로 결정
        private void Confirm()
        {
            if (_confirmed || currentStage == null) return;
            _confirmed = true;
            punchFeedback?.PlayFeedbacks();
            DOVirtual.DelayedCall(LoadDelay, () => SceneManager.LoadScene(NextScene)).SetLink(gameObject);
        }
    }
}
