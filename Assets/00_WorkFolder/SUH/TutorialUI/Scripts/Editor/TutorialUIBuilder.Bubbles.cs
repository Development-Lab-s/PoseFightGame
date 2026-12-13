using System.IO;
using System.Linq;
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
        private const string BubbleRoot = "Speech Bubbles";
        private const float BubbleScale = .005f;

        [MenuItem("PoseFight/Tutorial UI/Build Speech Bubbles")]
        public static void BuildBubbles()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;

            _black = Load<TMP_FontAsset>(PapFonts + "Lato-BlackItalic SDF.asset");
            _korean = KoreanFont();
            Directory.CreateDirectory(Root + "/Prefabs");

            GameObject talk = SaveBubble("SpeechBubble_Talk", BubbleStyle.Talk, Color.white, Ink, Ink, 58f, "COACH");
            GameObject shout = SaveBubble("SpeechBubble_Shout", BubbleStyle.Shout, Yellow, Ink, Ink, 76f, null);
            GameObject hint = SaveBubble("SpeechBubble_Hint", BubbleStyle.Talk, Ink, Yellow, Color.white, 50f, "TIP");
            AssetDatabase.SaveAssets();
            PlaceBubbles(talk, shout, hint);
        }

        private static GameObject SaveBubble(string name, BubbleStyle style, Color fill, Color rim, Color text,
            float size, string speaker)
        {
            GameObject root = new(name);
            GameObject screen = new("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            screen.layer = LayerMask.NameToLayer("UI");
            screen.transform.SetParent(root.transform, false);
            Canvas canvas = screen.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            CanvasScaler scaler = screen.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = .5f;
            scaler.dynamicPixelsPerUnit = 2f;
            RectTransform screenRect = (RectTransform)screen.transform;
            screenRect.sizeDelta = Vector2.zero;
            screenRect.localScale = Vector3.one * BubbleScale;

            RectTransform body = Node("Body", screen.transform);
            VerticalLayoutGroup layout = body.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = style == BubbleStyle.Talk
                ? new RectOffset(58, 58, 40, 36)
                : new RectOffset(96, 96, 70, 66);
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            Hug(body);

            SpeechBubbleShape shape = Node("Shape", body).gameObject.AddComponent<SpeechBubbleShape>();
            shape.color = fill;
            shape.raycastTarget = false;
            Fill(shape.rectTransform);
            Ignore(shape.gameObject);
            SerializedObject serialized = new(shape);
            serialized.FindProperty("_style").intValue = (int)style;
            serialized.FindProperty("_rim").colorValue = rim;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Put(body, Middle, -shape.Tail, Vector2.zero);
            body.pivot = Bottom;

            TMP_Text line = Korean("Text", body, "대사", size, text, TextAlignmentOptions.Center);
            line.textWrappingMode = TextWrappingModes.NoWrap;

            if (speaker != null) Tag(body, speaker);

            SpeechBubble bubble = root.AddComponent<SpeechBubble>();
            Wire(bubble, ("_canvas", canvas), ("_body", body), ("_line", line));

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{Root}/Prefabs/{name}.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static void Tag(RectTransform body, string speaker)
        {
            Image tag = Plate("Speaker", body, Yellow, true);
            Ignore(tag.gameObject);
            HorizontalLayoutGroup layout = tag.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(34, 34, 6, 8);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            Hug(tag.rectTransform);
            Anchor(tag.rectTransform, TopLeft, TopLeft, new Vector2(0f, .5f), new Vector2(26f, 4f), Vector2.zero);
            Label("Label", tag.transform, speaker, _black, 36f, Ink);
        }

        private static void Hug(RectTransform rect)
        {
            ContentSizeFitter fitter = rect.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }

        private static void Ignore(GameObject go) => go.AddComponent<LayoutElement>().ignoreLayout = true;

        private static void PlaceBubbles(GameObject talk, GameObject shout, GameObject hint)
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.name != SceneName) return;
            if (scene.GetRootGameObjects().Any(root => root.name == BubbleRoot)) return;

            Transform parent = new GameObject(BubbleRoot).transform;
            Quaternion facing = Camera.main.transform.rotation;
            Spawn(talk, parent, "Coach Bubble", new Vector3(0f, 1.55f, -1.12f), facing, .65f, "왔구나, 신입!\n링 위로 올라와라.",
                "COACH");
            Spawn(shout, parent, "Shout Bubble", new Vector3(1.9f, 1.35f, .9f), facing, .6f, "가드 올려!", null);
            Spawn(hint, parent, "Sandbag Bubble", new Vector3(.2f, 1.7f, 4.0f), facing, .6f, "여기서 잽을\n연습해 보자.",
                "SAND BAG");
            EditorSceneManager.MarkSceneDirty(scene);
        }

        private static void Spawn(GameObject prefab, Transform parent, string name, Vector3 position,
            Quaternion facing, float size, string line, string speaker)
        {
            GameObject bubble = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            bubble.name = name;
            bubble.transform.SetPositionAndRotation(position, facing);
            SerializedObject serialized = new(bubble.GetComponent<SpeechBubble>());
            serialized.FindProperty("_size").floatValue = size;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Write(bubble.transform.Find("Canvas/Body/Text"), line);
            if (speaker != null) Write(bubble.transform.Find("Canvas/Body/Speaker/Label"), speaker);
        }

        private static void Write(Transform target, string text)
        {
            TMP_Text label = target.GetComponent<TMP_Text>();
            label.text = text;
            PrefabUtility.RecordPrefabInstancePropertyModifications(label);
        }
    }
}
