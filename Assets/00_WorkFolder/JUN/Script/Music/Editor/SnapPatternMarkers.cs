using System.Collections.Generic;
using System.Linq;
using _00_WorkFolder.JUN.Script.Music;
using UnityEditor;
using UnityEditor.Timeline;
using UnityEditor.Timeline.Actions;
using UnityEngine.Timeline;

[MenuEntry("Pattern/Snap to Nearest Half Beat")]
public sealed class SnapPatternMarkers : MarkerAction
{
    public override ActionValidity Validate(IEnumerable<IMarker> markers)
    {
        if (!markers.OfType<PatternMarker>().Any())
            return ActionValidity.NotApplicable;

        if (GetMusicData() != null)
        {
            return ActionValidity.Valid;
        }

        return ActionValidity.Invalid;
    }

    public override bool Execute(IEnumerable<IMarker> markers)
    {
        MusicData musicData = GetMusicData();
        if (musicData == null)
            return false;

        PatternMarker[] selectedMarkers = markers.OfType<PatternMarker>().ToArray();
        Undo.RecordObjects(selectedMarkers, "Snap Pattern Markers");

        foreach (PatternMarker marker in selectedMarkers)
        {
            marker.time = musicData.SnapToHalfBeat(marker.time);
            EditorUtility.SetDirty(marker);
        }

        EditorUtility.SetDirty(musicData.Timeline);
        TimelineEditor.Refresh(RefreshReason.ContentsModified);
        return true;
    }

    private static MusicData GetMusicData()
    {
        var director = TimelineEditor.inspectedDirector;
        if (director == null || !director.TryGetComponent(out MusicPlayer player))
            return null;

        MusicData data = player.Data;
        if (data == null)
            return null;

        var timeline = TimelineEditor.inspectedAsset;
        return timeline != null && timeline == data.Timeline && data.BPM > 0.0 ? data : null;
    }
}
