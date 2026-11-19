using UnityEngine;
using UnityEngine.Serialization;

[CreateAssetMenu(menuName = "Audio/Song")]
public class Song : ScriptableObject
{
    [SerializeField] private string id; // saved with the asset, so it's available in builds
    [FormerlySerializedAs("SongTitle")] public string InventoryTitle;
    [FormerlySerializedAs("SongText"), TextArea(3, 10)] public string InventoryDescription;

    // Empty id: the asset's name.
    public string Id => string.IsNullOrWhiteSpace(id) ? name : id.Trim();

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
