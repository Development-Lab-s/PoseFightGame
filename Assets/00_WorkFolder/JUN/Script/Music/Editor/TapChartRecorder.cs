using System.Linq;
using _00_WorkFolder.JUN.Script.Music;
using Mori.PoseDetection;
using UnityEditor;
using UnityEditor.ShortcutManagement;
using UnityEditor.Timeline;
using UnityEngine;

// 임시 채보 도구 (이 파일만 지우면 끝).
// Hierarchy에서 MusicPlayer 선택 → Timeline 창에서 Space로 재생 → 숫자키를 누르면 재생 위치에 마커가 찍힌다.
// 왼손: 2 Left Slip  3 Left Hook  4 Left Uppercut  5 Duck
// 오른손: 6 Punch  7 Right Uppercut  8 Right Hook  9 Right Slip
// 잘못 찍으면 Ctrl+Z. 다 찍고 나면 마커 전체 선택 → 우클릭 Pattern > Snap to Nearest Half Beat.
public static class TapChartRecorder
{
    [Shortcut("Tap Chart/2 Left Slip", KeyCode.Alpha2)] private static void Tap2() => Tap(PoseAction.LeftSlip);
    [Shortcut("Tap Chart/3 Left Hook", KeyCode.Alpha3)] private static void Tap3() => Tap(PoseAction.LeftHook);
    [Shortcut("Tap Chart/4 Left Uppercut", KeyCode.Alpha4)] private static void Tap4() => Tap(PoseAction.LeftUppercut);
    [Shortcut("Tap Chart/5 Duck", KeyCode.Alpha5)] private static void Tap5() => Tap(PoseAction.Duck);
    [Shortcut("Tap Chart/6 Punch", KeyCode.Alpha6)] private static void Tap6() => Tap(PoseAction.LeftPunch | PoseAction.RightPunch);
    [Shortcut("Tap Chart/7 Right Uppercut", KeyCode.Alpha7)] private static void Tap7() => Tap(PoseAction.RightUppercut);
    [Shortcut("Tap Chart/8 Right Hook", KeyCode.Alpha8)] private static void Tap8() => Tap(PoseAction.RightHook);
    [Shortcut("Tap Chart/9 Right Slip", KeyCode.Alpha9)] private static void Tap9() => Tap(PoseAction.RightSlip);

    private static void Tap(PoseAction pose)
    {
        var director = TimelineEditor.inspectedDirector;
        var timeline = TimelineEditor.inspectedAsset;
        if (director == null || timeline == null)
        {
            Debug.LogWarning("[TapChart] Hierarchy에서 MusicPlayer를 선택해서 Timeline 창을 열어주세요.");
            return;
        }

        double time = director.time; // 키를 누른 순간의 재생 위치를 먼저 잡아둔다.
        var pattern = AssetDatabase.FindAssets("t:Pattern")
            .Select(guid => AssetDatabase.LoadAssetAtPath<Pattern>(AssetDatabase.GUIDToAssetPath(guid)))
            .FirstOrDefault(p => p != null && p.RequiredPoses == pose);
        if (pattern == null)
        {
            Debug.LogWarning($"[TapChart] {pose} Pattern 에셋이 없어요.");
            return;
        }

        if (timeline.markerTrack == null) timeline.CreateMarkerTrack();
        var track = timeline.markerTrack;
        Undo.RecordObject(track, "Tap Marker");
        var marker = track.CreateMarker<PatternMarker>(time);
        Undo.RegisterCreatedObjectUndo(marker, "Tap Marker");

        var serialized = new SerializedObject(marker);
        serialized.FindProperty("_pattern").objectReferenceValue = pattern;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        EditorUtility.SetDirty(timeline);
        TimelineEditor.Refresh(RefreshReason.ContentsModified);
        Debug.Log($"[TapChart] {time:F3}s {pattern.name}");
    }
}
