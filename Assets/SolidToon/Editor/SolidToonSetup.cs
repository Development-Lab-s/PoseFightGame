using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PoseFightGame.Rendering.Editor
{
    [InitializeOnLoad]
    public static class SolidToonSetup
    {
        public const string GraphPath = "Assets/SolidToon/Shaders/PersonaSolidToon.shadergraph";
        public const string MaterialPath = "Assets/SolidToon/Materials/PersonaSolidToon.mat";
        private const string CaptureKey = "PoseFight.SolidToon.Capture";
        private static string CaptureDirectory => Path.GetFullPath(Path.Combine(Application.dataPath, "../Logs/SolidToon"));
        private static int stage, frame;
        private static double started;
        private static SolidToonOverride preview;

        static SolidToonSetup() => EditorApplication.update += UpdatePreview;

        [MenuItem("Pose Fight/Solid Toon/Apply Two Tone To Character")]
        public static void ApplyToCharacter()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode before applying scene materials.");
            AssetDatabase.ImportAsset(GraphPath, ImportAssetOptions.ForceSynchronousImport);
            Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(GraphPath);
            if (shader == null || ShaderUtil.ShaderHasError(shader))
                throw new InvalidOperationException("The solid toon Shader Graph has compilation errors.");

            Directory.CreateDirectory("Assets/SolidToon/Materials");
            Material material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material == null)
            {
                material = new Material(shader) { name = "PersonaSolidToon" };
                material.SetColor("_LitColor", Color.white);
                material.SetColor("_ShadowColor", Color.black);
                material.SetFloat("_ShadowThreshold", .12f);
                AssetDatabase.CreateAsset(material, MaterialPath);
            }
            material.shader = shader;
            if (!material.HasProperty("_ShadowThreshold") || !material.HasProperty("_ShadowColor"))
                throw new InvalidOperationException("The expected graph properties were not generated.");

            GameObject enemy = GameObject.Find("Enemy");
            if (enemy == null) throw new InvalidOperationException("Open BattleScene with the Enemy character.");
            Transform model = enemy.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "CharacterBoxer");
            if (model == null) throw new InvalidOperationException("CharacterBoxer model was not found.");
            Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true)
                .Where(r => r is SkinnedMeshRenderer || r is MeshRenderer).ToArray();
            if (renderers.Length == 0) throw new InvalidOperationException("No character mesh renderers found.");
            Undo.RecordObjects(renderers, "Apply solid two tone");
            var control = model.GetComponent<SolidToonOverride>();
            if (control == null) control = Undo.AddComponent<SolidToonOverride>(model.gameObject);
            Undo.RecordObject(control, "Store original character materials");
            control.Configure(material, renderers);
            control.RestoreOriginalMaterials();
            var originalAssignments = renderers.Select(r => r.sharedMaterials).ToArray();
            control.ApplySolidToon();
            Require(renderers.All(r => r.sharedMaterials.All(m => m == material)), "A character material slot was missed.");
            control.RestoreOriginalMaterials();
            for (int i = 0; i < renderers.Length; i++)
                Require(renderers[i].sharedMaterials.SequenceEqual(originalAssignments[i]), "Original material restoration failed.");
            control.ApplySolidToon();
            foreach (Renderer renderer in renderers) EditorUtility.SetDirty(renderer);
            EditorUtility.SetDirty(control);
            EditorUtility.SetDirty(material);
            EditorSceneManager.MarkSceneDirty(model.gameObject.scene);
            EditorSceneManager.SaveScene(model.gameObject.scene);
            AssetDatabase.SaveAssets();
            Selection.activeGameObject = model.gameObject;
            Debug.Log($"SOLID_TOON_APPLIED: {renderers.Length} renderers; original materials retained; native Shader Graph compiled.");
        }

        [MenuItem("Pose Fight/Solid Toon/Apply And Capture Comparison")]
        public static void ApplyAndCapture()
        {
            ApplyToCharacter();
            stage = 0;
            started = 0;
            Directory.CreateDirectory(CaptureDirectory);
            SessionState.SetBool(CaptureKey, true);
            EditorApplication.isPlaying = true;
        }

        [MenuItem("Pose Fight/Solid Toon/Open Shader Graph")]
        public static void OpenGraph() => AssetDatabase.OpenAsset(AssetDatabase.LoadAssetAtPath<Shader>(GraphPath));

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }

        private static void Next(int next)
        {
            stage = next;
            frame = Time.frameCount;
        }

        private static void UpdatePreview()
        {
            if (!SessionState.GetBool(CaptureKey, false) || !EditorApplication.isPlaying || EditorApplication.isCompiling) return;
            try
            {
                if (started == 0) { started = EditorApplication.timeSinceStartup; Next(0); }
                Require(EditorApplication.timeSinceStartup - started < 25, "Comparison capture timed out.");
                switch (stage)
                {
                    case 0:
                        if (Time.frameCount - frame < 6) return;
                        preview = UnityEngine.Object.FindFirstObjectByType<SolidToonOverride>();
                        Require(preview != null, "Missing character shader override.");
                        Time.timeScale = 0;
                        preview.RestoreOriginalMaterials();
                        Next(1);
                        break;
                    case 1:
                        if (Time.frameCount - frame < 3) return;
                        ScreenCapture.CaptureScreenshot(CaptureDirectory + "/solid-toon-before.png");
                        Next(2);
                        break;
                    case 2:
                        if (Time.frameCount - frame < 3) return;
                        preview.ApplySolidToon();
                        Next(3);
                        break;
                    case 3:
                        if (Time.frameCount - frame < 3) return;
                        Require(!ShaderUtil.ShaderHasError(preview.SolidMaterial.shader), "Shader failed after rendering.");
                        ScreenCapture.CaptureScreenshot(CaptureDirectory + "/solid-toon-after.png");
                        Next(4);
                        break;
                    case 4:
                        if (Time.frameCount - frame < 3) return;
                        Finish(true, $"PASS: native URP Shader Graph compiled; {preview.RendererCount} character renderers use the two-tone material; original material restoration verified; matched-pose before/after rendered.");
                        break;
                }
            }
            catch (Exception exception) { Finish(false, exception.ToString()); }
        }

        private static void Finish(bool success, string message)
        {
            SessionState.SetBool(CaptureKey, false);
            Time.timeScale = 1;
            File.WriteAllText(CaptureDirectory + "/verification.txt", message);
            if (success) Debug.Log("SOLID_TOON_VERIFY_OK: " + message);
            else Debug.LogError("SOLID_TOON_VERIFY_FAILED: " + message);
            EditorApplication.isPlaying = false;
        }
    }
}
