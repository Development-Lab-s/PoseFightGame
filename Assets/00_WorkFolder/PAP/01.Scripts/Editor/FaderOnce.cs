using _00_WorkFolder.PAP._01.Scripts.SelectScene;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;

// 한 번만 실행: 한국어 폰트(Black Han Sans) TMP 폰트를 만들고 선택 화면 노래 이름 글자에 넣음. 끝나면 스스로 지워짐
// 폰트 파일이 아직 없으면 아무것도 안 하고 기다림
[InitializeOnLoad]
static class FaderOnce
{
    const string FontPath = "Assets/00_WorkFolder/PAP/Fonts/BlackHanSans-Regular.ttf";
    const string AssetPath = "Assets/00_WorkFolder/PAP/Fonts/BlackHanSans-Regular SDF.asset";
    const string ScenePath = "Assets/00_WorkFolder/PAP/00.Scenes/SelectScene.unity";

    static FaderOnce() { EditorApplication.delayCall += Run; }

    // 플레이 중이면 플레이가 끝난 뒤에 실행
    static void AfterPlay(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredEditMode) return;
        EditorApplication.playModeStateChanged -= AfterPlay;
        EditorApplication.delayCall += Run;
    }

    static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorApplication.playModeStateChanged += AfterPlay;
            return;
        }

        Font font = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
        if (font == null) return;

        // 한글은 글자가 많아서 필요한 글자만 그때그때 그리는 Dynamic 폰트로
        TMP_FontAsset asset = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic);
        AssetDatabase.CreateAsset(asset, AssetPath);
        asset.atlasTextures[0].name = "BlackHanSans-Regular Atlas";
        AssetDatabase.AddObjectToAsset(asset.atlasTextures[0], asset);
        asset.material.name = "BlackHanSans-Regular Material";
        AssetDatabase.AddObjectToAsset(asset.material, asset);
        AssetDatabase.SaveAssets();

        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        bool opened = !scene.isLoaded;
        if (opened) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

        SelectRecordView view = null;
        foreach (GameObject root in scene.GetRootGameObjects())
            if (view == null) view = root.GetComponentInChildren<SelectRecordView>(true);
        TMP_Text title = (TMP_Text)new SerializedObject(view).FindProperty("stageNameText").objectReferenceValue;
        Undo.RecordObject(title, "font");
        title.font = asset;
        EditorUtility.SetDirty(title);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        if (opened) EditorSceneManager.CloseScene(scene, true);

        Debug.Log("[ComicFX] Korean font done");
        AssetDatabase.DeleteAsset("Assets/00_WorkFolder/PAP/01.Scripts/Editor/FaderOnce.cs");
    }
}
