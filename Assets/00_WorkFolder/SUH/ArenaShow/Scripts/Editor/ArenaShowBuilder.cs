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

        static readonly Vector3 GatePos = new Vector3(0f, 14.9f, -84f);
        static readonly Vector3 BossGatePos = new Vector3(0f, 14.9f, 84f);
        static readonly Vector3 BossFocus = new Vector3(-1.7f, 4.7f, -5.7f);
        const float BossLookHeight = 2.7f;
        static readonly Vector3 CageDoor = new Vector3(2.85f, 4.1f, -6.9f);
        static readonly Vector3 BossGateLook = new Vector3(0f, 16.8f, 84f);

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
            var heights = AssetDatabase.LoadAssetAtPath<BoxerHeightSO>(SoDir + "/BoxerHeight.asset");
            Set(director, "heights", heights);
            _playerEye = heights.PlayerEye;
            Set(director, "targetCamera", cam);

            var overlayGo = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(OverlayPrefab), root.transform);
            overlayGo.name = "Overlay";
            Set(director, "overlay", overlayGo.GetComponent<ShowOverlay>());

            var flashGo = new GameObject("CrowdFlashes");
            flashGo.transform.SetParent(root.transform, false);
            var flashes = flashGo.AddComponent<CrowdCameraFlashes>();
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

            WalkoutGate gate = BuildGate(root.transform, "WalkoutGate", GatePos, 0f, wallMat, ledMat, signMat,
                PlayerLed, new Color(1f, 0.93f, 0.82f), new Color(0.75f, 0.88f, 1f));
            WalkoutGate bossGate = BuildGate(root.transform, "BossGate", BossGatePos, 180f, wallMat, bossLedMat, signMat,
                BossLed, new Color(1f, 0.62f, 0.5f), new Color(1f, 0.55f, 0.5f));

            ShowClipPlayer door = SetupDoor();
            BuildCageStairs(wallMat);
            ShowAnimatorCue boss = SetupBoss();
            ShowWalker walker = SetupWalker(root.transform, boss);
            CrowdSweepLights sweep = Object.FindFirstObjectByType<CrowdSweepLights>();
            GameObject hud = GameObject.Find("BroadcastHUD");
            Transform vrGloves = cam.transform.Find("PlayerBoxingGloves");
            var hideList = new List<GameObject>();
            if (hud != null) hideList.Add(hud);
            if (vrGloves != null) hideList.Add(vrGloves.gameObject);
            if (hideList.Count > 0) SetArray(director, "hideDuringShow", hideList.ToArray());

            BuildShots(director, root.transform, cam, gate, bossGate, door, boss, walker, sweep);

            if (walker != null) UnityEventTools.AddVoidPersistentListener(director.ShowStarted, walker.Hide);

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
                if (walker != null) Cue(s, 0f, e => UnityEventTools.AddVoidPersistentListener(e, walker.Hide));
                shots.Add(s);
            }

            float eye = _playerEye;
            float lift = eye - 1.75f;
            Vector3 tunnelEnd = new Vector3(0f, GatePos.y + eye, -85.6f);

            {
                Transform g = Group(shotsRoot, "02_Tunnel");
                var s = Shot("Walkout Tunnel", 4.5f, ShotTransition.DipToBlack, 0.8f);
                s.path = new[]
                {
                    Mk(g, "P0", new Vector3(0f, GatePos.y + eye, -88.6f), new Vector3(0f, 15.9f + lift, -70f)),
                    Mk(g, "P1", tunnelEnd, new Vector3(0f, 15.2f + lift, -64f)),
                };
                s.ease = linear;
                s.fov = new Vector2(46f, 48f);
                Walk(s, 0.03f, 1.6f, 0.3f);
                Flashes(s, 12f, 0, FlashFocusMode.Camera, 30f, 0.5f);
                Cue(s, 0.2f, e => UnityEventTools.AddFloatPersistentListener(e, gate.Strobe, 4.6f));
                shots.Add(s);
            }

            {
                Transform g = Group(shotsRoot, "03_StepOut");
                var s = Shot("Step Out", 5f, ShotTransition.WhiteFlash, 0.7f);
                s.path = new[]
                {
                    Mk(g, "P0", tunnelEnd, new Vector3(0f, 13f + lift, -55f)),
                    Mk(g, "P1", new Vector3(0f, GatePos.y + eye, -83f), new Vector3(-3f, 27f, -52f)),
                    Mk(g, "P2", Aisle(-78f), new Vector3(0f, 9f + lift, -45f)),
                    Mk(g, "P3", Aisle(-74f), new Vector3(0.3f, 6.5f + lift, -40f)),
                };
                s.ease = linear;
                s.fov = new Vector2(50f, 52f);
                Walk(s, 0.045f, 1.8f, 0.3f);
                Flashes(s, 60f, 70, FlashFocusMode.Camera, 26f, 0.75f);
                s.followSpot = true;
                shots.Add(s);
            }

            {
                Transform g = Group(shotsRoot, "04_CrowdReaction");
                var s = Shot("Crowd Reaction", 5f, ShotTransition.Cut, 0f);
                Vector3 a1 = Aisle(-71f), a2 = Aisle(-67f) + new Vector3(0.1f, 0f, 0f);
                s.path = new[]
                {
                    Mk(g, "P0", Aisle(-74f), new Vector3(0.3f, 6.5f + lift, -40f)),
                    Mk(g, "P1", a1, new Vector3(-5f, a1.y - 2.2f, a1.z + 8f)),
                    Mk(g, "P2", a2, new Vector3(5f, a2.y - 2.4f, a2.z + 8f)),
                    Mk(g, "P3", Aisle(-62f), new Vector3(0f, 5.5f + lift, -30f)),
                };
                s.ease = linear;
                s.fov = new Vector2(52f, 52f);
                Walk(s, 0.04f, 1.8f, 0.3f);
                Flashes(s, 80f, 60, FlashFocusMode.Camera, 22f, 0.85f);
                Cue(s, 0f, e => UnityEventTools.AddFloatPersistentListener(e, gate.Strobe, 3.8f));
                shots.Add(s);
            }

            Vector3 aisleEnd = new Vector3(0.3f, 0.11f + eye, -16.4f);
            {
                Transform g = Group(shotsRoot, "05_Descend");
                var s = Shot("Descend", 18.5f, ShotTransition.Cut, 0f);
                Vector3 ring = new Vector3(0f, 3.6f + lift, 0f);
                Vector3 d2 = Aisle(-47f), d4 = Aisle(-31f);
                s.path = new[]
                {
                    Mk(g, "P0", Aisle(-62f), new Vector3(0f, 5.5f + lift, -30f)),
                    Mk(g, "P1", Aisle(-55f), ring),
                    Mk(g, "P2", d2, new Vector3(-6f, d2.y - 2f, d2.z + 7f)),
                    Mk(g, "P3", Aisle(-39f), new Vector3(3f, 24f, -8f)),
                    Mk(g, "P4", d4, new Vector3(6f, d4.y - 2f, d4.z + 7f)),
                    Mk(g, "P5", Aisle(-23f), ring),
                    Mk(g, "P6", aisleEnd, new Vector3(2.86f, 3.9f, -6.9f)),
                };
                s.ease = linear;
                s.fov = new Vector2(52f, 54f);
                Walk(s, 0.045f, 1.8f, 0.25f);
                Flashes(s, 55f, 0, FlashFocusMode.Camera, 22f, 0.75f);
                s.followSpot = true;
                s.lowerThird = new LowerThird
                {
                    show = true, delay = 1.0f, hold = 4.2f,
                    label = "도전자", title = "플레이어", subtitle = "랭킹 데뷔전",
                    accent = new Color(212f / 255f, 22f / 255f, 28f / 255f)
                };
                shots.Add(s);
            }

            Vector3 doorLook = new Vector3(2.86f, 3.7f + lift, -6.9f);
            Vector3 stairFoot = Stair(12.6f, 0.11f + eye);
            {
                Transform g = Group(shotsRoot, "06_Approach");
                var s = Shot("Approach", 6.5f, ShotTransition.Cut, 0f);
                float floorEye = 0.11f + eye;
                s.path = new[]
                {
                    Mk(g, "P0", aisleEnd, new Vector3(2.86f, 3.9f, -6.9f)),
                    Mk(g, "P1", new Vector3(0.9f, floorEye, -15.6f), new Vector3(-14f, 1.5f, -12f)),
                    Mk(g, "P2", new Vector3(1.9f, floorEye, -14.6f), new Vector3(1.5f, 13f, -8f)),
                    Mk(g, "P3", new Vector3(3.1f, floorEye, -13.4f), new Vector3(16f, 5f, -9f)),
                    Mk(g, "P4", stairFoot, doorLook - Vector3.up * 0.3f),
                };
                s.ease = linear;
                s.fov = new Vector2(54f, 54f);
                Walk(s, 0.035f, 1.6f, 0.25f);
                Flashes(s, 60f, 0, FlashFocusMode.Camera, 20f, 0.7f);
                s.followSpot = true;
                if (door != null) Cue(s, 4.6f, e => UnityEventTools.AddVoidPersistentListener(e, door.PlayOpen));
                shots.Add(s);
            }

            {
                Transform g = Group(shotsRoot, "07_IntoTheCage");
                var s = Shot("Into The Cage", 5.5f, ShotTransition.Cut, 0f);
                s.path = new[]
                {
                    Mk(g, "P0", stairFoot, doorLook - Vector3.up * 0.3f),
                    Mk(g, "P1", OnStairs(11.8f, eye), Stair(10.2f, 0.9f)),
                    Mk(g, "P2", OnStairs(10.6f, eye), Stair(9.0f, 2.6f + lift)),
                    Mk(g, "P3", OnStairs(9.55f, eye), doorLook + Vector3.up * 0.1f),
                    Mk(g, "P4", OnStairs(8.6f, eye), new Vector3(2.0f, 3.9f + lift, -4f)),
                    Mk(g, "P5", OnStairs(6.6f, eye), new Vector3(0.3f, 3.8f + lift, -2.5f)),
                };
                s.ease = new AnimationCurve(new Keyframe(0f, 0f, 1f, 1f), new Keyframe(1f, 1f, 0f, 0f));
                s.fov = new Vector2(54f, 52f);
                Walk(s, 0.05f, 1.9f, 0.25f);
                Flashes(s, 40f, 0, FlashFocusMode.Camera, 20f, 0.6f);
                shots.Add(s);
            }

            Vector3 cageSpot = new Vector3(1.6f, 2.23f + eye, -4.4f);
            {
                Transform g = Group(shotsRoot, "07b_CageLook");
                var s = Shot("Cage Look", 5f, ShotTransition.Cut, 0f);
                Vector3 c0 = OnStairs(6.6f, eye);
                s.path = new[]
                {
                    Mk(g, "P0", c0, new Vector3(0.3f, 3.8f + lift, -2.5f)),
                    Mk(g, "P1", Vector3.Lerp(c0, cageSpot, 0.33f), new Vector3(-22f, 7f, 2f)),
                    Mk(g, "P2", Vector3.Lerp(c0, cageSpot, 0.66f), new Vector3(-8f, 16f, 12f)),
                    Mk(g, "P3", cageSpot, new Vector3(0f, 15f, 70f)),
                };
                s.ease = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
                s.fov = new Vector2(52f, 50f);
                Walk(s, 0.02f, 1.4f, 0.25f);
                Flashes(s, 50f, 0, FlashFocusMode.Camera, 20f, 0.6f);
                shots.Add(s);
            }

            Transform bossLook = walker != null ? walker.LookTarget : null;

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
                if (walker != null) Cue(s, 0f, e => UnityEventTools.AddIntPersistentListener(e, walker.Walk, 0));
                if (boss != null) Cue(s, 0.02f, e => UnityEventTools.AddStringPersistentListener(e, boss.CrossFade, "WALK_GATE"));
                if (sweep != null && bossLook != null)
                    Cue(s, 0.4f, e => UnityEventTools.AddObjectPersistentListener(e, sweep.FocusOn, bossLook));
                Cue(s, 1.0f, e => UnityEventTools.AddFloatPersistentListener(e, bossGate.Strobe, 4.5f));
                shots.Add(s);
            }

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
                if (boss != null) Cue(s, 0.02f, e => UnityEventTools.AddStringPersistentListener(e, boss.CrossFade, "WALK_SHOWBOAT"));
                if (sweep != null && bossLook != null)
                    Cue(s, 0f, e => UnityEventTools.AddObjectPersistentListener(e, sweep.FocusOn, bossLook));
                Cue(s, 0f, e => UnityEventTools.AddFloatPersistentListener(e, bossGate.Strobe, 1.2f));
                s.lowerThird = new LowerThird
                {
                    show = true, delay = 1.0f, hold = 4.4f,
                    label = "챔피언", title = "보스", subtitle = "12전 12승 무패",
                    accent = new Color(6f / 255f, 6f / 255f, 6f / 255f)
                };
                shots.Add(s);
            }

            {
                Transform g = Group(shotsRoot, "09b_BossLongLens");
                var s = Shot("Boss Long Lens", 3.5f, ShotTransition.Cut, 0f);
                s.path = new[]
                {
                    Mk(g, "P0", new Vector3(0.5f, 0.9f, 15.5f), new Vector3(0f, 15f, 70f)),
                    Mk(g, "P1", new Vector3(0.3f, 0.9f, 16.2f), new Vector3(0f, 14f, 70f)),
                };
                s.ease = linear;
                s.lookAt = bossLook;
                s.fov = new Vector2(13f, 10.5f);
                s.handheld = 0.3f;
                Flashes(s, 80f, 30, FlashFocusMode.LookTarget, 22f, 0.8f);
                s.followSpot = true;
                s.followSpotTarget = walker != null ? walker.transform : null;
                shots.Add(s);
            }

            {
                Transform g = Group(shotsRoot, "09c_LightsUp");
                var s = Shot("Lights Up", 3f, ShotTransition.Cut, 0f);
                s.path = new[]
                {
                    Mk(g, "P0", new Vector3(-9f, 1.4f, 19f), new Vector3(-4f, 13f, 4f)),
                    Mk(g, "P1", new Vector3(-8f, 1.4f, 18f), new Vector3(5f, 14f, -1f)),
                };
                s.ease = linear;
                s.fov = new Vector2(44f, 40f);
                s.handheld = 0.2f;
                Flashes(s, 60f, 0, FlashFocusMode.Camera, 24f, 0.7f);
                shots.Add(s);
            }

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

            {
                Transform g = Group(shotsRoot, "10b_CrowdRoar");
                var s = Shot("Crowd Roar", 3f, ShotTransition.Cut, 0f);
                s.path = new[]
                {
                    Mk(g, "P0", new Vector3(-5f, 1.7f, -15f), new Vector3(-17f, 5f, -22f)),
                    Mk(g, "P1", new Vector3(-6f, 1.7f, -15.6f), new Vector3(-8f, 7f, -30f)),
                };
                s.ease = linear;
                s.fov = new Vector2(46f, 44f);
                s.handheld = 0.3f;
                Flashes(s, 90f, 60, FlashFocusMode.Camera, 22f, 0.85f);
                shots.Add(s);
            }

            {
                Transform g = Group(shotsRoot, "11_BossEntersCage");
                var s = Shot("Boss Enters Cage", 3.0f, ShotTransition.Cut, 0f);
                s.path = new[] { Mk(g, "P0_GameplaySpot", home.position, CageDoor) };
                s.lookAt = bossLook;
                s.fov = new Vector2(50f, 46f);
                s.handheld = 0.15f;
                Flashes(s, 45f, 0, FlashFocusMode.LookTarget, 20f, 0.6f);
                if (door != null) Cue(s, 0f, e => UnityEventTools.AddVoidPersistentListener(e, door.SnapOpen));
                if (walker != null) Cue(s, 0f, e => UnityEventTools.AddIntPersistentListener(e, walker.Walk, 3));
                if (boss != null) Cue(s, 0.02f, e => UnityEventTools.AddStringPersistentListener(e, boss.CrossFade, "WALK_CAGE"));
                if (sweep != null && bossLook != null)
                    Cue(s, 0f, e => UnityEventTools.AddObjectPersistentListener(e, sweep.FocusOn, bossLook));
                shots.Add(s);
            }

            {
                Transform g = Group(shotsRoot, "12_Champion");
                var s = Shot("Champion", 4.5f, ShotTransition.DipToBlack, 1.2f);
                s.path = new[]
                {
                    Mk(g, "P0", new Vector3(1.75f, 3.0f, -0.3f), BossFocus + new Vector3(0.1f, 0f, 0f)),
                    Mk(g, "P1", new Vector3(0.3f, 3.1f, 0.55f), BossFocus + new Vector3(0f, 0.05f, -0.05f)),
                };
                s.fov = new Vector2(44f, 40f);
                if (door != null) Cue(s, 0f, e => UnityEventTools.AddVoidPersistentListener(e, door.SnapClosed));
                s.handheld = 0.15f;
                Flashes(s, 60f, 90, FlashFocusMode.None, 22f, 0f);
                if (walker != null) Cue(s, 0f, e => UnityEventTools.AddIntPersistentListener(e, walker.PlaceAtEnd, 3));
                if (sweep != null) Cue(s, 0f, e => UnityEventTools.AddFloatPersistentListener(e, sweep.FocusRing, 4.3f));
                if (boss != null)
                {
                    Cue(s, 0.8f, e => UnityEventTools.AddStringPersistentListener(e, boss.CrossFade, "JAB"));
                    Cue(s, 2.8f, e => UnityEventTools.AddStringPersistentListener(e, boss.CrossFade, "IDLE"));
                }
                shots.Add(s);
            }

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

        static Vector3 Stair(float r, float y) => new Vector3(0.38268f * r, y, -0.92388f * r);

        static Vector3 Aisle(float z)
        {
            float floor = Mathf.Clamp(-4.21f - 0.246f * z, 0.11f, 14.9f);
            return new Vector3(0f, floor + _playerEye, z);
        }

        static float _playerEye = 1.95f;

        static Vector3 OnStairs(float r, float eye)
        {
            float floor = r >= 11.4f ? 0.11f : r < 9.3f ? 2.23f : 0.11f + (7 - Mathf.FloorToInt((r - 9.3f) / 0.3f)) * 0.265f;
            return Stair(r, floor + eye);
        }

        static Vector3 AisleN(float z, float eye)
        {
            float floor = z >= 82f ? 14.9f : Mathf.Max(0.11f, 14.9f - 0.229f * (82f - z));
            return new Vector3(0f, floor + eye, z);
        }

        static float _bossFootOffset = 0.13f;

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

        static WalkoutGate BuildGate(Transform root, string name, Vector3 pos, float yaw, Material wall, Material led, Material sign,
            Color ledColor, Color backColor, Color strobeColor)
        {
            var gateGo = new GameObject(name);
            gateGo.transform.SetParent(root, false);
            gateGo.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            Transform g = gateGo.transform;

            const float halfW = 1.1f, h = 3.9f;
            const float front = 1.3f, back = -1.2f;
            const float depth = 6.4f;
            const float outer = 4.4f, top = 6.6f;
            float fz = (front + back) * 0.5f, fd = front - back;
            float tz = back - depth * 0.5f;
            float sideW = outer - halfW;

            Box(g, "Facade_L", new Vector3(-(halfW + sideW * 0.5f), (top - 1.5f) * 0.5f, fz), new Vector3(sideW, top + 1.5f, fd), wall);
            Box(g, "Facade_R", new Vector3(halfW + sideW * 0.5f, (top - 1.5f) * 0.5f, fz), new Vector3(sideW, top + 1.5f, fd), wall);
            Box(g, "Facade_Top", new Vector3(0f, (h + top) * 0.5f, fz), new Vector3(halfW * 2f, top - h, fd), wall);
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

            Light backLight = NewLight(g, "Backlight", LightType.Spot, new Vector3(0f, h - 0.4f, back - depth + 0.4f), 600f, 18f,
                backColor);
            backLight.spotAngle = 85f;
            backLight.innerSpotAngle = 40f;
            backLight.transform.localRotation = Quaternion.LookRotation(new Vector3(0f, -h + 0.4f, depth + 1.5f));
            Light strobe = NewLight(g, "Strobe", LightType.Point, new Vector3(0f, h - 0.3f, back - 1.5f), 400f, 9f,
                strobeColor);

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
            GameObjectUtility.SetStaticEditorFlags(door, 0);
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

        static void BuildCageStairs(Material stepMat)
        {
            const float apothem = 9.3f, floor = 0.11f, top = 2.23f, tread = 0.3f, width = 1.8f;
            const int steps = 8;
            var old = GameObject.Find("CageStairs");
            if (old != null) Undo.DestroyObjectImmediate(old);

            var root = new GameObject("CageStairs");
            Undo.RegisterCreatedObjectUndo(root, "Build Cage Stairs");
            root.transform.rotation = Quaternion.Euler(0f, 157.5f, 0f);
            Material nosingMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/00_WorkFolder/SUH/Toon/Materials/Canvas Grey_Toon.mat");
            float rise = (top - floor) / steps;
            for (int k = 1; k < steps; k++)
            {
                float stepTop = floor + k * rise;
                float outer = apothem + (steps - k) * tread;
                float length = outer - apothem + 0.05f;
                StairBlock(root.transform, "Step" + k, stepMat,
                    new Vector3(0f, (floor + stepTop) * 0.5f, apothem - 0.05f + length * 0.5f),
                    new Vector3(width, stepTop - floor, length));
                StairBlock(root.transform, "Nosing" + k, nosingMat,
                    new Vector3(0f, stepTop + 0.005f, outer - 0.04f),
                    new Vector3(width + 0.02f, 0.03f, 0.08f));
            }
        }

        static void StairBlock(Transform parent, string name, Material material, Vector3 localPos, Vector3 size)
        {
            var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = name;
            Object.DestroyImmediate(block.GetComponent<Collider>());
            block.transform.SetParent(parent, false);
            block.transform.localPosition = localPos;
            block.transform.localScale = size;
            block.GetComponent<Renderer>().sharedMaterial = material;
        }

        static ShowWalker SetupWalker(Transform root, ShowAnimatorCue bossCue)
        {
            if (bossCue == null) return null;
            GameObject boss = bossCue.gameObject;
            Transform bt = boss.transform;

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
            float ringY = bt.position.y;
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
                WalkPath(walkRoot, "0_GateWalkOut", 0.95f, faceRing, BossFoot(87.6f), BossFoot(82.4f)),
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
