using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace _00_WorkFolder.PAP._01.Scripts.BattleScene.Editor
{
    // 한 번만 쓰는 도우미: 배틀신으로 가져온 경기장(ArenaEnvironment)과 옛 경기장에 잘못 덮어쓴 머티리얼을 원래대로 되돌리고,
    // 그때 새로 생긴 머티리얼 중 아무도 안 쓰는 것을 지운다. 끝나면 이 파일은 지워진다.
    [InitializeOnLoad]
    internal static class CleanArenaOverridesOnce
    {
        private const string BattlePath = "Assets/00_WorkFolder/PAP/00.Scenes/BattleScene.unity";
        private const string SelfPath = "Assets/00_WorkFolder/PAP/01.Scripts/BattleScene/Editor/CleanArenaOverridesOnce.cs";
        private const string Tag = "[CleanArenaOverridesOnce]";

        private static readonly string[] NewMaterials =
        {
            "Assets/00_WorkFolder/SUH/Toon/Materials/Audience_3_Combined_ToonChar.mat",
            "Assets/00_WorkFolder/SUH/Toon/Materials/Audience_4_Combined_ToonChar.mat",
            "Assets/00_WorkFolder/SUH/Toon/Materials/Audience_5_Combined_ToonChar.mat",
            "Assets/00_WorkFolder/SUH/Toon/Materials/Audience_6_Combined_ToonChar.mat",
            "Assets/00_WorkFolder/SUH/Toon/Materials/Audience_Combined_ToonChar.mat",
            "Assets/00_WorkFolder/SUH/Toon/Materials/Black fabric.001_Toon 8.mat",
            "Assets/00_WorkFolder/SUH/Toon/Materials/BoxingRing_topsign_0_Toon 1.mat",
            "Assets/00_WorkFolder/SUH/Toon/Materials/BoxingRing_topsign_0_Toon 2.mat",
            "Assets/00_WorkFolder/SUH/Toon/Materials/Concrete Wall_Toon 8.mat",
            "Assets/00_WorkFolder/SUH/Toon/Materials/Human.bob02_ToonChar.mat",
            "Assets/00_WorkFolder/SUH/Toon/Materials/Human.fedora01_ToonChar.mat",
            "Assets/00_WorkFolder/SUH/Toon/Materials/Human.long01_ToonChar.mat",
            "Assets/00_WorkFolder/SUH/Toon/Materials/Human.low-poly.002_ToonChar 1.mat",
            "Assets/00_WorkFolder/SUH/Toon/Materials/Human.low-poly.002_ToonChar 2.mat",
            "Assets/00_WorkFolder/SUH/Toon/Materials/Human.low-poly.002_ToonChar 3.mat",
            "Assets/00_WorkFolder/SUH/Toon/Materials/Human.low-poly.002_ToonChar 4.mat",
            "Assets/00_WorkFolder/SUH/Toon/Materials/Human.low-poly.002_ToonChar 5.mat",
            "Assets/00_WorkFolder/SUH/Toon/Materials/Human.low-poly.002_ToonChar.mat",
            "Assets/00_WorkFolder/SUH/Toon/Materials/Human.male_casualsuit01.001_ToonChar.mat",
            "Assets/00_WorkFolder/SUH/Toon/Materials/Human.male_casualsuit01_ToonChar.mat",
            "Assets/00_WorkFolder/SUH/Toon/Materials/Human.male_casualsuit03_ToonChar.mat",
            "Assets/00_WorkFolder/SUH/Toon/Materials/Human.male_casualsuit05_ToonChar.mat",
            "Assets/00_WorkFolder/SUH/Toon/Materials/Human.male_casualsuit06.001_ToonChar.mat",
            "Assets/00_WorkFolder/SUH/Toon/Materials/Human.male_elegantsuit01_ToonChar.mat",
            "Assets/00_WorkFolder/SUH/Toon/Materials/Human.ponytail01_ToonChar.mat",
            "Assets/00_WorkFolder/SUH/Toon/Materials/Human.shoes01_ToonChar 1.mat",
            "Assets/00_WorkFolder/SUH/Toon/Materials/Human.shoes01_ToonChar 2.mat",
            "Assets/00_WorkFolder/SUH/Toon/Materials/Human.shoes01_ToonChar 3.mat",
            "Assets/00_WorkFolder/SUH/Toon/Materials/Human.shoes01_ToonChar 4.mat",
            "Assets/00_WorkFolder/SUH/Toon/Materials/Human.shoes01_ToonChar 5.mat",
            "Assets/00_WorkFolder/SUH/Toon/Materials/Human.shoes01_ToonChar.mat",
            "Assets/00_WorkFolder/SUH/Toon/Materials/Human.short02_ToonChar.mat",
            "Assets/00_WorkFolder/SUH/Toon/Materials/Human.short03_ToonChar.mat",
            "Assets/00_WorkFolder/SUH/Toon/Materials/Human.teeth_shape04_ToonChar 1.mat",
            "Assets/00_WorkFolder/SUH/Toon/Materials/Human.teeth_shape04_ToonChar 2.mat",
            "Assets/00_WorkFolder/SUH/Toon/Materials/Human.teeth_shape04_ToonChar 3.mat",
            "Assets/00_WorkFolder/SUH/Toon/Materials/Human.teeth_shape04_ToonChar 4.mat",
            "Assets/00_WorkFolder/SUH/Toon/Materials/Human.teeth_shape04_ToonChar 5.mat",
            "Assets/00_WorkFolder/SUH/Toon/Materials/Human.teeth_shape04_ToonChar.mat",
            "Assets/00_WorkFolder/SUH/Toon/Materials/Juror_Combined_ToonChar.mat",
            "Assets/00_WorkFolder/SUH/Toon/Materials/Lit_ToonChar.mat",
        };

        static CleanArenaOverridesOnce()
        {
            EditorApplication.delayCall += Run;
        }

        private static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += Run;
                return;
            }

            try
            {
                Clean();
            }
            catch (Exception e)
            {
                Debug.LogError($"{Tag} failed: {e}");
            }
            finally
            {
                AssetDatabase.DeleteAsset(SelfPath);
            }
        }

        private static void Clean()
        {
            Scene battle = SceneManager.GetSceneByPath(BattlePath);
            bool wasOpen = battle.IsValid() && battle.isLoaded;
            if (!wasOpen) battle = EditorSceneManager.OpenScene(BattlePath, OpenSceneMode.Additive);

            int reverted = 0;
            foreach (GameObject root in battle.GetRootGameObjects())
            {
                if (root.name != "ArenaEnvironment" && root.name != "boxing-arena") continue;
                foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
                {
                    if (!PrefabUtility.IsPartOfPrefabInstance(r) || !PrefabUtility.HasPrefabInstanceAnyOverrides(PrefabUtility.GetOutermostPrefabInstanceRoot(r), false)) continue;
                    PrefabUtility.RevertObjectOverride(r, InteractionMode.AutomatedAction);
                    reverted++;
                }
            }

            EditorSceneManager.MarkSceneDirty(battle);
            EditorSceneManager.SaveScene(battle);

            // 아직 배틀신 어딘가에서 쓰는 머티리얼은 남긴다
            var used = new HashSet<string>();
            foreach (GameObject root in battle.GetRootGameObjects())
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
            foreach (Material m in r.sharedMaterials)
                if (m != null) used.Add(AssetDatabase.GetAssetPath(m));

            var deleted = new List<string>();
            var kept = new List<string>();
            foreach (string path in NewMaterials)
            {
                if (used.Contains(path)) { kept.Add(path); continue; }
                if (AssetDatabase.DeleteAsset(path)) deleted.Add(path);
            }

            Debug.Log($"{Tag} done. reverted renderers={reverted}, deleted materials={deleted.Count}, " +
                      $"kept (still used)=[{string.Join(", ", kept.Select(System.IO.Path.GetFileName))}]");

            if (!wasOpen) EditorSceneManager.CloseScene(battle, true);
        }
    }
}
