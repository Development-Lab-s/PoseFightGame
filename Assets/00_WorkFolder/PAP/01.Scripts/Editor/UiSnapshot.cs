using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

// 작업용 임시 도구 (끝나면 지움): 플레이 안 하고 UI를 PNG로 찍는다
// 스크래치 폴더에 snap_request.txt (battle / result / select 줄)를 만들면 찍어서 snap_*.png 저장
[InitializeOnLoad]
static class UiSnapshot
{
    const string Dir = @"C:\Users\youdl\AppData\Local\Temp\claude\52fe3266b3b1352a\143330bf-15fd-45fd-9cad-7e2d41582ca3\scratchpad";
    const string BattlePath = "Assets/00_WorkFolder/PAP/00.Scenes/BattleScene.unity";
    const string SelectPath = "Assets/00_WorkFolder/PAP/00.Scenes/SelectScene.unity";
    const int Width = 1920, Height = 1080;

    static double _next;

    static UiSnapshot()
    {
        EditorApplication.update += Poll;
    }

    static void Poll()
    {
        if (EditorApplication.timeSinceStartup < _next) return;
        _next = EditorApplication.timeSinceStartup + 1.0;
        string request = Path.Combine(Dir, "snap_request.txt");
        if (!File.Exists(request) || EditorApplication.isPlayingOrWillChangePlaymode) return;
        string[] jobs = File.ReadAllLines(request);
        File.Delete(request);
        string report = "";
        foreach (string job in jobs)
        {
            try { Snap(job.Trim()); report += job + " ok\n"; }
            catch (Exception e) { report += job + " fail " + e + "\n"; }
        }
        File.WriteAllText(Path.Combine(Dir, "snap_done.txt"), report);
    }

