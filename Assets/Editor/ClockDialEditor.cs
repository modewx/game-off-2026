using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(ClockDial))]
public class ClockDialEditor : Editor
{
    private Editor materialEditor;

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        DrawMaterial(((ClockDial)target).Material, ref materialEditor);
    }

    void OnDisable()
    {
        if (materialEditor != null) DestroyImmediate(materialEditor);
    }

    public static void DrawMaterial(Material material, ref Editor editor)
    {
        if (material == null) return;
        CreateCachedEditor(material, typeof(MaterialEditor), ref editor);
        EditorGUILayout.Space();
        editor.DrawHeader();
        EditorGUI.BeginChangeCheck();
        editor.OnInspectorGUI();
        if (EditorGUI.EndChangeCheck()) EditorApplication.QueuePlayerLoopUpdate();
    }
}
