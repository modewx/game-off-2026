using UnityEngine;
using UnityEngine.Serialization;

[CreateAssetMenu(menuName = "Audio/Song")]
public class Song : ScriptableObject
{
    [Tooltip("What the rules remember the song by. Leave it as it is.")]
    [SerializeField] private string id; // saved with the asset, so it's available in builds
    [Tooltip("Shown in the song menu and above the jester's poem. Empty: the asset's name.")]
    [FormerlySerializedAs("SongTitle")] public string InventoryTitle;
    [Tooltip("What the jester sings, one verse per line. About five lines. Text Animator tags like <shake> work.")]
    [FormerlySerializedAs("SongText"), TextArea(5, 10)] public string Lyrics;

    // Empty id: the asset's name.
    public string Id => string.IsNullOrWhiteSpace(id) ? name : id.Trim();

    public string Title => string.IsNullOrWhiteSpace(InventoryTitle) ? name : InventoryTitle.Trim();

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
