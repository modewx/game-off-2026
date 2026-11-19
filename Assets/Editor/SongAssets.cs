using UnityEngine;

internal static class SongAssets
{
    private const string k_Folder = "Assets/Data/Songs";

    internal static readonly NewAssetForm Form = new("New song", values => FindOrCreate(values[0], values[1], values[2]),
        ("Id", false), ("Inventory Title", false), ("Inventory Description", true));

    // A song that already has this id is used as it is. A new one is named after its title, or its id without one.
    internal static Song FindOrCreate(string id, string title, string description)
    {
        Song song = AssetFiles.Find<Song>(existing => existing.Id == id);
        if (song != null) return song;

        song = ScriptableObject.CreateInstance<Song>();
        song.InventoryTitle = title;
        song.InventoryDescription = description;
        AssetFiles.Create(song, k_Folder, title.Length > 0 ? title : id);
        song.StampId(id);
        return song;
    }
}
