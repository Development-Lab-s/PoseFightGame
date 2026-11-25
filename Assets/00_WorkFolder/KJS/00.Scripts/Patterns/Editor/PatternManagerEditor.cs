using System;
using System.Linq;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

namespace _00_WorkFolder.KJS._00.Scripts.Patterns
{
    [CustomEditor(typeof(PatternManager))]
    public sealed class PatternManagerEditor : Editor
    {
        private const string PatternsProperty = "patterns";
        private static readonly Type[] PrefabConstructorParameters = { typeof(GameObject) };

        private static readonly Type[] PatternTypes = TypeCache.GetTypesDerivedFrom<AbstractPattern>()
            .Where(type => !type.IsAbstract && !type.IsGenericType &&
                           type.IsDefined(typeof(SerializableAttribute), false) &&
                           (type.GetConstructor(PrefabConstructorParameters) != null ||
                            type.GetConstructor(Type.EmptyTypes) != null))
            .OrderBy(type => type.Name, StringComparer.Ordinal)
            .ToArray();

        private ReorderableList patternList;

        private void OnEnable()
        {
            patternList = new ReorderableList(serializedObject, serializedObject.FindProperty(PatternsProperty),
                draggable: true, displayHeader: true, displayAddButton: false, displayRemoveButton: true);
            patternList.drawHeaderCallback = rect => EditorGUI.LabelField(rect, "Patterns");
            patternList.elementHeightCallback = index =>
                EditorGUI.GetPropertyHeight(patternList.serializedProperty.GetArrayElementAtIndex(index), true)
                + EditorGUIUtility.standardVerticalSpacing;
            patternList.drawElementCallback = DrawPattern;
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            using (new EditorGUI.DisabledScope(true))
            {
                EditorGUILayout.PropertyField(serializedObject.FindProperty("m_Script"));
            }
            DrawPropertiesExcluding(serializedObject, "m_Script", PatternsProperty);
            patternList.DoLayoutList();
            serializedObject.ApplyModifiedProperties();

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Add Pattern", EditorStyles.boldLabel);
            foreach (Type type in PatternTypes)
            {
                if (GUILayout.Button($"Add {ObjectNames.NicifyVariableName(type.Name)}"))
                {
                    AddPattern(type);
                }
            }
        }

        private void DrawPattern(Rect rect, int index, bool isActive, bool isFocused)
        {
            SerializedProperty element = patternList.serializedProperty.GetArrayElementAtIndex(index);
            string label = $"Element {index}";
            if (element.managedReferenceValue is AbstractPattern pattern)
            {
                string displayName = element.FindPropertyRelative("displayName").stringValue;
                label = string.IsNullOrWhiteSpace(displayName)
                    ? ObjectNames.NicifyVariableName(pattern.GetType().Name)
                    : displayName;
            }

            rect.height = EditorGUI.GetPropertyHeight(element, true);
            EditorGUI.PropertyField(rect, element, new GUIContent(label), true);
        }

        private void AddPattern(Type type)
        {
            serializedObject.Update();
            var prefabConstructor = type.GetConstructor(PrefabConstructorParameters);
            var prefab = serializedObject.FindProperty("note").objectReferenceValue as GameObject;
            var instance = prefabConstructor != null
                ? prefabConstructor.Invoke(new object[] { prefab })
                : Activator.CreateInstance(type);

            SerializedProperty patterns = serializedObject.FindProperty(PatternsProperty);
            int index = patterns.arraySize;
            patterns.arraySize++;
            patterns.GetArrayElementAtIndex(index).managedReferenceValue = instance;
            serializedObject.ApplyModifiedProperties();
        }
    }
}
