using System.Collections.Generic;
using _00_WorkFolder.SUH.ArenaFX.Scripts;
using _00_WorkFolder.SUH.ArenaShow.Scripts;
using _00_WorkFolder.SUH.ArenaShow.Scripts.Data;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering;

namespace PoseFight.ArenaShow.EditorTools
{
    /// <summary>
    /// 열린 씬(characterScene_toon)에 경기 시작 연출을 만들어 넣는다.
    /// PoseFight > Arena Show > Build (다시 실행하면 ArenaShow 오브젝트를 새로 만든다 → 마커 수정 내용은 초기화됨).
    /// </summary>
    public static class ArenaShowBuilder
    {
        const string Root = "Assets/00_WorkFolder/SUH/ArenaShow";
        const string TexDir = Root + "/Textures";
        const string MatDir = Root + "/Materials";
        const string SeatCsv = "Assets/00_WorkFolder/SUH/Audience/Cards/SeatAnchors.csv";
        const string DoorOpenClip = "Assets/00_WorkFolder/SUH/ArenaIntro/Timeline/characterScene_toon/DoorOpen.anim";
        const string DoorCloseClip = "Assets/00_WorkFolder/SUH/ArenaIntro/Timeline/characterScene_toon/DoorClose.anim";
        const string WallMat = "Assets/00_WorkFolder/SUH/Toon/Materials/Black fabric_Toon.mat";
        const string Wordmark = "Assets/00_WorkFolder/SUH/BroadcastHUD/Textures/DevLab_Wordmark_White.png";
        const string OverlayPrefab = Root + "/Prefabs/ShowOverlay.prefab";
        const string SoDir = "Assets/00_WorkFolder/SUH/_SO";

        // 아레나 기준 위치 (boxing-arena 모델 실측). 아레나는 z 축 대칭.
        static readonly Vector3 GatePos = new Vector3(0f, 14.9f, -84f);      // 남쪽 관중석 계단 꼭대기 통로 (선수 입장)
        static readonly Vector3 BossGatePos = new Vector3(0f, 14.9f, 84f);   // 반대편 북쪽 통로 (보스 입장)
        static readonly Vector3 BossFocus = new Vector3(-1.7f, 4.7f, -5.7f);   // 보스 가슴 (링 안 자리, 1.8배 보스 기준)
        const float BossLookHeight = 2.7f;                                     // 보스 발 → 가슴 높이 (1.8배 보스, 머리 ~3.4m)
        static readonly Vector3 CageDoor = new Vector3(2.85f, 4.1f, -6.9f);   // 철장 문
        static readonly Vector3 BossGateLook = new Vector3(0f, 16.8f, 84f);   // 보스 게이트 입구 정면

        static readonly Color PlayerLed = new Color(0.35f, 0.6f, 1f);
        static readonly Color BossLed = new Color(1f, 0.2f, 0.14f);

