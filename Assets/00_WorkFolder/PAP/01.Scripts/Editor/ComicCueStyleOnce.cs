using _00_WorkFolder.JUN.Script.Music;
using _00_WorkFolder.KJS._00.Scripts.Patterns;
using _00_WorkFolder.PAP._01.Scripts.BattleScene.Patterns;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// One-shot: 채보 큐를 게임 만화 스타일로.
//  - Punch Target / Punch Approach: PunchTimingRing → ComicCueRing (흰색 / 노란색, 검은 테두리)
//  - Pose Timing Arrow: PoseTimingArrow → ComicCueArrow
//  - Pose Timing Cue 글자: 검은 리본 프레임(Pose Cue Label) 안으로, Bangers 폰트
// PoseCueViews 다시 연결. 저장 후 자기 삭제.
[InitializeOnLoad]
public static class ComicCueStyleOnce
{
    private const string Self = "Assets/00_WorkFolder/PAP/01.Scripts/Editor/ComicCueStyleOnce.cs";
    private const string RibbonPath = "Assets/00_WorkFolder/PAP/StageSelect/Monochrome Pins/White-Stage-Ribbon.png";
    private const string FontPath = "Assets/00_WorkFolder/PAP/Fonts/Bangers-Regular SDF.asset";
    private static readonly string[] Scenes =
    {
        "Assets/00_WorkFolder/PAP/00.Scenes/BattleScene.unity",
        "Assets/00_WorkFolder/JUN/TimelinePatternDemo/Pose Pattern Demo.unity",
    };
    private static readonly Color Yellow = new Color(1f, 0.84f, 0.25f);

    static ComicCueStyleOnce()
    {
        EditorApplication.delayCall += Run;
    }

    private static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        foreach (var path in Scenes)
        {
            Scene open = SceneManager.GetSceneByPath(path);
            if (open.isLoaded && open.isDirty)
            {
                Debug.LogWarning($"[ComicFX] {open.name} has unsaved changes - save it, then reimport ComicCueStyleOnce.cs.");
                return;
            }
        }

        var results = new System.Collections.Generic.List<string>();
        foreach (var path in Scenes)
        {
            Scene scene = SceneManager.GetSceneByPath(path);
            bool wasOpen = scene.isLoaded;
            if (!wasOpen) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                Style(scene);
                results.Add(scene.name + " ok");
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                results.Add(scene.name + " failed");
            }
            if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
        }
        Debug.Log("[ComicFX] Comic cue style - " + string.Join(" / ", results));
        AssetDatabase.DeleteAsset(Self);
    }

    private static void Style(Scene scene)
    {
        Transform punch = Find(scene, "Punch Target");
        Transform approach = Find(scene, "Punch Approach");
        Transform arrowObject = Find(scene, "Pose Timing Arrow");
        Transform label = Find(scene, "Pose Timing Cue");

        Ring(punch.gameObject, Color.white);
        Ring(approach.gameObject, Yellow);

        var oldArrow = arrowObject.GetComponent<PoseTimingArrow>();
        if (oldArrow != null) Object.DestroyImmediate(oldArrow);
        var arrow = arrowObject.GetComponent<ComicCueArrow>();
        if (arrow == null) arrow = arrowObject.gameObject.AddComponent<ComicCueArrow>();
        arrow.raycastTarget = false;
        arrow.enabled = false;

        // 글자 뒤 검은 리본 프레임
        Transform canvas = label.parent.name == "Pose Cue Label" ? label.parent.parent : label.parent;
        Transform frameTransform = canvas.Find("Pose Cue Label");
        if (frameTransform == null)
        {
            var frameObject = new GameObject("Pose Cue Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            frameObject.layer = label.gameObject.layer;
            frameTransform = frameObject.transform;
            frameTransform.SetParent(canvas, false);
            frameTransform.SetSiblingIndex(label.GetSiblingIndex());
        }
        var frame = (RectTransform)frameTransform;
        frame.anchorMin = frame.anchorMax = new Vector2(0.5f, 0.5f);
        frame.pivot = new Vector2(0.5f, 0.5f);
        frame.sizeDelta = new Vector2(560f, 120f);
        frame.localRotation = Quaternion.Euler(0f, 0f, 3f);   // 만화처럼 살짝 기울임
        var image = frame.GetComponent<Image>();
        image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(RibbonPath);
        image.color = Color.black;
        image.raycastTarget = false;

        var text = label.GetComponent<TMP_Text>();
        var labelRect = (RectTransform)label;
        labelRect.SetParent(frame, false);
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = new Vector2(24f, 8f);
        labelRect.offsetMax = new Vector2(-24f, -8f);
        labelRect.localScale = Vector3.one;
        labelRect.localRotation = Quaternion.identity;
        text.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        text.fontSize = 76f;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        text.enabled = true;
        frame.gameObject.SetActive(false);

        var views = canvas.GetComponent<PoseCueViews>();
        var settings = new SerializedObject(views);
        settings.FindProperty("_arrow").objectReferenceValue = arrow;
        settings.FindProperty("_labelFrame").objectReferenceValue = frame;
        settings.FindProperty("_label").objectReferenceValue = text;
        settings.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void Ring(GameObject target, Color color)
    {
        var old = target.GetComponent<PunchTimingRing>();
        if (old != null) Object.DestroyImmediate(old);
        var ring = target.GetComponent<ComicCueRing>();
        if (ring == null) ring = target.AddComponent<ComicCueRing>();
        ring.color = color;
        ring.raycastTarget = false;
    }

    private static Transform Find(Scene scene, string name)
    {
        foreach (var root in scene.GetRootGameObjects())
            foreach (var child in root.GetComponentsInChildren<Transform>(true))
                if (child.name == name) return child;
        throw new System.Exception("not found: " + name);
    }
}
