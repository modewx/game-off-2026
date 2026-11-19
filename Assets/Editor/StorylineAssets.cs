using UnityEditor;
using UnityEngine;

internal static class StorylineAssets
{
    internal const string Folder = "Assets/Data/Storylines";

    internal static readonly NewAssetForm Form = new("New storyline", values => FindOrCreate(values[0]), ("Name", false));

    internal static StorylineAsset FindOrCreate(string id) => Find(id) ?? Create(id);

    internal static StorylineAsset Find(string id) => AssetFiles.Find<StorylineAsset>(asset => asset.Id == id);

    // Named after the id, so the id follows the asset if it's renamed. Only an id that can't be a file name is stored.
    private static StorylineAsset Create(string id)
    {
        var asset = ScriptableObject.CreateInstance<StorylineAsset>();
        AssetFiles.Create(asset, Folder, id);
        if (asset.Id != id)
        {
            asset.SetId(id);
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssetIfDirty(asset);
        }
        return asset;
    }
}
