using System.IO;
using _00_WorkFolder.PAP._01.Scripts;
using MoreMountains.Feedbacks;
using MoreMountains.Tools;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace PoseFightGame.Feedbacks.Editor
{
    public static class AttackWarningBuilder
    {
        public const string PrefabPath = "Assets/AttackWarning/Prefabs/AttackWarning.prefab";
        public const string BattleScenePath = "Assets/00_WorkFolder/PAP/00.Scenes/BattleScene.unity";

        [MenuItem("Pose Fight/Attack Warning/Create Prefab")]
        public static void CreatePrefab()
        {
            Directory.CreateDirectory("Assets/AttackWarning/Prefabs");
            Directory.CreateDirectory("Assets/AttackWarning/Materials");
            const string materialPath = "Assets/AttackWarning/Materials/SoftDanger.mat";
            Shader shader = Shader.Find("PoseFight/UI/SoftDanger");
            if (shader == null) throw new System.InvalidOperationException("SoftDanger shader has not been imported.");
            Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, materialPath);
            }
            material.shader = shader;
            material.SetColor("_Color", new Color(1f, 0.73f, 0.18f, 1f));
            material.SetFloat("_Blur", 0.012f);
            EditorUtility.SetDirty(material);
            var root = new GameObject("AttackWarning", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(AttackWarning));
            Canvas canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 200;
            CanvasScaler scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            RectTransform visual = Rect("Visual", root.transform, Vector2.zero, Vector2.zero);
            Stretch(visual);
            CanvasGroup group = visual.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;

            RectTransform icon = Rect("Danger icon", visual, new Vector2(224, 224), new Vector2(0, 105));
            Image image = icon.gameObject.AddComponent<Image>();
            image.material = material;
            image.raycastTarget = false;

            var feedbackObject = new GameObject("WarningFeedback (MMF_Player)", typeof(MMF_Player));
            feedbackObject.transform.SetParent(root.transform, false);
            MMF_Player player = feedbackObject.GetComponent<MMF_Player>();
            player.InitializationMode = MMFeedbacks.InitializationModes.Script;
            player.AutoPlayOnEnable = false;
            player.AutoPlayOnStart = false;
            player.CanPlayWhileAlreadyPlaying = false;
            player.PlayerTimescaleMode = TimescaleModes.Scaled;
            player.ForceTimescaleMode = true;
            player.ForcedTimescaleMode = TimescaleModes.Scaled;
            player.StopFeedbacksOnDisable = true;
            player.Events = new MMFeedbacksEvents { OnComplete = new UnityEvent(), OnStop = new UnityEvent() };

            Alpha(player, "Soft fade", group, Curve(0, 0, 0.12f, 1, 0.72f, 1, 1, 0));
            Scale(player, "Gentle pulse", icon, Curve(0, 0.92f, 0.18f, 1, 0.6f, 1.035f, 1, 1), true);

            AttackWarning warning = root.GetComponent<AttackWarning>();
            var serialized = new SerializedObject(warning);
            serialized.FindProperty("warningFeedback").objectReferenceValue = player;
            serialized.FindProperty("visual").objectReferenceValue = group;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            UnityEventTools.AddPersistentListener(player.Events.OnComplete, warning.CompleteWarning);
            UnityEventTools.AddPersistentListener(player.Events.OnStop, warning.HandleFeedbackStopped);
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            Debug.Log("Attack warning prefab created: " + PrefabPath);
        }

        // Batch entry point. Existing scene objects and existing MMF punch feedback are preserved.
        [MenuItem("Pose Fight/Attack Warning/Install In Battle Scene")]
        public static void BuildAndInstall()
        {
            CreatePrefab();
            // Preserve current scene edits when BattleScene is already open.
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (scene.path != BattleScenePath)
                scene = EditorSceneManager.OpenScene(BattleScenePath, OpenSceneMode.Single);
            var warning = Object.FindFirstObjectByType<AttackWarning>();
            if (warning == null)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
                warning = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, scene)).GetComponent<AttackWarning>();
            }
            var triggers = Object.FindObjectsByType<TestDamageLogic>(FindObjectsSortMode.None);
            foreach (var trigger in triggers)
            {
                var serialized = new SerializedObject(trigger);
                serialized.FindProperty("attackWarning").objectReferenceValue = warning;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("ATTACK_WARNING_INSTALL_OK: BattleScene connected; triggers=" + triggers.Length);
        }

        private static AnimationCurve Curve(params float[] values)
        {
            var keys = new Keyframe[values.Length / 2];
            for (int i = 0; i < keys.Length; i++) keys[i] = new Keyframe(values[i * 2], values[i * 2 + 1]);
            var curve = new AnimationCurve(keys);
            for (int i = 0; i < keys.Length; i++)
            {
                AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.Linear);
                AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.Linear);
            }
            return curve;
        }

        private static void Alpha(MMF_Player player, string label, CanvasGroup target, AnimationCurve curve)
        {
            player.AddFeedback(new MMF_CanvasGroup { Label = label, TargetCanvasGroup = target,
                Duration = 1f, AlphaCurve = new MMTweenType(curve), RemapZero = 0, RemapOne = 1 });
        }

        private static void Scale(MMF_Player player, string label, Transform target, AnimationCurve curve, bool uniform)
        {
            player.AddFeedback(new MMF_Scale { Label = label, AnimateScaleTarget = target,
                AnimateScaleDuration = 1f, UniformScaling = uniform, AnimateX = true, AnimateY = uniform,
                AnimateZ = false, RemapCurveZero = 0, RemapCurveOne = 1, AnimateScaleTweenX = new MMTweenType(curve) });
        }

        private static RectTransform Rect(string name, Transform parent, Vector2 size, Vector2 position)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            return rect;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

    }
}
