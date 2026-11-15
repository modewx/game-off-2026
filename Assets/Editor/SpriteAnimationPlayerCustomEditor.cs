using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(SpriteAnimationPlayer))]
public class SpriteAnimationPlayerCustomEditor : Editor
{
    private bool loop = false;
    public override void OnInspectorGUI()
    {
        base.OnInspectorGUI();
        SpriteAnimationPlayer spawner = (SpriteAnimationPlayer)target;

        if (GUILayout.Button("Play"))
        {
            spawner.Play(loop);
        }
        loop = EditorGUILayout.Toggle("Loop", loop);
        EditorGUILayout.Space();

        if (GUILayout.Button("Stop"))
        {
            spawner.Stop();
        }
        if (GUILayout.Button("Resume"))
        {
            spawner.Resume();
        }
        if (GUILayout.Button("Pause"))
        {
            spawner.Pause();
        }
    }
}