        [MenuItem("PoseFight/Arena Show/Build Into Open Scene (resets shot markers)")]
        public static void Build()
        {
            if (!EditorUtility.DisplayDialog("Arena Show", "ArenaShow 오브젝트를 새로 만듭니다. 샷 마커를 옮겨 둔 내용은 초기화됩니다.", "만들기", "취소"))
                return;

            PrepareTextures();
            Material flashMat = Mat("CameraFlash", "PoseFight/Camera Flash", m =>
            {
                m.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "/CameraFlash.png"));
                m.SetColor("_Color", Color.white);
                m.SetFloat("_Intensity", 12f);
                m.SetFloat("_CameraOffset", 0.3f);
                m.SetFloat("_DepthTolerance", 1.0f);
                m.SetFloat("_DepthSoftness", 0.4f);
            });
            Material ledMat = Mat("Gate_LED", "PoseFight/Show Additive", m =>
            {
                m.SetColor("_Color", PlayerLed);
                m.SetFloat("_Intensity", 3f);
            });
            Material bossLedMat = Mat("Gate_LED_Red", "PoseFight/Show Additive", m =>
            {
                m.SetColor("_Color", BossLed);
                m.SetFloat("_Intensity", 3f);
            });
            Material signMat = Mat("Gate_Sign", "PoseFight/Show Additive", m =>
            {
                m.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(Wordmark));
                m.SetColor("_Color", Color.white);
                m.SetFloat("_Intensity", 2.2f);
            });
            Material wallMat = AssetDatabase.LoadAssetAtPath<Material>(WallMat);
            if (wallMat == null)
                wallMat = Mat("Gate_Wall", "Universal Render Pipeline/Lit", m => m.SetColor("_BaseColor", new Color(0.02f, 0.02f, 0.025f)));

            Camera cam = FindCamera();
            if (cam == null) { Debug.LogError("[ArenaShowBuilder] 게임플레이 카메라(Main Camera (1))를 찾지 못했습니다."); return; }

            var old = GameObject.Find("ArenaShow");
            if (old != null) Undo.DestroyObjectImmediate(old);

            var root = new GameObject("ArenaShow");
            Undo.RegisterCreatedObjectUndo(root, "Build Arena Show");
            var director = root.AddComponent<ArenaShowDirector>();
            Set(director, "data", AssetDatabase.LoadAssetAtPath<ShowDirectorSO>(SoDir + "/ShowDirector.asset"));
            Set(director, "targetCamera", cam);

            // 오버레이
            var overlayGo = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(OverlayPrefab), root.transform);
            overlayGo.name = "Overlay";
            Set(director, "overlay", overlayGo.GetComponent<ShowOverlay>());

            // 관중 플래시
            var flashGo = new GameObject("CrowdFlashes");
            flashGo.transform.SetParent(root.transform, false);
            var flashes = flashGo.AddComponent<CrowdCameraFlashes>();
            // 지나가는 선수/보스 근처 관중이 일어나 응원 (컷신 동안만)
            var reactGo = new GameObject("CrowdWalkoutReaction");
            reactGo.transform.SetParent(root.transform, false);
            var reaction = reactGo.AddComponent<CrowdWalkoutReaction>();
            Set(reaction, "data", AssetDatabase.LoadAssetAtPath<WalkoutReactionSO>(SoDir + "/WalkoutReaction.asset"));
            Set(reaction, "director", director);
            GameObject seats = GameObject.Find("AudiencePlacement/RealSeats");
            if (seats != null) Set(reaction, "seatsRoot", seats.transform);

            Set(flashes, "data", AssetDatabase.LoadAssetAtPath<CrowdFlashSO>(SoDir + "/CrowdFlash.asset"));
            Set(flashes, "seatAnchors", AssetDatabase.LoadAssetAtPath<TextAsset>(SeatCsv));
            Set(flashes, "viewCamera", cam);
            BuildFlashParticles(flashGo.transform, flashMat);
            Set(director, "crowdFlashes", flashes);

            // 팔로우 스포트
            var spotGo = new GameObject("FollowSpot");
            spotGo.transform.SetParent(root.transform, false);
            var spot = spotGo.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.spotAngle = 26f;
            spot.innerSpotAngle = 14f;
            spot.range = 40f;
            spot.intensity = 2600f;
            spot.color = new Color(1f, 0.95f, 0.86f);
            spot.shadows = LightShadows.None;
            spot.enabled = false;
            Set(director, "followSpot", spot);

            // 입장 게이트: 남쪽 = 선수(파랑), 반대편 북쪽 = 보스(빨강)
            WalkoutGate gate = BuildGate(root.transform, "WalkoutGate", GatePos, 0f, wallMat, ledMat, signMat,
                PlayerLed, new Color(1f, 0.93f, 0.82f), new Color(0.75f, 0.88f, 1f));
            WalkoutGate bossGate = BuildGate(root.transform, "BossGate", BossGatePos, 180f, wallMat, bossLedMat, signMat,
                BossLed, new Color(1f, 0.62f, 0.5f), new Color(1f, 0.55f, 0.5f));

            // 연결할 씬 오브젝트
            ShowClipPlayer door = SetupDoor();
            ShowAnimatorCue boss = SetupBoss();
            ShowWalker walker = SetupWalker(root.transform, boss);
            CrowdSweepLights sweep = Object.FindFirstObjectByType<CrowdSweepLights>();
            GameObject hud = GameObject.Find("BroadcastHUD");
            if (hud != null) SetArray(director, "hideDuringShow", hud);

            BuildShots(director, root.transform, cam, gate, bossGate, door, boss, walker, sweep);

            // 시작하면 보스는 숨김 (북쪽 게이트에서 등장). 끝나거나 스킵되면 샷 이벤트 대상(IShowResettable)이 알아서 정리된다.
            if (walker != null) UnityEventTools.AddVoidPersistentListener(director.ShowStarted, walker.Hide);

            // 기존 인트로(Timeline)는 꺼둔다 (둘 다 켜져 있으면 카메라를 서로 움직임)
            GameObject oldIntro = GameObject.Find("ArenaIntro");
            if (oldIntro != null)
            {
                Undo.RecordObject(oldIntro, "Disable old intro");
                oldIntro.SetActive(false);
            }

            EditorUtility.SetDirty(director);
            EditorSceneManager.MarkSceneDirty(root.scene);
            Selection.activeGameObject = root;
            Debug.Log($"[ArenaShowBuilder] 연출 생성 완료: 샷 {director.Shots.Count}개, 총 {director.TotalDuration:F1}초");
        }

        // ---------------- 샷 ----------------

        static void BuildShots(ArenaShowDirector d, Transform root, Camera cam, WalkoutGate gate, WalkoutGate bossGate,
            ShowClipPlayer door, ShowAnimatorCue boss, ShowWalker walker, CrowdSweepLights sweep)
        {
            Transform shotsRoot = new GameObject("Shots").transform;
            shotsRoot.SetParent(root, false);

            Transform ringFocus = Empty(shotsRoot, "RingFocus", new Vector3(0f, 6.5f, 0f));
            Transform crowdFocus = Empty(shotsRoot, "CrowdFocus", new Vector3(0f, 13f, -72f));
            Transform bossCrowdFocus = Empty(shotsRoot, "BossCrowdFocus", new Vector3(0f, 13f, 72f));
            Pose home = new Pose(cam.transform.position, cam.transform.rotation);
            float homeFov = cam.fieldOfView;

            var shots = new List<ShowShot>();
            AnimationCurve linear = AnimationCurve.Linear(0, 0, 1, 1);

            // 1. 아레나 오프닝 (레퍼런스 0~7초): 검은 화면 → 높은 와이드샷에서 링 쪽으로 내려오며 전진
            {
                Transform g = Group(shotsRoot, "01_ArenaOpen");
                var s = Shot("Arena Open", 7f, ShotTransition.Cut, 0f);
                s.path = new[]
                {
                    Mk(g, "P0", new Vector3(-30f, 31f, 80f), ringFocus.position),
                    Mk(g, "P1", new Vector3(-14f, 25f, 61f), ringFocus.position),
                    Mk(g, "P2", new Vector3(4f, 19.5f, 44f), ringFocus.position),
                };
                s.lookAt = ringFocus;
                s.ease = new AnimationCurve(new Keyframe(0f, 0f, 0f, 0.6f), new Keyframe(1f, 1f, 1.25f, 1.25f));
                s.fov = new Vector2(52f, 42f);
                s.handheld = 0.08f;
                s.flashRate = 120f;
                shots.Add(s);
            }

            // 2. 입장 통로 (선수 시점): 어두운 통로, LED, 스트로브
            {
                Transform g = Group(shotsRoot, "02_Tunnel");
                float eye = GatePos.y + 1.75f;
                var s = Shot("Walkout Tunnel", 4.5f, ShotTransition.DipToBlack, 0.8f);
                s.path = new[]
                {
                    Mk(g, "P0", new Vector3(0f, eye + 0.1f, -88.6f), new Vector3(0f, 15.9f, -70f)),
                    Mk(g, "P1", new Vector3(0f, eye + 0.05f, -85.6f), new Vector3(0f, 15.2f, -64f)),
                };
                s.ease = linear;
                s.fov = new Vector2(46f, 48f);
                Walk(s, 0.03f, 1.6f, 0.3f);
                Flashes(s, 12f, 0, FlashFocusMode.Camera, 30f, 0.5f);
                Cue(s, 0.2f, e => UnityEventTools.AddFloatPersistentListener(e, gate.Strobe, 4.6f));
                shots.Add(s);
            }

            // 3. 빛 속으로 등장: 섬광 + 플래시 폭발, 계단을 내려가기 시작
            {
                Transform g = Group(shotsRoot, "03_StepOut");
                var s = Shot("Step Out", 5f, ShotTransition.WhiteFlash, 0.7f);
                s.path = new[]
                {
                    Mk(g, "P0", new Vector3(0f, GatePos.y + 1.75f, -84.2f), new Vector3(0f, 13f, -55f)),
                    Mk(g, "P1", Aisle(-77f), new Vector3(0f, 9f, -45f)),
                    Mk(g, "P2", Aisle(-71f), new Vector3(0.5f, 6f, -30f)),
                };
                s.ease = linear;
                s.fov = new Vector2(50f, 54f);
                Walk(s, 0.045f, 1.8f, 0.3f);
                Flashes(s, 60f, 70, FlashFocusMode.Camera, 26f, 0.75f);
                s.followSpot = true;
                shots.Add(s);
            }

            // 4. 관중 반응 컷어웨이: 링 쪽 바닥에서 계단 위 입장 게이트를 올려다봄 (관중석 플래시 폭발)
            {
                Transform g = Group(shotsRoot, "04_CrowdReaction");
                var s = Shot("Crowd Reaction", 4f, ShotTransition.Cut, 0f);
                s.path = new[]
                {
                    Mk(g, "P0", new Vector3(1.5f, 3.2f, -17f), new Vector3(0f, 15.5f, -80f)),
                    Mk(g, "P1", new Vector3(-1.0f, 3.6f, -19f), new Vector3(0f, 16.2f, -82f)),
                };
                s.fov = new Vector2(32f, 29f);
                s.handheld = 0.35f;
                Flashes(s, 80f, 60, FlashFocusMode.Custom, 22f, 0.85f);
                s.flashFocusTarget = crowdFocus;
                Cue(s, 0f, e => UnityEventTools.AddFloatPersistentListener(e, gate.Strobe, 3.8f));
                shots.Add(s);
            }

            // 5. 계단을 내려오며 선수 소개 자막
            {
                Transform g = Group(shotsRoot, "05_Descend");
                var s = Shot("Descend", 5.5f, ShotTransition.Cut, 0f);
                s.path = new[]
                {
                    Mk(g, "P0", Aisle(-50f), new Vector3(0f, 4.5f, -20f)),
                    Mk(g, "P1", Aisle(-40f) + new Vector3(0.2f, 0f, 0f), new Vector3(-1.2f, 3.8f, -8f)),
                    Mk(g, "P2", Aisle(-30f), new Vector3(1f, 3.6f, 0f)),
                };
                s.ease = linear;
                s.fov = new Vector2(52f, 55f);
                Walk(s, 0.045f, 1.8f, 0.25f);
                Flashes(s, 55f, 0, FlashFocusMode.Camera, 22f, 0.75f);
                s.followSpot = true;
                s.lowerThird = new LowerThird
                {
                    show = true, delay = 0.6f, hold = 4.2f,
                    label = "도전자", title = "플레이어", subtitle = "랭킹 데뷔전",
                    accent = new Color(212f / 255f, 22f / 255f, 28f / 255f) // 스코어보드 레드 코너
                };
                shots.Add(s);
            }

            // 6. 링으로 다가감 → 철장 문이 열림 (보스가 들어올 때까지 열어 둠)
            {
                Transform g = Group(shotsRoot, "06_Approach");
                var s = Shot("Approach", 4.5f, ShotTransition.Cut, 0f);
                s.path = new[]
                {
                    Mk(g, "P0", new Vector3(0f, 2.75f, -21f), new Vector3(1.5f, 3.2f, -6f)),
                    Mk(g, "P1", new Vector3(0.5f, 1.95f, -15.5f), new Vector3(2.2f, 3.6f, -6.7f)),
                    Mk(g, "P2", new Vector3(1.3f, 1.95f, -12.2f), CageDoor),
                };
                s.ease = linear;
                s.fov = new Vector2(54f, 52f);
                Walk(s, 0.04f, 1.8f, 0.25f);
                Flashes(s, 50f, 0, FlashFocusMode.Camera, 20f, 0.7f);
                s.followSpot = true;
                if (door != null) Cue(s, 3.2f, e => UnityEventTools.AddVoidPersistentListener(e, door.PlayOpen));
                shots.Add(s);
            }

            // 7. 철장 문을 지나 안으로 들어서는 순간까지만 → 바로 암전 후 보스 게이트 (다음 샷 DipToBlack)
            {
                Transform g = Group(shotsRoot, "07_IntoTheCage");
                var s = Shot("Into The Cage", 2.8f, ShotTransition.Cut, 0f);
                s.path = new[]
                {
                    Mk(g, "P0", new Vector3(1.3f, 1.95f, -12.2f), CageDoor),
                    Mk(g, "P1", new Vector3(2.2f, 4.15f, -9.9f), new Vector3(2.9f, 4.2f, -4f)),
                    Mk(g, "P2", new Vector3(2.85f, 4.35f, -7.3f), new Vector3(2.5f, 4.3f, -1f)),
                };
                s.ease = linear;
                s.fov = new Vector2(52f, 50f);
                Walk(s, 0.03f, 1.6f, 0.2f);
                Flashes(s, 40f, 0, FlashFocusMode.Camera, 20f, 0.6f);
                shots.Add(s);
            }

            // ---------------- 보스 입장 (반대편 북쪽 게이트) ----------------

            Transform bossLook = walker != null ? walker.LookTarget : null;

            // 8. 보스 게이트: 조명이 꺼졌다 빨간 게이트가 켜지고, 역광 속 실루엣이 걸어 나옴 (계단 중간에서 올려다봄)
            {
                Transform g = Group(shotsRoot, "08_BossGate");
                var s = Shot("Boss Gate", 5.5f, ShotTransition.DipToBlack, 1.2f);
                s.path = new[]
                {
                    Mk(g, "P0", AisleN(67f, 1.3f) + new Vector3(0.35f, 0f, 0f), BossGateLook),
                    Mk(g, "P1", AisleN(70.5f, 1.35f) + new Vector3(0.15f, 0f, 0f), BossGateLook + new Vector3(0f, -0.2f, 0f)),
                };
                s.fov = new Vector2(44f, 38f);
                s.handheld = 0.15f;
                Flashes(s, 70f, 40, FlashFocusMode.Custom, 24f, 0.85f);
                s.flashFocusTarget = bossCrowdFocus;
                if (walker != null) Cue(s, 0f, e => UnityEventTools.AddIntPersistentListener(e, walker.PlaceAtStart, 0));
                if (sweep != null && bossLook != null)
                    Cue(s, 0.4f, e => UnityEventTools.AddObjectPersistentListener(e, sweep.FocusOn, bossLook));
                Cue(s, 1.0f, e => UnityEventTools.AddFloatPersistentListener(e, bossGate.Strobe, 4.5f));
                if (walker != null) Cue(s, 1.3f, e => UnityEventTools.AddIntPersistentListener(e, walker.Walk, 0));
                shots.Add(s);
            }

            // 9. 보스 워크아웃: 앞에서 뒷걸음질 치며 따라가는 로우앵글 + 이름 자막
            //    (보스가 1.8배라 키 ~3.7m: 카메라를 ~6m 앞에 두고 전신이 들어오게)
            {
                Transform g = Group(shotsRoot, "09_BossWalkout");
                var s = Shot("Boss Walkout", 6.5f, ShotTransition.WhiteFlash, 0.5f);
                s.path = new[]
                {
                    Mk(g, "P0", AisleN(76.6f, 1.6f) + new Vector3(0.3f, 0f, 0f), BossFoot(82.6f) + Vector3.up * BossLookHeight),
                    Mk(g, "P1", AisleN(68.6f, 1.6f) + new Vector3(0.3f, 0f, 0f), BossFoot(74.7f) + Vector3.up * BossLookHeight),
                };
                s.ease = linear;
                s.lookAt = bossLook;
                s.fov = new Vector2(50f, 47f);
                Walk(s, 0.02f, 1.6f, 0.35f);
                Flashes(s, 80f, 60, FlashFocusMode.LookTarget, 22f, 0.8f);
                s.followSpot = true;
                s.followSpotTarget = walker != null ? walker.transform : null;
                if (walker != null) Cue(s, 0f, e => UnityEventTools.AddIntPersistentListener(e, walker.Walk, 1));
                if (boss != null) Cue(s, 0.02f, e => UnityEventTools.AddStringPersistentListener(e, boss.CrossFade, "WALK_SHOVE"));
                if (sweep != null && bossLook != null)
                    Cue(s, 0f, e => UnityEventTools.AddObjectPersistentListener(e, sweep.FocusOn, bossLook));
                Cue(s, 0f, e => UnityEventTools.AddFloatPersistentListener(e, bossGate.Strobe, 1.2f));
                s.lowerThird = new LowerThird
                {
                    show = true, delay = 1.0f, hold = 4.4f,
                    label = "챔피언", title = "보스", subtitle = "12전 12승 무패",
                    accent = new Color(6f / 255f, 6f / 255f, 6f / 255f) // 스코어보드 블랙 코너
                };
                shots.Add(s);
            }

            // 10. 링 옆 망원: 플래시 속에서 계단을 내려오는 보스
            {
                Transform g = Group(shotsRoot, "10_BossDescend");
                var s = Shot("Boss Descend", 4.5f, ShotTransition.Cut, 0f);
                s.path = new[]
                {
                    Mk(g, "P0", new Vector3(3.4f, 1.75f, 12.6f), BossFoot(46f) + Vector3.up * BossLookHeight),
                    Mk(g, "P1", new Vector3(2.7f, 1.8f, 13.6f), BossFoot(40f) + Vector3.up * BossLookHeight),
                };
                s.lookAt = bossLook;
                s.fov = new Vector2(20f, 17f);
                s.handheld = 0.18f;
                Flashes(s, 90f, 50, FlashFocusMode.LookTarget, 20f, 0.85f);
                s.followSpot = true;
                s.followSpotTarget = walker != null ? walker.transform : null;
                if (walker != null) Cue(s, 0f, e => UnityEventTools.AddIntPersistentListener(e, walker.Walk, 2));
                if (boss != null) Cue(s, 0.02f, e => UnityEventTools.AddStringPersistentListener(e, boss.CrossFade, "WALK_STAIRS"));
                if (sweep != null && bossLook != null)
                    Cue(s, 0f, e => UnityEventTools.AddObjectPersistentListener(e, sweep.FocusOn, bossLook));
                shots.Add(s);
            }

            // 11. 선수 시점: 보스가 열린 철장 문으로 들어서는 순간까지만 → 바로 암전 후 챔피언 샷 (다음 샷 DipToBlack)
            {
                Transform g = Group(shotsRoot, "11_BossEntersCage");
                var s = Shot("Boss Enters Cage", 3.0f, ShotTransition.Cut, 0f);
                s.path = new[] { Mk(g, "P0_GameplaySpot", home.position, CageDoor) };
                s.lookAt = bossLook;
                s.fov = new Vector2(50f, 46f);
                s.handheld = 0.15f;
                Flashes(s, 45f, 0, FlashFocusMode.LookTarget, 20f, 0.6f);
                // 문은 6번 샷에서 이미 열려 있음. 이 샷부터 미리보기할 때를 위해 열린 상태로 맞춤 (이미 열려 있으면 변화 없음)
                if (door != null) Cue(s, 0f, e => UnityEventTools.AddVoidPersistentListener(e, door.SnapOpen));
                if (walker != null) Cue(s, 0f, e => UnityEventTools.AddIntPersistentListener(e, walker.Walk, 3));
                if (sweep != null && bossLook != null)
                    Cue(s, 0f, e => UnityEventTools.AddObjectPersistentListener(e, sweep.FocusOn, bossLook));
                shots.Add(s);
            }

            // 12. 링 안의 챔피언: 로우앵글 전신, 잽, 조명 집중 (암전에서 밝아짐)
            {
                Transform g = Group(shotsRoot, "12_Champion");
                var s = Shot("Champion", 4.5f, ShotTransition.DipToBlack, 1.2f);
                s.path = new[]
                {
                    Mk(g, "P0", new Vector3(1.75f, 3.0f, -0.3f), BossFocus + new Vector3(0.1f, 0f, 0f)),
                    Mk(g, "P1", new Vector3(0.3f, 3.1f, 0.55f), BossFocus + new Vector3(0f, 0.05f, -0.05f)),
                };
                s.fov = new Vector2(44f, 40f);
                // 앞 샷을 짧게 잘라 문 닫히는 장면이 없으므로 여기서 닫힌 상태로 맞춤
                if (door != null) Cue(s, 0f, e => UnityEventTools.AddVoidPersistentListener(e, door.SnapClosed));
                s.handheld = 0.15f;
                Flashes(s, 60f, 90, FlashFocusMode.None, 22f, 0f);
                // 걷기가 덜 끝났어도 자리에 세움 (컷이 바뀌는 순간이라 티 안 남)
                if (walker != null) Cue(s, 0f, e => UnityEventTools.AddIntPersistentListener(e, walker.PlaceAtEnd, 3));
                if (sweep != null) Cue(s, 0f, e => UnityEventTools.AddFloatPersistentListener(e, sweep.FocusRing, 4.3f));
                if (boss != null)
                {
                    Cue(s, 0.8f, e => UnityEventTools.AddStringPersistentListener(e, boss.CrossFade, "JAB"));
                    Cue(s, 2.8f, e => UnityEventTools.AddStringPersistentListener(e, boss.CrossFade, "IDLE"));
                }
                shots.Add(s);
            }

            // 13. 대치 (게임 시점 그대로, 레터박스가 걷히면 경기 시작)
            {
                Transform g = Group(shotsRoot, "13_FaceOff");
                var s = Shot("Face Off", 2.4f, ShotTransition.Cut, 0f);
                s.path = new[] { MkPose(g, "P0_GameplayView", home) };
                s.fov = new Vector2(homeFov, homeFov);
                s.handheld = 0f;
                Flashes(s, 60f, 80, FlashFocusMode.None, 22f, 0f);
                shots.Add(s);
            }

            d.Shots.Clear();
            d.Shots.AddRange(shots);
        }

        static ShowShot Shot(string name, float duration, ShotTransition transition, float transitionTime) =>
            new ShowShot { name = name, duration = duration, transition = transition, transitionTime = transitionTime };

        static void Walk(ShowShot s, float bob, float steps, float handheld)
        {
            s.walkBob = bob;
            s.stepsPerSecond = steps;
            s.handheld = handheld;
        }

        static void Flashes(ShowShot s, float rate, int burst, FlashFocusMode focus, float radius, float bias)
        {
            s.flashRate = rate;
            s.flashBurst = burst;
            s.flashFocus = focus;
            s.flashFocusRadius = radius;
            s.flashFocusBias = bias;
        }

        static void Cue(ShowShot s, float time, System.Action<UnityEvent> wire)
        {
            var ev = new ShotEvent { time = time, action = new UnityEvent() };
            wire(ev.action);
            var list = new List<ShotEvent>(s.events) { ev };
            s.events = list.ToArray();
        }

        /// <summary>남쪽 계단 통로(x=0) 위 z 지점의 눈높이 위치.</summary>
        static Vector3 Aisle(float z)
        {
            float floor = z <= -82f ? 14.9f : Mathf.Max(0.11f, 14.9f - 0.229f * (z + 82f));
            return new Vector3(0f, floor + 1.75f, z);
        }

        /// <summary>반대편(북쪽) 계단 통로(x=0) 위 z 지점에서 바닥 + eye 높이 위치.</summary>
        static Vector3 AisleN(float z, float eye)
        {
            float floor = z >= 82f ? 14.9f : Mathf.Max(0.11f, 14.9f - 0.229f * (82f - z));
            return new Vector3(0f, floor + eye, z);
        }

        static float _bossFootOffset = 0.13f;

        /// <summary>북쪽 통로 z 지점의 보스 발(루트) 위치. 계단 앞 모서리를 잇는 경사 (꼭대기 14.94, 바닥 0.11).</summary>
        static Vector3 BossFoot(float z)
        {
            float floor = z >= 82f ? 14.94f : Mathf.Max(0.11f, 14.94f - 0.2302f * (82f - z));
            return new Vector3(0f, floor + _bossFootOffset, z);
        }

        static Transform Group(Transform parent, string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        static Transform Empty(Transform parent, string name, Vector3 pos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.position = pos;
            return t;
        }

        static Transform Mk(Transform parent, string name, Vector3 pos, Vector3 lookAt)
        {
            Transform t = Empty(parent, name, pos);
            t.rotation = Quaternion.LookRotation(lookAt - pos, Vector3.up);
            return t;
        }

        static Transform MkPose(Transform parent, string name, Pose pose)
        {
            Transform t = Empty(parent, name, pose.position);
            t.rotation = pose.rotation;
            return t;
        }

        // ---------------- 입장 게이트 ----------------

        /// <summary>
        /// 관중석 계단 꼭대기 통로 입구. 로컬 +z 가 링 쪽. 남쪽(선수)은 yaw 0, 반대편 북쪽(보스)은 yaw 180.
        /// </summary>
        static WalkoutGate BuildGate(Transform root, string name, Vector3 pos, float yaw, Material wall, Material led, Material sign,
            Color ledColor, Color backColor, Color strobeColor)
        {
            var gateGo = new GameObject(name);
            gateGo.transform.SetParent(root, false);
            gateGo.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            Transform g = gateGo.transform;

            // 통로 입구는 관중석 14열 카드 좌석(x≈±1.8~3.3, z≈-84.5) 사이에 있다.
            // 정면 벽을 두껍게(z -85.2 ~ -83.2) 만들어 그 좌석 카드를 벽 안에 감춘다.
            const float halfW = 1.1f, h = 3.9f;          // 통로 안쪽 폭/높이
            const float front = 1.3f, back = -1.2f;       // 정면 벽 앞/뒤 (게이트 기준 로컬 z)
            const float depth = 6.4f;                     // 정면 벽 뒤로 통로 길이
            const float outer = 4.4f, top = 6.6f;         // 정면 구조물 반폭 / 높이
            float fz = (front + back) * 0.5f, fd = front - back;
            float tz = back - depth * 0.5f;               // 통로 중심 z
            float sideW = outer - halfW;

            // 정면(관중석 쪽) 구조물: 입구 양옆 + 위
            Box(g, "Facade_L", new Vector3(-(halfW + sideW * 0.5f), (top - 1.5f) * 0.5f, fz), new Vector3(sideW, top + 1.5f, fd), wall);
            Box(g, "Facade_R", new Vector3(halfW + sideW * 0.5f, (top - 1.5f) * 0.5f, fz), new Vector3(sideW, top + 1.5f, fd), wall);
            Box(g, "Facade_Top", new Vector3(0f, (h + top) * 0.5f, fz), new Vector3(halfW * 2f, top - h, fd), wall);
            // 통로 안
            Box(g, "Tunnel_L", new Vector3(-(halfW + 0.2f), h * 0.5f - 0.3f, tz), new Vector3(0.4f, h + 0.6f, depth), wall);
            Box(g, "Tunnel_R", new Vector3(halfW + 0.2f, h * 0.5f - 0.3f, tz), new Vector3(0.4f, h + 0.6f, depth), wall);
            Box(g, "Tunnel_Ceiling", new Vector3(0f, h + 0.15f, tz), new Vector3(halfW * 2f + 0.8f, 0.3f, depth), wall);
            Box(g, "Tunnel_Back", new Vector3(0f, h * 0.5f - 0.3f, back - depth - 0.15f), new Vector3(halfW * 2f + 0.8f, h + 0.9f, 0.3f), wall);
            Box(g, "Tunnel_Floor", new Vector3(0f, -0.05f, back - 1.5f + 0.1f), new Vector3(halfW * 2f, 0.3f, 3.2f), wall);

            float fl = front + 0.05f;
            var leds = new List<Renderer>
            {
                Box(g, "LED_Frame_L", new Vector3(-(halfW + 0.06f), h * 0.5f, fl), new Vector3(0.12f, h, 0.08f), led, false),
                Box(g, "LED_Frame_R", new Vector3(halfW + 0.06f, h * 0.5f, fl), new Vector3(0.12f, h, 0.08f), led, false),
                Box(g, "LED_Frame_Top", new Vector3(0f, h + 0.06f, fl), new Vector3(halfW * 2f + 0.24f, 0.12f, 0.08f), led, false),
                Box(g, "LED_Edge_L", new Vector3(-outer + 0.06f, (top - 1.5f) * 0.5f, fl), new Vector3(0.12f, top + 1.5f, 0.08f), led, false),
                Box(g, "LED_Edge_R", new Vector3(outer - 0.06f, (top - 1.5f) * 0.5f, fl), new Vector3(0.12f, top + 1.5f, 0.08f), led, false),
                Box(g, "LED_Edge_Top", new Vector3(0f, top - 0.06f, fl), new Vector3(outer * 2f, 0.12f, 0.08f), led, false),
                Box(g, "LED_Ceiling_L", new Vector3(-(halfW - 0.1f), h - 0.06f, tz), new Vector3(0.08f, 0.06f, depth), led, false),
                Box(g, "LED_Ceiling_R", new Vector3(halfW - 0.1f, h - 0.06f, tz), new Vector3(0.08f, 0.06f, depth), led, false),
                Box(g, "LED_Floor_L", new Vector3(-(halfW - 0.1f), 0.14f, back - 1.5f + 0.1f), new Vector3(0.08f, 0.05f, 3.2f), led, false),
                Box(g, "LED_Floor_R", new Vector3(halfW - 0.1f, 0.14f, back - 1.5f + 0.1f), new Vector3(0.08f, 0.05f, 3.2f), led, false),
            };

            // 입구 위 로고 사인
            Texture2D wordmark = sign.GetTexture("_MainTex") as Texture2D;
            float aspect = wordmark != null ? wordmark.width / (float)wordmark.height : 4f;
            var signGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            signGo.name = "Sign";
            Object.DestroyImmediate(signGo.GetComponent<Collider>());
            signGo.transform.SetParent(g, false);
            signGo.transform.localPosition = new Vector3(0f, (h + top) * 0.5f + 0.1f, fl + 0.02f);
            signGo.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            signGo.transform.localScale = new Vector3(3.6f, 3.6f / aspect, 1f);
            var signR = signGo.GetComponent<MeshRenderer>();
            signR.sharedMaterial = sign;
            signR.shadowCastingMode = ShadowCastingMode.Off;

            // 조명: 통로 안쪽 역광 + 스트로브
            Light backLight = NewLight(g, "Backlight", LightType.Spot, new Vector3(0f, h - 0.4f, back - depth + 0.4f), 600f, 18f,
                backColor);
            backLight.spotAngle = 85f;
            backLight.innerSpotAngle = 40f;
            backLight.transform.localRotation = Quaternion.LookRotation(new Vector3(0f, -h + 0.4f, depth + 1.5f));
            Light strobe = NewLight(g, "Strobe", LightType.Point, new Vector3(0f, h - 0.3f, back - 1.5f), 400f, 9f,
                strobeColor);

            // 통로 연기 (바닥 안개 파티클 복사)
            GameObject floorFog = GameObject.Find("ArenaAtmosphere/Floor Fog");
            if (floorFog != null)
            {
                GameObject haze = Object.Instantiate(floorFog, g);
                haze.name = "TunnelHaze";
                haze.transform.localPosition = new Vector3(0f, 0.7f, tz + 0.8f);
                haze.transform.localRotation = Quaternion.identity;
                var ps = haze.GetComponent<ParticleSystem>();
                var main = ps.main;
                main.startSize = new ParticleSystem.MinMaxCurve(2.5f, 4f);
                main.startLifetime = 9f;
                main.maxParticles = 30;
                main.prewarm = true;
                var shape = ps.shape;
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = new Vector3(halfW * 2f, 0.8f, depth + 1f);
                var em = ps.emission;
                em.rateOverTime = 3f;
            }

            var gate = gateGo.AddComponent<WalkoutGate>();
            Set(gate, "data", AssetDatabase.LoadAssetAtPath<WalkoutGateSO>(SoDir + "/WalkoutGate.asset"));
            SetArray(gate, "leds", leds.ToArray());
            SetArray(gate, "strobeLights", strobe);
            Set(gate, "backLight", backLight);
            var so = new SerializedObject(gate);
            so.FindProperty("ledColor").colorValue = ledColor;
            so.ApplyModifiedPropertiesWithoutUndo();
            return gate;
        }

        static Renderer Box(Transform parent, string name, Vector3 localPos, Vector3 size, Material mat, bool shadows = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = size;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return r;
        }

        static Light NewLight(Transform parent, string name, LightType type, Vector3 localPos, float intensity, float range, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var l = go.AddComponent<Light>();
            l.type = type;
            l.intensity = intensity;
            l.range = range;
            l.color = color;
            l.shadows = LightShadows.None;
            return l;
        }

        // ---------------- 씬 오브젝트 연결 ----------------

        static Camera FindCamera()
        {
            GameObject go = GameObject.Find("Main Camera (1)");
            if (go != null && go.TryGetComponent(out Camera c)) return c;
            return Camera.main;
        }

        static ShowClipPlayer SetupDoor()
        {
            GameObject door = GameObject.Find("boxing-arena/NurbsPath.009");
            if (door == null || door.GetComponent<Animator>() == null) return null;
            var p = door.GetComponent<ShowClipPlayer>();
            if (p == null) p = Undo.AddComponent<ShowClipPlayer>(door);
            Set(p, "openClip", AssetDatabase.LoadAssetAtPath<AnimationClip>(DoorOpenClip));
            Set(p, "closeClip", AssetDatabase.LoadAssetAtPath<AnimationClip>(DoorCloseClip));
            return p;
        }

        static ShowAnimatorCue SetupBoss()
        {
            GameObject boss = GameObject.Find("CharacterBoxer");
            if (boss == null || boss.GetComponent<Animator>() == null) return null;
            var c = boss.GetComponent<ShowAnimatorCue>();
            if (c == null) c = Undo.AddComponent<ShowAnimatorCue>(boss);
            return c;
        }

        /// <summary>보스 입장 동선: 북쪽 게이트 → 통로 위/아래 → 철장 문 → 원래 자리. 마커는 ArenaShow/BossWalk 아래.</summary>
        static ShowWalker SetupWalker(Transform root, ShowAnimatorCue bossCue)
        {
            if (bossCue == null) return null;
            GameObject boss = bossCue.gameObject;
            Transform bt = boss.transform;

            // 보스 루트가 링 바닥보다 얼마나 떠 있는지 (계단 경로에도 똑같이 적용)
            Physics.SyncTransforms();
            _bossFootOffset = Physics.Raycast(bt.position + Vector3.up, Vector3.down, out RaycastHit hit, 3f)
                ? Mathf.Clamp(bt.position.y - hit.point.y, -0.2f, 0.4f)
                : 0.13f;

            var w = boss.GetComponent<ShowWalker>();
            if (w == null) w = Undo.AddComponent<ShowWalker>(boss);
            Undo.RecordObject(w, "Setup boss walker");

            Transform walkRoot = Group(root, "BossWalk");
            Transform lookTarget = Empty(walkRoot, "BossLookTarget", bt.position + Vector3.up * BossLookHeight);

            Quaternion faceRing = Quaternion.Euler(0f, 180f, 0f);
            float ringY = bt.position.y; // 링/에이프런 바닥 + 오프셋
            // 철장 문 바깥 에이프런 → 문 → 안쪽 → 보스 자리 (문짝은 열리면 동쪽(x+)으로 나가므로 서쪽으로 붙어 들어옴)
            var cage = new[]
            {
                new Vector3(2.85f, ringY, -9.2f),
                new Vector3(2.7f, ringY, -6.7f),
                new Vector3(1.9f, ringY, -5.2f),
                new Vector3(0.3f, ringY, -4.7f),
            };

            w.Paths.Clear();
            w.Paths.AddRange(new[]
            {
                WalkPath(walkRoot, "0_GateWalkOut", 0.85f, faceRing, BossFoot(86.3f), BossFoot(82.6f)),
                WalkPath(walkRoot, "1_AisleTop", 1.25f, faceRing, BossFoot(82.6f), BossFoot(70f), BossFoot(56f)),
                WalkPath(walkRoot, "2_AisleBottom", 1.3f, faceRing, BossFoot(46f), BossFoot(30f), BossFoot(18f)),
                WalkPath(walkRoot, "3_IntoCage", 1.35f, bt.rotation, cage[0], cage[1], cage[2], cage[3], bt.position),
            });
            EditorUtility.SetDirty(w);
            var so = new SerializedObject(w);
            so.FindProperty("lookHeight").floatValue = BossLookHeight;
            so.FindProperty("lookTarget").objectReferenceValue = lookTarget;
            so.ApplyModifiedProperties();
            return w;
        }

        static ShowWalker.WalkPath WalkPath(Transform parent, string name, float speed, Quaternion endFacing, params Vector3[] points)
        {
            Transform g = Group(parent, name);
            var markers = new Transform[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                markers[i] = Empty(g, "W" + i, points[i]);
                Vector3 dir = i + 1 < points.Length ? points[i + 1] - points[i] : Vector3.zero;
                dir.y = 0f;
                markers[i].rotation = i + 1 < points.Length && dir.sqrMagnitude > 1e-4f
                    ? Quaternion.LookRotation(dir, Vector3.up)
                    : endFacing;
            }
            return new ShowWalker.WalkPath { name = name, points = markers, speed = speed };
        }

        // ---------------- 관중 플래시 파티클 ----------------

        static void BuildFlashParticles(Transform parent, Material material)
        {
            var go = new GameObject("Flashes");
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.duration = 1f;
            main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startSpeed = 0f;
            main.startLifetime = 0.12f;
            main.startSize = 1f;
            main.maxParticles = 1500;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.gravityModifier = 0f;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = false;

            ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
            size.enabled = true;
            var sizeCurve = new AnimationCurve(
                new Keyframe(0f, 0.55f), new Keyframe(0.12f, 1f), new Keyframe(0.45f, 0.7f), new Keyframe(1f, 0.15f));
            size.size = new ParticleSystem.MinMaxCurve(1f, sizeCurve);

            ParticleSystem.ColorOverLifetimeModule color = ps.colorOverLifetime;
            color.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.85f, 0.25f), new GradientAlphaKey(0f, 1f) });
            color.color = new ParticleSystem.MinMaxGradient(g);

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.alignment = ParticleSystemRenderSpace.View;
            r.sortMode = ParticleSystemSortMode.None;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.sharedMaterial = material;
        }

        // ---------------- 직렬화 필드 ----------------

        static void Set(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetArray(Object target, string field, params Object[] values)
        {
            var so = new SerializedObject(target);
            SerializedProperty list = so.FindProperty(field);
            list.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------------- 에셋 ----------------

        static void PrepareTextures()
        {
            if (AssetImporter.GetAtPath(TexDir + "/CameraFlash.png") is TextureImporter flash)
            {
                flash.textureType = TextureImporterType.Default;
                flash.alphaIsTransparency = true;
                flash.mipmapEnabled = true;
                flash.wrapMode = TextureWrapMode.Clamp;
                flash.SaveAndReimport();
            }
            if (AssetImporter.GetAtPath(TexDir + "/ScreenFlash.png") is TextureImporter screen)
            {
                screen.textureType = TextureImporterType.Sprite;
                screen.spriteImportMode = SpriteImportMode.Single;
                screen.alphaIsTransparency = true;
                screen.mipmapEnabled = false;
                screen.wrapMode = TextureWrapMode.Clamp;
                screen.SaveAndReimport();
            }
        }

        static Material Mat(string name, string shaderName, System.Action<Material> setup)
        {
            if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder(Root, "Materials");
            string path = $"{MatDir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find(shaderName);
            if (m == null)
            {
                m = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(m, path);
            }
            else if (shader != null && m.shader != shader) m.shader = shader;
            setup(m);
            EditorUtility.SetDirty(m);
            AssetDatabase.SaveAssetIfDirty(m);
            return m;
        }
    }
}
