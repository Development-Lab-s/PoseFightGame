using _00_WorkFolder.PAP._01.Scripts.BattleScene;
using MoreMountains.Feedbacks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// 한 번만 실행: 메인 메뉴 · 컷씬 · 결과창 소리 넣기 + 메뉴 펀치 피드백에 효과음. 끝나면 스스로 지워짐
// 소리 파일이 아직 다 없으면 아무것도 안 하고 기다림
[InitializeOnLoad]
static class SoundOnce
{
    const string AudioDir = "Assets/00_WorkFolder/PAP/05.Audio/";
    const string SceneDir = "Assets/00_WorkFolder/PAP/00.Scenes/";
    const string CutscenePath = "Assets/00_WorkFolder/SUH/_Scenes/characterScene_toon.unity";

    const float MenuBgmVolume = 0.5f;
    const float CrowdVolume = 0.6f;
    const float CutsceneMusicVolume = 0.5f;
    const float BellVolume = 0.9f;
    const float ResultBgmVolume = 0.5f;
    const float PunchHitVolume = 0.8f;
    const float PunchClickVolume = 0.7f;

    static SoundOnce() { EditorApplication.delayCall += Run; }

    // 플레이 중이면 플레이가 끝난 뒤에 실행
    static void AfterPlay(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredEditMode) return;
        EditorApplication.playModeStateChanged -= AfterPlay;
        EditorApplication.delayCall += Run;
    }

    static AudioClip Clip(string file) => AssetDatabase.LoadAssetAtPath<AudioClip>(AudioDir + file);

    static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorApplication.playModeStateChanged += AfterPlay;
            return;
        }

        AudioClip menuBgm = Clip("Menu/menu.ogg");
        AudioClip crowd = Clip("Cutscene/boxing_match_audience.wav");
        AudioClip cutsceneMusic = Clip("Cutscene/boxing_ring_-_music.wav");
        AudioClip bell = Clip("Cutscene/boxing_matchbell.wav");
        AudioClip resultBgm = Clip("Result/results_loop.wav");
        AudioClip click = Clip("UI/confirmation_001.ogg");
        AudioClip hit = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Feel/FeelDemos/Barbarians/Sounds/FeelBarbarianHit.wav");
        if (menuBgm == null || crowd == null || cutsceneMusic == null || bell == null || resultBgm == null || click == null) return;

        // 메인 메뉴: 배경음 + 펀치 효과음
        EditScene(SceneDir + "MainMenu.unity", scene =>
        {
            AddSource(scene, null, "Menu BGM", menuBgm, MenuBgmVolume, true, true);
            AddPunchSound(scene, hit, click);
        });

        // 선택 화면: 펀치 효과음만
        EditScene(SceneDir + "SelectScene.unity", scene => AddPunchSound(scene, hit, click));

        // 컷씬: 관중 소리 + 입장 음악, 끝나면 종
        EditScene(CutscenePath, scene =>
        {
            AddSource(scene, null, "Crowd", crowd, CrowdVolume, true, true);
            AddSource(scene, null, "Cutscene Music", cutsceneMusic, CutsceneMusicVolume, true, false);   // 컷씬 시작하면 한 번
            AudioSource bellSource = AddSource(scene, null, "Bell", bell, BellVolume, false, false);
            CutsceneToBattle toBattle = InScene<CutsceneToBattle>(scene);
            SerializedObject data = new SerializedObject(toBattle);
            data.FindProperty("bell").objectReferenceValue = bellSource;
            data.ApplyModifiedPropertiesWithoutUndo();
        });

        // 전투 씬: 결과창이 켜지면 배경음 (결과창 안에 둬서 같이 켜짐) + 펀치 효과음, 쓰지 않는 테스트 음악 반복 끄기
        EditScene(SceneDir + "BattleScene.unity", scene =>
        {
            AddSource(scene, Find(scene, "Result Canvas"), "Result BGM", resultBgm, ResultBgmVolume, true, true);
            AddPunchSound(scene, hit, click);
            Transform test = Find(scene, "Battle Music (Test)");
            if (test != null && test.TryGetComponent(out AudioSource testSource)) testSource.loop = false;
        });

        Debug.Log("[ComicFX] Sounds done");
        AssetDatabase.DeleteAsset("Assets/00_WorkFolder/PAP/01.Scripts/Editor/SoundOnce.cs");
    }

    static void EditScene(string path, System.Action<Scene> edit)
    {
        Scene scene = SceneManager.GetSceneByPath(path);
        bool opened = !scene.isLoaded;
        if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        edit(scene);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        if (opened) EditorSceneManager.CloseScene(scene, true);
    }

    // 2D 소리 (어디서 들어도 같은 크기)
    static AudioSource AddSource(Scene scene, Transform parent, string name, AudioClip clip, float volume, bool playOnAwake, bool loop)
    {
        GameObject go = new GameObject(name);
        if (parent != null) go.transform.SetParent(parent, false);
        else SceneManager.MoveGameObjectToScene(go, scene);
        AudioSource source = go.AddComponent<AudioSource>();
        source.clip = clip;
        source.volume = volume;
        source.playOnAwake = playOnAwake;
        source.loop = loop;
        source.spatialBlend = 0f;
        return source;
    }

    // 메뉴 펀치 피드백(MMF_Player)에 "퍽" + "띵" 효과음 추가
    static void AddPunchSound(Scene scene, AudioClip hit, AudioClip click)
    {
        MMF_Player player = Find(scene, "Punch Feedback").GetComponent<MMF_Player>();
        AddSound(player, "Punch: hit sound", hit, PunchHitVolume);
        AddSound(player, "Punch: click sound", click, PunchClickVolume);
        EditorUtility.SetDirty(player);
    }

    static void AddSound(MMF_Player player, string label, AudioClip clip, float volume)
    {
        if (clip == null) return;
        MMF_Sound sound = (MMF_Sound)player.AddFeedback(typeof(MMF_Sound));
        sound.Label = label;
        sound.Sfx = clip;
        sound.PlayMethod = MMF_Sound.PlayMethods.OnDemand;
        sound.MinVolume = volume;
        sound.MaxVolume = volume;
    }

    static T InScene<T>(Scene scene) where T : Component
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            T found = root.GetComponentInChildren<T>(true);
            if (found != null) return found;
        }
        return null;
    }

    static Transform Find(Scene scene, string name)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
        return null;
    }
}
