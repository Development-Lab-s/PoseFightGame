using _00_WorkFolder.PAP._01.Scripts.BattleScene;
using _00_WorkFolder.PAP._01.Scripts.MainMenuScene;
using _00_WorkFolder.SUH.ArenaShow.Scripts;
using MoreMountains.Feedbacks;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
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
    const float StartVolume = 0.9f;
    const float CalibratedVolume = 0.8f;
    const float CrowdVolume = 0.6f;
    const float CutsceneMusicVolume = 0.5f;
    const float CutsceneSfxVolume = 0.8f;
    const float BellVolume = 0.9f;
    const float ResultBgmVolume = 0.5f;
    const float PunchHitVolume = 0.8f;
    const float PunchClickVolume = 0.7f;

    // 컷씬 장면마다 소리: 장면 이름, 장면 시작부터 몇 초, 소리 파일
    static readonly (string shot, float time, string file)[] CutsceneCues =
    {
        ("Arena Open", 0f, "boom.wav"),
        ("Walkout Tunnel", 0f, "whoosh.wav"),
        ("Walkout Tunnel", 0.2f, "zap.wav"),          // 조명 번쩍
        ("Step Out", 0f, "boom.wav"),
        ("Step Out", 0.1f, "shutter.ogg"),           // 관중 카메라 플래시
        ("Step Out", 0.6f, "shutter.ogg"),
        ("Step Out", 1.2f, "shutter.ogg"),
        ("Crowd Reaction", 0f, "zap.wav"),
        ("Crowd Reaction", 0.3f, "shutter.ogg"),
        ("Crowd Reaction", 1f, "shutter.ogg"),
        ("Descend", 1f, "whoosh.wav"),               // "도전자 플레이어" 자막
        ("Approach", 4.6f, "clank.wav"),             // 케이지 문 열림
        ("Boss Gate", 0f, "whoosh.wav"),
        ("Boss Gate", 1f, "zap.wav"),
        ("Boss Gate", 1f, "boom.wav"),
        ("Boss Walkout", 0f, "boom.wav"),
        ("Boss Walkout", 0f, "zap.wav"),
        ("Boss Walkout", 0.3f, "shutter.ogg"),
        ("Boss Walkout", 1f, "whoosh.wav"),          // "챔피언 보스" 자막
        ("Boss Walkout", 1.5f, "shutter.ogg"),
        ("Lights Up", 0f, "lights_on.wav"),          // 경기장 조명 켜짐
        ("Boss Descend", 0.5f, "shutter.ogg"),
        ("Crowd Roar", 0f, "boom.wav"),
        ("Crowd Roar", 0.4f, "shutter.ogg"),
        ("Boss Enters Cage", 0f, "clank.wav"),
    };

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

        // 받은 파일이 아직 안 들어왔으면 다음 새로고침까지 기다림
        string[] needed =
        {
            "Menu/menu.ogg", "Menu/start_sparkle.wav", "Menu/calibrated.ogg", "UI/confirmation_001.ogg",
            "Cutscene/boxing_match_audience.wav", "Cutscene/boxing_ring_-_music.wav", "Cutscene/boxing_matchbell.wav",
            "Cutscene/boom.wav", "Cutscene/whoosh.wav", "Cutscene/zap.wav", "Cutscene/shutter.ogg", "Cutscene/clank.wav", "Cutscene/lights_on.wav",
            "Result/results_loop.wav",
        };
        foreach (string file in needed)
            if (Clip(file) == null) return;

        AudioClip click = Clip("UI/confirmation_001.ogg");
        AudioClip hit = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Feel/FeelDemos/Barbarians/Sounds/FeelBarbarianHit.wav");

        // 메인 메뉴: 배경음 + 시작 뾰로롱 + 보정 완료 띵 + 펀치 효과음
        EditScene(SceneDir + "MainMenu.unity", scene =>
        {
            AddSource(scene, null, "Menu BGM", Clip("Menu/menu.ogg"), MenuBgmVolume, true, true);
            AudioSource start = AddSource(scene, null, "Start Sound", Clip("Menu/start_sparkle.wav"), StartVolume, false, false);
            AudioSource calibrated = AddSource(scene, null, "Calibrated Sound", Clip("Menu/calibrated.ogg"), CalibratedVolume, false, false);
            SerializedObject menu = new SerializedObject(InScene<MainMenu>(scene));
            menu.FindProperty("startSound").objectReferenceValue = start;
            menu.FindProperty("calibratedSound").objectReferenceValue = calibrated;
            menu.ApplyModifiedPropertiesWithoutUndo();
            AddPunchSound(scene, hit, click);
        });

        // 선택 화면: 펀치 효과음만
        EditScene(SceneDir + "SelectScene.unity", scene => AddPunchSound(scene, hit, click));

        // 컷씬: 관중 소리 + 입장 음악 + 장면마다 효과음, 끝나면 종
        EditScene(CutscenePath, scene =>
        {
            AddSource(scene, null, "Crowd", Clip("Cutscene/boxing_match_audience.wav"), CrowdVolume, true, true);
            AddSource(scene, null, "Cutscene Music", Clip("Cutscene/boxing_ring_-_music.wav"), CutsceneMusicVolume, true, false);   // 컷씬 시작하면 한 번
            AudioSource bell = AddSource(scene, null, "Bell", Clip("Cutscene/boxing_matchbell.wav"), BellVolume, false, false);
            SerializedObject toBattle = new SerializedObject(InScene<CutsceneToBattle>(scene));
            toBattle.FindProperty("bell").objectReferenceValue = bell;
            toBattle.ApplyModifiedPropertiesWithoutUndo();

            AudioSource sfx = AddSource(scene, null, "Cutscene SFX", null, CutsceneSfxVolume, false, false);
            ArenaShowDirector director = InScene<ArenaShowDirector>(scene);
            foreach ((string shotName, float time, string file) in CutsceneCues)
            {
                ShowShot shot = director.Shots.Find(s => s.name == shotName);
                if (shot == null) continue;
                ShotEvent cue = new ShotEvent { time = time };
                UnityEventTools.AddObjectPersistentListener(cue.action, (UnityAction<AudioClip>)sfx.PlayOneShot, Clip("Cutscene/" + file));
                ArrayUtility.Add(ref shot.events, cue);
            }
            EditorUtility.SetDirty(director);
        });

        // 전투 씬: 결과창이 켜지면 배경음 (결과창 안에 둬서 같이 켜짐) + 펀치 효과음, 쓰지 않는 테스트 음악 반복 끄기
        EditScene(SceneDir + "BattleScene.unity", scene =>
        {
            AddSource(scene, Find(scene, "Result Canvas"), "Result BGM", Clip("Result/results_loop.wav"), ResultBgmVolume, true, true);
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
