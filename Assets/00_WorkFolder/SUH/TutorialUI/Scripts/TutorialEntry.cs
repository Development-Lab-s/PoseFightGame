using Mori.PoseDetection;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace _00_WorkFolder.SUH.TutorialUI.Scripts
{
    public static class TutorialEntry
    {
        public const string Completed = "SUH.CoachTutorial.v1";
        public const string Menu = "Assets/00_WorkFolder/PAP/00.Scenes/MainMenu.unity";
        public const string ScenePath = "Assets/00_WorkFolder/SUH/_Scenes/TutorialScene.unity";

        private static int _handledScene;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            SceneManager.sceneLoaded -= StartCourse;
            SceneManager.sceneLoaded += StartCourse;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void CheckFirstScene() => StartCourse(SceneManager.GetActiveScene(), LoadSceneMode.Single);

        private static void StartCourse(Scene scene, LoadSceneMode mode)
        {
            if (scene.buildIndex != SceneUtility.GetBuildIndexByScenePath(Menu) || mode != LoadSceneMode.Single) return;
            if (scene.handle == _handledScene) return;
            _handledScene = scene.handle;
            var roots = scene.GetRootGameObjects();
            if (PlayerPrefs.GetInt(Completed) == 1)
            {
                foreach (var root in roots)
                    if (root.TryGetComponent<PoseDetectionRunner>(out _)) root.SetActive(true);
                return;
            }

            foreach (GameObject root in roots) root.SetActive(false);
            Object.Instantiate(Resources.Load<GameObject>("SUH/TutorialGym"));
        }
    }
}
