using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace PoseFight.Audience.EditorTools
{
    /// <summary>
    /// Tools > Audience > Audience Optimizer
    /// One place for the crowd pipeline, so it can be re-run without scripting:
    ///  1. Build Variant Prefabs   - merge each Audience/Juror model into 1 mesh + 1 atlas material (1 draw call each)
    ///  2. Populate Seats          - random audience variants in the stands, jurors on the ringside chairs
    ///  3. Bake Crowd Card Atlas   - render every variant through the viewport frame into the back-row flipbook
    /// </summary>
    public class AudienceOptimizerWindow : EditorWindow
    {
        AudienceOptimizerSettings settings;
        SerializedObject so;
        Vector2 scroll;
        Dictionary<string, int> census;
        bool showSettings = true;

        [MenuItem("Tools/Audience/Audience Optimizer", priority = 0)]
        public static void Open() => GetWindow<AudienceOptimizerWindow>("Audience Optimizer").Show();

        void OnEnable()
        {
            settings = AudienceOptimizerSettings.Load();
            so = new SerializedObject(settings);
            census = AudienceSeatPopulator.Census();
        }

        void OnGUI()
        {
            if (settings == null) OnEnable();
            so.Update();
            scroll = EditorGUILayout.BeginScrollView(scroll);

            EditorGUILayout.HelpBox("관중 최적화 파이프라인. 위에서부터 순서대로 누르거나 'Run All' 한 번이면 됩니다.\n" +
                                    "모델(FBX)을 바꾼 뒤에는 1→2→3 을 다시 실행하세요.", MessageType.Info);

            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
            {
                Step("1. Build Variant Prefabs", "모델별로 파츠를 1개 메시 + 1개 아틀라스 머티리얼로 합쳐 Audience/Variants/<모델>/ 프리팹 생성 (드로우콜 5~6 → 1)",
                    () => Report(AudienceVariantBuilder.BuildAll(settings) + "개 변형 프리팹 생성"));
                Step("2. Populate Seats (Random)", "RealSeats 의 3D 관중을 랜덤 변형으로 교체, " + string.Join("/", settings.jurorGroups) + " 의자는 배심원(Juror). Seed 를 바꾸면 다른 배치",
                    () => { if (!ConfirmPopulate()) return; var r = AudienceSeatPopulator.Populate(settings); Report("관중 " + r.audience + "명 / 배심원 " + r.jurors + "명 배치"); });
                Step("2b. Apply Seat Forward Offset", "다리가 의자와 겹치지 않도록 앉은 캐릭터를 앞으로 " + settings.seatForwardOffset.ToString("F2") + "m 이동 (Settings 의 Seat Forward Offset). 값을 바꾸고 다시 누르면 차이만큼만 이동",
                    () => Report(AudienceSeatPopulator.ApplySeatOffset(settings) + "명 위치 조정"));
                Step("3. Bake Crowd Card Atlas", "뷰포트 프레임으로 관중 변형 x 앉은 클립을 플립북 아틀라스로 굽고, 뒷줄 카드마다 랜덤 변형 지정",
                    () => Report(CrowdCardAtlasBaker.Bake(settings) ? "카드 아틀라스 베이크 완료" : "베이크 실패/취소 (Console 확인)"));

                EditorGUILayout.Space(4);
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("Run All (1 → 2 → 3)", GUILayout.Height(30)))
                        Run(() =>
                        {
                            if (!ConfirmPopulate()) return;
                            AudienceVariantBuilder.BuildAll(settings);
                            AudienceSeatPopulator.Populate(settings);
                            CrowdCardAtlasBaker.Bake(settings);
                            Report("전체 완료");
                        });
                    if (GUILayout.Button("Fit Frame To Characters", GUILayout.Height(30), GUILayout.Width(180)))
                    {
                        if (EditorUtility.DisplayDialog("Fit Frame", "모든 관중 변형/클립의 크기에 맞춰 뷰포트 프레임을 다시 계산하고 카드 크기를 맞춥니다.\n그 다음 아틀라스를 다시 굽습니다.", "실행", "취소"))
                            Run(() => { if (CrowdCardAtlasBaker.FitFrame(settings)) CrowdCardAtlasBaker.Bake(settings); Report("프레임 맞춤 + 베이크 완료"); });
                    }
                }
            }

            EditorGUILayout.Space(8);
            DrawCensus();

            EditorGUILayout.Space(8);
            showSettings = EditorGUILayout.Foldout(showSettings, "Settings (" + AudienceOptimizerSettings.AssetPath + ")", true);
            if (showSettings)
            {
                var it = so.GetIterator();
                it.NextVisible(true);
                while (it.NextVisible(false))
                    if (it.name != "m_Script") EditorGUILayout.PropertyField(it, true);
                if (GUILayout.Button("Reload frame from CrowdAtlasFrame.txt")) { Undo.RecordObject(settings, "Reload frame"); settings.ReadFrameFile(); EditorUtility.SetDirty(settings); }
                var clips = settings.BakeClips();
                int total = settings.audienceModels.Count * clips.Count * settings.framesPerClip;
                int cols = Mathf.Max(1, Mathf.Min(total, settings.maxAtlasWidth / Mathf.Max(1, settings.cellSize)));
                int rows = Mathf.CeilToInt(total / (float)cols);
                EditorGUILayout.HelpBox($"예상 아틀라스: {cols * settings.cellSize} x {rows * settings.cellSize} ({total} frames)", MessageType.None);
            }

            var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(AudienceOptimizerSettings.CardsDir + "CrowdAtlas.png");
            if (atlas != null)
            {
                EditorGUILayout.LabelField("Crowd Atlas " + atlas.width + "x" + atlas.height, EditorStyles.boldLabel);
                float w = position.width - 30;
                var r = GUILayoutUtility.GetRect(w, w * atlas.height / atlas.width);
                EditorGUI.DrawTextureTransparent(r, atlas, ScaleMode.ScaleToFit);
            }

            EditorGUILayout.EndScrollView();
            so.ApplyModifiedProperties();
        }

        void Step(string title, string help, System.Action action)
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.helpBox))
            {
                using (new EditorGUILayout.VerticalScope())
                {
                    EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
                    EditorGUILayout.LabelField(help, EditorStyles.wordWrappedMiniLabel);
                }
                if (GUILayout.Button("Run", GUILayout.Width(60), GUILayout.Height(34))) Run(action);
            }
        }

        void Run(System.Action action)
        {
            so.ApplyModifiedProperties();
            try { action(); }
            catch (System.Exception e) { Debug.LogException(e); }
            finally { EditorUtility.ClearProgressBar(); }
            census = AudienceSeatPopulator.Census();
            GUIUtility.ExitGUI();
        }

        static bool ConfirmPopulate() => EditorUtility.DisplayDialog("Populate Seats",
            "RealSeats 의 3D 관중을 전부 새로 배치합니다 (Undo 불가, 씬을 저장하지 않으면 되돌릴 수 있음).\n같은 Seed 면 같은 배치가 나옵니다.", "배치", "취소");

        void Report(string msg) => ShowNotification(new GUIContent(msg));

        void DrawCensus()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField("현재 씬 (RealSeats)", EditorStyles.boldLabel);
                if (GUILayout.Button("Refresh", GUILayout.Width(70))) census = AudienceSeatPopulator.Census();
            }
            if (census == null || census.Count == 0) { EditorGUILayout.LabelField("RealSeats 없음"); return; }
            int total = 0;
            foreach (var kv in census) { EditorGUILayout.LabelField("  " + kv.Key, kv.Value.ToString()); total += kv.Value; }
            EditorGUILayout.LabelField("  합계", total.ToString());
        }
    }
}
