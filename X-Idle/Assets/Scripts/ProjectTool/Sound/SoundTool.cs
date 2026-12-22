using System;
using System.Collections.Generic;
using Sound;
using UnityEditor;
using UnityEngine;

namespace ProjectTool.Sound
{
    [CustomEditor(typeof(SoundTemplate))]
    public class SoundTool : Editor
    {
        private static readonly SoundType[] Types = (SoundType[])Enum.GetValues(typeof(SoundType));
        private readonly Dictionary<SoundType, int> m_indices = new();

        [MenuItem("AFTER/Sound/Sound Template", false, 5)]
        public static void SelectTemplate()
        {
            var template = Resources.Load<SoundTemplate>(nameof(SoundTemplate));
            if (!template)
            {
                Debug.LogError("Missing Resources/SoundTemplate.asset");
                return;
            }

            Selection.activeObject = template;
            EditorGUIUtility.PingObject(template);
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            var entries = serializedObject.FindProperty("m_sounds._serializedList");
            if (entries == null)
            {
                DrawDefaultInspector();
                return;
            }

            // Show one fixed slot per event, including new types without a saved entry.
            m_indices.Clear();
            int assigned = 0;
            for (int i = 0; i < entries.arraySize; i++)
            {
                var entry = entries.GetArrayElementAtIndex(i);
                var type = (SoundType)entry.FindPropertyRelative("Key").intValue;
                if (!m_indices.TryAdd(type, i) || !Enum.IsDefined(typeof(SoundType), type))
                {
                    EditorGUILayout.HelpBox("Resolve duplicate or unknown sound keys below.", MessageType.Warning);
                    DrawDefaultInspector();
                    return;
                }

                if (entry.FindPropertyRelative("Value").objectReferenceValue)
                    assigned++;
            }

            EditorGUILayout.LabelField($"Sounds ({assigned}/{Types.Length} assigned)", EditorStyles.boldLabel);
            foreach (var type in Types)
            {
                var label = new GUIContent(type.ToString());
                if (m_indices.TryGetValue(type, out int index))
                {
                    var value = entries.GetArrayElementAtIndex(index).FindPropertyRelative("Value");
                    EditorGUILayout.PropertyField(value, label);
                    continue;
                }

                var clip = EditorGUILayout.ObjectField(label, null, typeof(AudioClip), false);
                if (!clip)
                    continue;

                int next = entries.arraySize;
                entries.arraySize = next + 1;
                var entry = entries.GetArrayElementAtIndex(next);
                entry.FindPropertyRelative("Key").intValue = (int)type;
                entry.FindPropertyRelative("Value").objectReferenceValue = clip;
            }

            serializedObject.ApplyModifiedProperties();
        }
    }
}
