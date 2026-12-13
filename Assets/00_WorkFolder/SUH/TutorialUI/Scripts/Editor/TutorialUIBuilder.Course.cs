using System.IO;
using System.Linq;
using Mori.PoseDetection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace _00_WorkFolder.SUH.TutorialUI.Scripts.Editor
{
    public static partial class TutorialUIBuilder
    {
        private const string Suh = "Assets/00_WorkFolder/SUH/";
        private const string Tutorial = Suh + "_Scenes/TutorialScene.unity";
        private const string Session = Root + "/Prefabs/TutorialSession.prefab";
        private const string GymFolder = Root + "/Resources/SUH";

        [MenuItem("PoseFight/Tutorial UI/Export First Visit")]
        public static void ExportGym()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            Directory.CreateDirectory(GymFolder);
            AssetDatabase.Refresh();
            Scene scene = EditorSceneManager.OpenPreviewScene(Tutorial);
            try
            {
                var roots = scene.GetRootGameObjects();
                if (!roots.Any(r => r.GetComponent<TutorialSession>()))
                    throw new System.InvalidOperationException("Missing TutorialSession in TutorialScene");
                var gym = new GameObject("TutorialGym");
                SceneManager.MoveGameObjectToScene(gym, scene);
                foreach (var obj in roots) obj.transform.SetParent(gym.transform, false);
                PrefabUtility.SaveAsPrefabAsset(gym, GymFolder + "/TutorialGym.prefab");
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [MenuItem("PoseFight/Tutorial UI/Build Coach Session")]
        public static void BuildSession()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            _korean = Load<TMP_FontAsset>(KoreanPath);
            Scene battle = EditorSceneManager.OpenPreviewScene("Assets/00_WorkFolder/PAP/00.Scenes/BattleScene.unity");
            try
            {
                var roots = battle.GetRootGameObjects();
                var runner = roots.SelectMany(r => r.GetComponentsInChildren<PoseDetectionRunner>(true)).Single();
                var preview = roots.SelectMany(r => r.GetComponentsInChildren<CameraPreviewView>(true)).Single();
                var panel = preview.transform.parent.gameObject;
                var root = new GameObject("TutorialSession");
                SceneManager.MoveGameObjectToScene(root, battle);
                var session = root.AddComponent<TutorialSession>();
                runner.gameObject.SetActive(false);
                runner.transform.SetParent(root.transform, false);
                panel.SetActive(false);
                var ui = Canvas();
                ui.name = "Coach Controls";
                SceneManager.MoveGameObjectToScene(ui, battle);
                ui.transform.SetParent(root.transform, false);
                ui.GetComponent<Canvas>().sortingOrder = 60;
                ui.GetComponent<CanvasScaler>().screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
                ui.AddComponent<GraphicRaycaster>();
                var monitor = Node("Monitor", ui.transform);
                Fill(monitor);
                var layer = monitor.gameObject.AddComponent<Canvas>();
                layer.overrideSorting = true;
                layer.sortingOrder = 20;
                panel.transform.SetParent(monitor, false);

                var bar = Plate("Prompt", ui.transform, Ink, true);
                Put(bar.rectTransform, Bottom, new Vector2(0, 144), new Vector2(1000, 76));
                var text = Korean("Message", bar.transform, "", 28, Color.white, TextAlignmentOptions.Center);
                Fill(text.rectTransform, 22, 0, 22, 0);
                var primary = ActionButton(ui.transform, "Continue", 212f, Yellow, Ink);
                var secondary = ActionButton(ui.transform, "Alternative", -212f, Ink, Color.white);
                var fade = Plate("Fade", ui.transform, Color.black, false);
                Fill(fade.rectTransform);
                var coach = new GameObject("Coach").AddComponent<TutorialCoach>();
                SceneManager.MoveGameObjectToScene(coach.gameObject, battle);
                coach.transform.SetParent(root.transform, false);
                AnimationClip Clip(string id) => Load<AnimationClip>(Root + "/Jin/Jin_" + id + ".anim");
                Wire(coach, ("_model", Load<GameObject>(Root + "/Jin/Jin_Trainer.fbx")),
                    ("_sit", Clip("Sit")), ("_rise", Clip("Rise")), ("_walk", Clip("Walk")), ("_idle", Clip("Idle")),
                    ("_jab", Clip("Jab")), ("_hook", Clip("Hook")), ("_uppercut", Clip("Uppercut")),
                    ("_cross", Clip("Cross")), ("_duck", Clip("Duck")),
                    ("_slipLeft", Clip("SlipLeft")), ("_slipRight", Clip("SlipRight")));
                Wire(session, ("_coach", coach), ("_runner", runner), ("_preview", panel), ("_fade", fade),
                    ("_status", text), ("_primary", primary), ("_secondary", secondary));
                PrefabUtility.SaveAsPrefabAsset(root, Session);
            }
            finally { EditorSceneManager.ClosePreviewScene(battle); }
        }

        private static Button ActionButton(Transform parent, string name, float x, Color fill, Color ink)
        {
            var plate = Plate(name, parent, fill, true);
            plate.raycastTarget = true;
            Put(plate.rectTransform, Bottom, new Vector2(x, 32), new Vector2(390, 88));
            var label = Korean("Text", plate.transform, name, 32f, ink, TextAlignmentOptions.Center);
            Fill(label.rectTransform);
            var button = plate.gameObject.AddComponent<Button>();
            button.targetGraphic = plate;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            return button;
        }
    }
}
