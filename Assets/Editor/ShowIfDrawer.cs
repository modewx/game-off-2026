using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(ShowIfAttribute))]
public class ShowIfDrawer : PropertyDrawer
{
    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        if (Shown(property)) EditorGUI.PropertyField(position, property, label, true);
    }

    // hidden: no height, and no gap either
    public override float GetPropertyHeight(SerializedProperty property, GUIContent label) =>
        Shown(property) ? EditorGUI.GetPropertyHeight(property, label, true) : -EditorGUIUtility.standardVerticalSpacing;

    // the field next to it, in the same list element or class
    private bool Shown(SerializedProperty property)
    {
        var showIf = (ShowIfAttribute)attribute;
        string path = property.propertyPath;
        int dot = path.LastIndexOf('.');
        SerializedProperty other = property.serializedObject.FindProperty(dot < 0 ? showIf.field : path.Substring(0, dot + 1) + showIf.field);
        return other == null || other.intValue == showIf.value;
    }
}
