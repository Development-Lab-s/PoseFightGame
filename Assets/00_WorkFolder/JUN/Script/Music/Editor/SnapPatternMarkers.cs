using System;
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

        return GetMusicData() != null ? ActionValidity.Valid : ActionValidity.Invalid;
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
            double beat = musicData.SongTimeToBeat(marker.time);
            double nearestHalfBeat = Math.Round(beat * 2.0, MidpointRounding.AwayFromZero) / 2.0;
            double snappedTime = musicData.BeatToSongTime(nearestHalfBeat);

            // Timeline times begin at zero. Advance to the first available grid point.
            if (snappedTime < 0.0)
                snappedTime = musicData.BeatToSongTime(nearestHalfBeat + 0.5);

            marker.time = snappedTime;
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

        TimelineAsset timeline = data.Timeline;
        bool matchesOpenTimeline = timeline != null && timeline == TimelineEditor.inspectedAsset;
        return matchesOpenTimeline && data.BPM > 0.0 ? data : null;
    }
}
