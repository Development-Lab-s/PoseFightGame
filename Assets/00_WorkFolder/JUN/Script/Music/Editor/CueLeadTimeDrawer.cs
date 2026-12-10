using System;
using System.Globalization;
using UnityEditor;
using UnityEditor.Timeline;
using UnityEngine;

namespace _00_WorkFolder.JUN.Script.Music
{
    [CustomPropertyDrawer(typeof(CueLeadTimeAttribute))]
    internal sealed class CueLeadTimeDrawer : PropertyDrawer
    {
        private static readonly GUIContent StartTimeLabel = new(
            "UI Start Time (s)", "Earliest cue time on the timeline, before any overlap with other cues.");

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
            => 2f * EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            position.height = EditorGUIUtility.singleLineHeight;
            label = EditorGUI.BeginProperty(position, label, property);
            EditorGUI.BeginChangeCheck();
            float leadSeconds = EditorGUI.FloatField(position, label, property.floatValue);
            if (EditorGUI.EndChangeCheck())
                property.floatValue = Mathf.Max(-1f, leadSeconds);
            EditorGUI.EndProperty();

            position.y += position.height + EditorGUIUtility.standardVerticalSpacing;
            var marker = (PatternMarker)property.serializedObject.targetObject;
            string startTime = property.serializedObject.isEditingMultipleObjects || marker.Pattern == null
                ? "—"
                : GetStartTime(marker).ToString("0.###", CultureInfo.InvariantCulture);
            EditorGUI.LabelField(position, StartTimeLabel, new GUIContent(startTime));
        }

        private static double GetStartTime(PatternMarker marker)
        {
            var director = TimelineEditor.inspectedDirector;
            float leadSeconds = marker.MinimumCueLeadSeconds;
            if (director != null && marker.parent?.timelineAsset == TimelineEditor.inspectedAsset &&
                director.TryGetComponent<MusicPlayer>(out var player))
                leadSeconds = player.GetCueLeadSeconds(marker);

            return Math.Max(0.0, marker.time - leadSeconds);
        }
    }
}
