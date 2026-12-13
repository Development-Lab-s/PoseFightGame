using System.Linq;
using Mori.PoseDetection;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace _00_WorkFolder.SUH.TutorialUI.Scripts.Editor
{
    // PoseDetectionRunner starts capture in Start and assumes Start ran in OnDestroy.
    // Leave the menu runner asleep from the outset. Never edit the source menu scene.
    [InitializeOnLoad]
    internal sealed class TutorialFirstVisit : IProcessSceneWithReport
    {
        private const string Previous = "SUH.Tutorial.PreviousPlayScene";

        static TutorialFirstVisit() => EditorApplication.playModeStateChanged += RoutePlay;

        private static void RoutePlay(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingEditMode)
            {
                if (PlayerPrefs.GetInt(TutorialEntry.Completed) == 1) return;
                var original = EditorSceneManager.playModeStartScene;
                string path = original ? AssetDatabase.GetAssetPath(original) : SceneManager.GetActiveScene().path;
                if (path != TutorialEntry.Menu) return;
                SessionState.SetString(Previous, original ? path : "");
                EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(TutorialEntry.ScenePath);
            }
            else if (state == PlayModeStateChange.EnteredPlayMode || state == PlayModeStateChange.EnteredEditMode)
            {
                string path = SessionState.GetString(Previous, "-");
                if (path == "-") return;
                SessionState.EraseString(Previous);
                EditorSceneManager.playModeStartScene = path.Length == 0 ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
            }
        }

        public int callbackOrder => 0;

        public void OnProcessScene(Scene scene, BuildReport report)
        {
            if (!BuildPipeline.isBuildingPlayer || scene.path != TutorialEntry.Menu) return;
            var runner = scene.GetRootGameObjects().Single(root => root.GetComponent<PoseDetectionRunner>());
            runner.SetActive(false);
        }
    }
}
