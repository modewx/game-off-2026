using UnityEngine;

internal static class ConversationAssets
{
    private const string k_Folder = "Assets/Data/Conversations";

    internal static readonly NewAssetForm Form = new("New conversation", values => FindOrCreate(values[0]), ("Id", false))
    {
        OpenInInspector = true,
    };

    // A conversation that already has this id is used as it is.
    internal static Conversation FindOrCreate(string id)
    {
        Conversation conversation = AssetFiles.Find<Conversation>(existing => existing.id == id);
        if (conversation != null) return conversation;

        conversation = ScriptableObject.CreateInstance<Conversation>();
        conversation.id = id;
        AssetFiles.Create(conversation, k_Folder, id);
        return conversation;
    }
}
