using System.Collections.Generic;
using System.IO;
using _00_WorkFolder.PAP._01.Scripts.ComicFX;
using UnityEditor;
using UnityEngine;

// Temporary check (deleted after verification): on entering play mode, fires each comic effect and saves
// Game view screenshots at fixed frames (game time locked to 60 fps), then leaves play mode.
[InitializeOnLoad]
public static class ComicFxSnapshotOnce
{
    private const string OutDir = "C:/Users/youdl/AppData/Local/Temp/claude/52fe3266b3b1352a/143330bf-15fd-45fd-9cad-7e2d41582ca3/scratchpad/snaps";
    private static readonly int[] Shots = { 3, 8, 15, 24, 34, 45, 60 };

    private static readonly List<(int frame, System.Action act)> Steps = new List<(int, System.Action)>();
    private static int _base = -1;
    private static int _lastFrame = -1;

    static ComicFxSnapshotOnce()
    {
        EditorApplication.playModeStateChanged -= OnPlayMode;
        EditorApplication.playModeStateChanged += OnPlayMode;
    }

    private static void OnPlayMode(PlayModeStateChange change)
    {
        if (change == PlayModeStateChange.EnteredPlayMode) Begin();
    }

    private static void Begin()
    {
        EditorApplication.update -= Tick;
        _lastFrame = -1;
        Debug.Log("[ComicFX] snapshot run started");
        if (Directory.Exists(OutDir)) Directory.Delete(OutDir, true);
        Directory.CreateDirectory(OutDir);
        Time.captureFramerate = 60;
        Steps.Clear();
        int f = 300;
        string[] names = { "bad", "good", "perfect", "hit" };
        for (int g = 0; g < 4; g++)
        {
            int grade = g;
            Steps.Add((f, () =>
            {
                var fx = Object.FindFirstObjectByType<ComicImpactFX>();
                if (grade == 3) fx.PlayHit(3); else fx.PlayStrike(new[] { 1, 3, 7 }[grade]);
            }));
            foreach (int s in Shots)
            {
                string file = $"{OutDir}/{names[g]}_{s:000}.png";
                Steps.Add((f + s, () => ScreenCapture.CaptureScreenshot(file)));
            }
            f += 120;
        }
        Steps.Add((f + 20, () =>
        {
            Debug.Log("[ComicFX] snapshots done");
            Time.captureFramerate = 0;
            EditorApplication.isPlaying = false;
        }));
        _base = -1;
        EditorApplication.update += Tick;
    }

    private static void Tick()
    {
        if (!EditorApplication.isPlaying) { EditorApplication.update -= Tick; return; }
        if (_base < 0) _base = Time.frameCount;
        int now = Time.frameCount - _base;
        if (Steps.Count > 0 && Steps[0].frame <= now && Time.frameCount != _lastFrame)
        {
            var step = Steps[0];
            Steps.RemoveAt(0);
            _lastFrame = Time.frameCount;
            step.act();   // one step per frame so each screenshot gets its own frame
        }
        if (Steps.Count == 0) EditorApplication.update -= Tick;
    }
}
