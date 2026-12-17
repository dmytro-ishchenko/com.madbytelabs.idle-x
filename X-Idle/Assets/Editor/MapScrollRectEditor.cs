using UI.Controller;
using UnityEditor;
using UnityEditor.UI;

[CustomEditor(typeof(MapScrollRect))]
[CanEditMultipleObjects]
internal sealed class MapScrollRectEditor : ScrollRectEditor
{
    public override void OnInspectorGUI()
    {
        base.OnInspectorGUI();

        serializedObject.Update();
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Map Edge Insets", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("m_artwork"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("m_leftEdgeInset"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("m_rightEdgeInset"));
        serializedObject.ApplyModifiedProperties();
    }
}
