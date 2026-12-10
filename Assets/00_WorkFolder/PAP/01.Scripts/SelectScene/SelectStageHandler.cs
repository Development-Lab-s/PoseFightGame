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
        [SerializeField] private PoseDetectionRunner runner;   // 스와이프·주먹 인식은 PoseCatalog (MenuSwiped / MenuPunched)
        [SerializeField] private MMF_Player swipeLeftFeedback;
        [SerializeField] private MMF_Player swipeRightFeedback;
        [SerializeField] private MMF_Player punchFeedback;
        [SerializeField] private Transform stageBurst;               // 배틀씬 3D 타격 이펙트 복사본
        [SerializeField] private MMF_Player stageBurstFeedback;      // 넘길 때 (Good 타격)
        [SerializeField] private MMF_Player selectBurstFeedback;     // 고를 때 (Perfect 타격, 링 포함)

        private const string NextScene = "characterScene_toon";   // 입장 컷씬 → 배틀
        private const float LoadDelay = 0.6f;                     // 주먹 이펙트를 보여주고 넘어가기까지
        private const float BurstHeight = 1.5f;                   // 스테이지 위 터지는 높이
        private const float BurstScale = 3f;                      // 3D 타격 이펙트 크기

        private MapStage currentStage;
        private int currentIndex;
        private bool _confirmed;

        private void Awake() => Instance = this;

        private void OnEnable()
        {
            if (runner == null) return;
            runner.Catalog.MenuSwiped += OnSwiped;
            runner.Catalog.MenuPunched += OnPunched;
        }

        private void OnDisable()
        {
            if (runner == null) return;
            runner.Catalog.MenuSwiped -= OnSwiped;
            runner.Catalog.MenuPunched -= OnPunched;
        }

        private void OnSwiped(int direction, long timestamp) => Step(direction);

        private void OnPunched(long timestamp) => Confirm();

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
            PlayBurst(stageBurstFeedback);
        }

        // 지금 스테이지 위에서 3D 타격 이펙트 터뜨리기
        private void PlayBurst(MMF_Player burst)
        {
            if (stageBurst == null || burst == null) return;
            stageBurst.position = currentStage.transform.position + Vector3.up * BurstHeight;
            stageBurst.localScale = Vector3.one * BurstScale;
            burst.PlayFeedbacks();
        }

        // 주먹 지르기: 지금 스테이지로 결정
        private void Confirm()
        {
            if (_confirmed || currentStage == null) return;
            _confirmed = true;
            punchFeedback?.PlayFeedbacks();
            PlayBurst(selectBurstFeedback);
            DOVirtual.DelayedCall(LoadDelay, () => SceneManager.LoadScene(NextScene)).SetLink(gameObject);
        }
    }
}
