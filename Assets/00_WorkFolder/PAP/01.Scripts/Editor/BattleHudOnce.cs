using _00_WorkFolder.PAP._01.Scripts.BattleScene;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// One-shot: BattleScene HUD in the select screen's style (black White-Stage-Ribbon frames + Bangers white text).
//   top:    TIME (remaining) | music progress bar | ACCURACY
//   bottom: PLUS | SCORE (total) | MINUS   (replaces the health bar, which is removed)
// Adds BattleScore to "BattleSystem", BattleHUD to the new canvas, wires both. Saves BattleScene and deletes itself.
[InitializeOnLoad]
public static class BattleHudOnce
{
    private const string ScenePath = "Assets/00_WorkFolder/PAP/00.Scenes/BattleScene.unity";
    private const string Self = "Assets/00_WorkFolder/PAP/01.Scripts/Editor/BattleHudOnce.cs";
    private const string RibbonPath = "Assets/00_WorkFolder/PAP/StageSelect/Monochrome Pins/White-Stage-Ribbon.png";
    private const string FontPath = "Assets/00_WorkFolder/PAP/Fonts/Bangers-Regular SDF.asset";
    private const string CanvasName = "Battle HUD Canvas";

    private static readonly Color Frame = Color.black;
    private static readonly Color Label = new Color(1f, 1f, 1f, 0.7f);
    private static readonly Color Track = new Color(0.25f, 0.25f, 0.25f);
    private static readonly Color PlusColor = new Color(1f, 0.84f, 0.25f);
    private static readonly Color MinusColor = new Color(1f, 0.36f, 0.32f);

    private static Sprite _ribbon;
    private static TMP_FontAsset _font;

    static BattleHudOnce()
    {
        EditorApplication.delayCall += Run;
    }

    private static void OnPlayMode(PlayModeStateChange change)
    {
        if (change != PlayModeStateChange.EnteredEditMode) return;
        EditorApplication.playModeStateChanged -= OnPlayMode;
        EditorApplication.delayCall += Run;
    }

    private static void OnSaved(Scene saved)
    {
        if (saved.path != ScenePath) return;
        EditorSceneManager.sceneSaved -= OnSaved;
        EditorApplication.delayCall += Run;
    }

