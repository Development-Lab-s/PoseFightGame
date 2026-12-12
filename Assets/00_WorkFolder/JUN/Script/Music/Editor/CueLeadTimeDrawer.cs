using System.Globalization;
using UnityEditor;
using UnityEditor.Timeline;
using UnityEngine;

namespace _00_WorkFolder.JUN.Script.Music
{
    // 노트 인스펙터의 큐 리드 칸: 박 단위로 입력(반박 단위로 맞춤, -1은 Pattern 기본값)하고, 실제로 큐가 뜨는 시간을 같이 보여준다.
    [CustomPropertyDrawer(typeof(CueLeadTimeAttribute))]
    internal sealed class CueLeadTimeDrawer : PropertyDrawer
    {
        private static readonly GUIContent StartTimeLabel = new(
            "Cue Appears", "When this cue appears, and how many beats before the note.");

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
            => 2f * EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            position.height = EditorGUIUtility.singleLineHeight;
            label = EditorGUI.BeginProperty(position, new GUIContent("Cue Lead (beats)", label.tooltip), property);
            EditorGUI.BeginChangeCheck();
            float beats = EditorGUI.FloatField(position, label, property.floatValue);
            if (EditorGUI.EndChangeCheck())
                property.floatValue = beats < 0f ? -1f : PoseCueTiming.RoundToHalfBeats(beats);
            EditorGUI.EndProperty();

            position.y += position.height + EditorGUIUtility.standardVerticalSpacing;
            var marker = (PatternMarker)property.serializedObject.targetObject;
            EditorGUI.LabelField(position, StartTimeLabel, new GUIContent(Describe(marker, property.serializedObject.isEditingMultipleObjects)));
        }

        private static string Describe(PatternMarker marker, bool multiple)
        {
            if (multiple || marker.Pattern == null) return "—";
            var player = GetPlayer(marker);
            double beatSeconds = player != null ? player.BeatSeconds : PoseCueTiming.FallbackBeatSeconds;
            double start = PoseCueTiming.GetMarkerStartTime(marker, player);
            double beats = (marker.time - start) / beatSeconds;
            string text = string.Format(CultureInfo.InvariantCulture, "{0:0.###}s  ({1:0.##} beats before)", start, beats);
            return player == null ? text + "  · no MusicPlayer, 100 BPM" : text;
        }

        private static MusicPlayer GetPlayer(PatternMarker marker)
        {
            var director = TimelineEditor.inspectedDirector;
            return director != null && marker.parent?.timelineAsset == TimelineEditor.inspectedAsset
                ? director.GetComponent<MusicPlayer>()
                : null;
        }
    }
}
