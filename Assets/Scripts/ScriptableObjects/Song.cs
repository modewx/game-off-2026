using UnityEngine;

[CreateAssetMenu(menuName = "Audio/Song")]
public class Song : ScriptableObject
{
    public string SongTitle;
    public string SongText;
    [SerializeField] private string id; // saved with the asset, so it's available in builds
    public string Id => id;

#if UNITY_EDITOR
    public void StampId(string guid)
    {
        if (id == guid) return;
        id = guid;
        UnityEditor.EditorUtility.SetDirty(this);
        UnityEditor.AssetDatabase.SaveAssetIfDirty(this);
    }
#endif
}