    static void Snap(string job)
    {
        if (job == "select") { SnapSelect(); return; }
        if (job == "main") { SnapMain(); return; }
        Scene scene = EditorSceneManager.OpenPreviewScene(BattlePath);
        var restore = new List<Action>();
        try
        {
            List<Canvas> canvases;
            if (job == "result")
            {
                Transform result = Find(scene, "Result Canvas");
                SetActive(result.gameObject, true, restore);
                SetActive(result.Find("New Best").gameObject, true, restore);
                SetText(result, "Score Frame/Value", "128,450", restore);
                SetText(result, "Plus Frame/Value", "+142,300", restore);
                SetText(result, "Minus Frame/Value", "-13,850", restore);
                SetText(result, "Accuracy Frame/Value", "94.6%", restore);
                SetText(result, "Rank Frame/Grade", "S", restore);
                canvases = new List<Canvas> { result.GetComponent<Canvas>() };
            }
            else
            {
                Transform hud = Find(scene, "Battle HUD Canvas");
                SetText(hud, "Time Frame/Value", "01:24", restore);
                SetText(hud, "Score Frame/Value", "<color=#6E6E6E>0</color>41 781", restore);
                SetText(hud, "Plus Frame/Value", "+48,200", restore);
                SetText(hud, "Minus Frame/Value", "-6,419", restore);
                SetText(hud, "Accuracy Frame/Value", "96.4%", restore);
                Transform cues = Find(scene, "Pose Pattern Canvas");
                Transform label = cues.Find("Pose Cue Label");
                SetActive(label.gameObject, true, restore);
                SetText(cues, "Pose Cue Label/Pose Timing Cue", "HOOK LEFT", restore);
                ((RectTransform)label).anchoredPosition = new Vector2(0f, 250f);
                Transform target = cues.Find("Punch Target");
                SetActive(target.gameObject, true, restore);
                ((RectTransform)target).anchoredPosition = new Vector2(-300f, 0f);
                target.localScale = Vector3.one * 2f;
                Transform stampRoot = Find(scene, "Judgement Stamp");
                CanvasGroup group = stampRoot.GetComponent<CanvasGroup>();
                if (group != null) group.alpha = 1f;
                stampRoot.localScale = Vector3.one;
                SetText(stampRoot, "Label", "PERFECT!", restore);
                Transform stamp = Find(scene, "Comic Impact Canvas");
                canvases = new List<Canvas> { hud.GetComponent<Canvas>(), cues.GetComponent<Canvas>(), stamp.GetComponent<Canvas>() };
            }
            Render(scene, canvases, job);
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }

    static void SnapMain()
    {
        Scene scene = EditorSceneManager.OpenPreviewScene("Assets/00_WorkFolder/PAP/00.Scenes/MainMenu.unity");
        try
        {
            Transform canvas = Find(scene, "Main Menu Canvas");
            var none = new List<Action>();
            ((RectTransform)canvas.Find("Play Bar/Hold Track/Hold Bar")).anchorMax = new Vector2(0.6f, 1f);
            // 웹캠 대신 스크래치 폴더 사진 (가드 자세 복서)
            var fake = new Texture2D(2, 2);
            fake.LoadImage(File.ReadAllBytes(Path.Combine(Dir, "idle.png")));
            canvas.Find("Art/Camera").GetComponent<UnityEngine.UI.RawImage>().texture = fake;
            Render(scene, new List<Canvas> { canvas.GetComponent<Canvas>() }, "main");
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }

    static void SnapSelect()
    {
        Scene scene = EditorSceneManager.OpenPreviewScene(SelectPath);
        try
        {
            Transform hud = Find(scene, "Stage Map HUD");
            var none = new List<Action>();
            TrySetText(hud, "TitleName/Text (TMP)", "NEON ARENA", none);
            TrySetText(hud, "Score Box/Value", "116.130", none);
            TrySetText(hud, "Stage Number/Text", "1-2", none);
            TrySetText(hud, "Total Box/Value", "1.601.977", none);
            TrySetText(hud, "Score Box/Image.5/Grade", "S", none);
            TrySetText(hud, "Image.4/Text (TMP).2/Value", "98.2%", none);
            Render(scene, new List<Canvas> { hud.GetComponent<Canvas>() }, "select");
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }

    static void Render(Scene scene, List<Canvas> canvases, string name)
    {
        Camera main = null;
        foreach (GameObject root in scene.GetRootGameObjects())
            foreach (Camera c in root.GetComponentsInChildren<Camera>())
                if (main == null || c.CompareTag("MainCamera")) main = c;
        main.scene = scene;
        Transform gloves = main.transform.Find("First Person Gloves");   // 화면 가까이 있어서 사진을 가림
        if (gloves != null) gloves.gameObject.SetActive(false);

        // 1) 배경만
        var background = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
        main.targetTexture = background;
        main.Render();

        // 2) UI만 (투명 배경, 후처리 끔)
        var ui = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
        main.GetUniversalAdditionalCameraData().renderPostProcessing = false;
        main.clearFlags = CameraClearFlags.SolidColor;
        main.backgroundColor = new Color(0f, 0f, 0f, 0f);
        main.cullingMask = 0;
        for (int i = 0; i < canvases.Count; i++)
        {
            Canvas canvas = canvases[i];
            main.cullingMask |= 1 << canvas.gameObject.layer;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = main;
            canvas.planeDistance = main.nearClipPlane + 1f + (canvases.Count - i) * 0.1f;
        }
        main.targetTexture = ui;
        Canvas.ForceUpdateCanvases();
        foreach (Canvas canvas in canvases)
            foreach (TMP_Text text in canvas.GetComponentsInChildren<TMP_Text>())
                text.ForceMeshUpdate(true, true);
        Canvas.ForceUpdateCanvases();
        main.Render();
        main.targetTexture = null;

        Color[] back = Read(background);
        Color[] front = Read(ui);
        for (int i = 0; i < back.Length; i++)
        {
            float a = Mathf.Clamp01(front[i].a);
            back[i] = Color.Lerp(back[i], new Color(front[i].r, front[i].g, front[i].b), a);
        }
        var image = new Texture2D(Width, Height, TextureFormat.RGB24, false);
        image.SetPixels(back);
        image.Apply();
        File.WriteAllBytes(Path.Combine(Dir, "snap_" + name + ".png"), image.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(image);
        background.Release();
        ui.Release();
    }

    static Color[] Read(RenderTexture texture)
    {
        RenderTexture old = RenderTexture.active;
        RenderTexture.active = texture;
        var read = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
        read.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
        read.Apply();
        RenderTexture.active = old;
        Color[] pixels = read.GetPixels();
        UnityEngine.Object.DestroyImmediate(read);
        return pixels;
    }

    static void SetActive(GameObject go, bool active, List<Action> restore)
    {
        bool was = go.activeSelf;
        go.SetActive(active);
        restore.Add(() => go.SetActive(was));
    }

    static void SetText(Transform parent, string path, string value, List<Action> restore)
    {
        Transform t = parent.Find(path);
        if (t == null) throw new Exception(path + " 없음");
        TMP_Text text = t.GetComponent<TMP_Text>();
        string was = text.text;
        text.text = value;
        restore.Add(() => text.text = was);
    }

    static void TrySetText(Transform parent, string path, string value, List<Action> restore)
    {
        if (parent.Find(path) != null) SetText(parent, path, value, restore);
    }

    static Transform Find(Scene scene, string name)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            Transform found = Find(root.transform, name);
            if (found != null) return found;
        }
        throw new Exception(scene.name + ": " + name + " 없음");
    }

    static Transform Find(Transform parent, string name)
    {
        if (parent.name == name) return parent;
        foreach (Transform child in parent)
        {
            Transform found = Find(child, name);
            if (found != null) return found;
        }
        return null;
    }
}