    private static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorApplication.playModeStateChanged -= OnPlayMode;
            EditorApplication.playModeStateChanged += OnPlayMode;
            return;
        }
        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        bool wasOpen = scene.isLoaded;
        if (wasOpen && scene.isDirty)
        {
            Debug.LogWarning("[ComicFX] BattleScene has unsaved changes - the HUD is added right after you save (Ctrl+S).");
            EditorSceneManager.sceneSaved -= OnSaved;
            EditorSceneManager.sceneSaved += OnSaved;
            return;
        }
        if (!wasOpen) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

        _ribbon = AssetDatabase.LoadAssetAtPath<Sprite>(RibbonPath);
        _font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        MusicPlayer music = null;
        GameObject battleSystem = null, sliderCanvas = null;
        foreach (var root in scene.GetRootGameObjects())
        {
            if (music == null) music = root.GetComponentInChildren<MusicPlayer>(true);
            if (root.name == "BattleSystem") battleSystem = root;
            if (root.name == "WinSliderCanvas") sliderCanvas = root;
            if (root.name == CanvasName) Object.DestroyImmediate(root);
        }
        if (_ribbon == null || _font == null || music == null || battleSystem == null)
        {
            Debug.LogError($"[ComicFX] Battle HUD: ribbon {_ribbon != null}, font {_font != null}, music {music != null}, BattleSystem {battleSystem != null}");
            if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
            return;
        }

        // 아래 체력바 제거 (HealthSystem 컴포넌트는 예전 적 공격 코드가 참조해서 캔버스는 남김)
        Transform slider = sliderCanvas != null ? sliderCanvas.transform.Find("Slider") : null;
        if (slider != null) Object.DestroyImmediate(slider.gameObject);

        var score = battleSystem.GetComponent<BattleScore>();
        if (score == null) score = battleSystem.AddComponent<BattleScore>();
        var scoreSettings = new SerializedObject(score);
        scoreSettings.FindProperty("music").objectReferenceValue = music;
        scoreSettings.ApplyModifiedPropertiesWithoutUndo();

        // 캔버스 (선택씬 HUD와 같은 기준 해상도)
        var canvasObject = new GameObject(CanvasName, typeof(RectTransform));
        SceneManager.MoveGameObjectToScene(canvasObject, scene);
        var canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 5;
        var scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1600f, 900f);
        scaler.matchWidthOrHeight = 0.8f;
        Transform root2 = canvasObject.transform;

        // 위
        var top = new Vector2(0.5f, 1f);
        RectTransform progress = FrameAt(root2, "Music Progress", top, new Vector2(0f, -24f), new Vector2(760f, 56f));
        var track = Box(progress, "Track", Track);
        track.anchorMin = Vector2.zero;
        track.anchorMax = Vector2.one;
        track.offsetMin = new Vector2(48f, 20f);
        track.offsetMax = new Vector2(-48f, -20f);
        var fill = Box(track, "Fill", Color.white);
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = new Vector2(0f, 1f);
        fill.offsetMin = Vector2.zero;
        fill.offsetMax = Vector2.zero;
        TMP_Text timer = LabeledFrame(root2, "Time", "TIME", top, new Vector2(-520f, -18f), new Vector2(220f, 80f), 48f, Color.white, "0:00");
        TMP_Text accuracy = LabeledFrame(root2, "Accuracy", "ACCURACY", top, new Vector2(520f, -18f), new Vector2(250f, 80f), 44f, Color.white, "100.0%");

        // 아래 (오른쪽 아래 웹캠 화면을 피해서 왼쪽으로)
        var bottom = new Vector2(0.5f, 0f);
        TMP_Text plus = LabeledFrame(root2, "Plus", "PLUS", bottom, new Vector2(-540f, 20f), new Vector2(300f, 96f), 52f, PlusColor, "+0");
        TMP_Text total = LabeledFrame(root2, "Score", "SCORE", bottom, new Vector2(-170f, 14f), new Vector2(380f, 120f), 68f, Color.white, "0");
        TMP_Text minus = LabeledFrame(root2, "Minus", "MINUS", bottom, new Vector2(200f, 20f), new Vector2(300f, 96f), 52f, MinusColor, "-0");

        var hud = canvasObject.AddComponent<BattleHUD>();
        var hudSettings = new SerializedObject(hud);
        hudSettings.FindProperty("music").objectReferenceValue = music;
        hudSettings.FindProperty("score").objectReferenceValue = score;
        hudSettings.FindProperty("timerText").objectReferenceValue = timer;
        hudSettings.FindProperty("progressFill").objectReferenceValue = fill;
        hudSettings.FindProperty("accuracyText").objectReferenceValue = accuracy;
        hudSettings.FindProperty("plusText").objectReferenceValue = plus;
        hudSettings.FindProperty("totalText").objectReferenceValue = total;
        hudSettings.FindProperty("minusText").objectReferenceValue = minus;
        hudSettings.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
        Debug.Log("[ComicFX] Battle HUD added (time / progress / accuracy, plus / score / minus), health bar " + (slider != null ? "removed" : "not found"));
        AssetDatabase.DeleteAsset(Self);
    }

    // 검은 리본 프레임 (선택씬 프레임과 같은 스프라이트·색)
    private static RectTransform FrameAt(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
        go.transform.SetParent(parent, false);
        var rect = (RectTransform)go.transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        var image = go.AddComponent<Image>();
        image.sprite = _ribbon;
        image.color = Frame;
        image.raycastTarget = false;
        return rect;
    }

    // 프레임 + 위쪽 작은 이름 + 아래 큰 값. 값 글자를 돌려준다.
    private static TMP_Text LabeledFrame(Transform parent, string name, string label, Vector2 anchor, Vector2 position, Vector2 size,
        float valueSize, Color valueColor, string value)
    {
        RectTransform frame = FrameAt(parent, name + " Frame", anchor, position, size);
        Text(frame, "Label", label, 20f, Label, new Vector2(0f, 0.62f), Vector2.one);
        return Text(frame, "Value", value, valueSize, valueColor, Vector2.zero, new Vector2(1f, 0.72f));
    }

    private static TMP_Text Text(Transform parent, string name, string value, float size, Color color, Vector2 anchorMin, Vector2 anchorMax)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
        go.transform.SetParent(parent, false);
        var rect = (RectTransform)go.transform;
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        var text = go.AddComponent<TextMeshProUGUI>();
        text.font = _font;
        text.fontSize = size;
        text.color = color;
        text.alignment = TextAlignmentOptions.Center;
        text.text = value;
        text.raycastTarget = false;
        return text;
    }

    private static RectTransform Box(Transform parent, string name, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
        go.transform.SetParent(parent, false);
        var image = go.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return (RectTransform)go.transform;
    }
}
