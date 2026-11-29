using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;

// A Conversation Interaction with the Devil's defaults: Auto Starts on, Repeat One Shot.
[Serializable, GeneratePropertyBag]
[NodeDescription(name: "New Devil Interaction", story: "ConversationId[ConversationId] or [ConversationObject]", category: "Flow", id: "a5e28adf0e0c48e191fc7a112b7a3c88")]
public partial class DevilConversationInteractionModifier : ConversationInteractionModifier
{
    public DevilConversationInteractionModifier()
    {
        AutoStarts = new(true);
        Repeat = new(ConversationRepeat.OneShot);
    }
}

// A Schedule Entry with the Devil's defaults: Teleport To Start on, starting at the Main Character location.
[Serializable, GeneratePropertyBag]
[NodeDescription(name: "Devil Schedule Entry", story: "id [Id] requires [RequiredStoryline] starts at [StartLocation] goes to [DestinationLocation]", category: "Flow", id: "b856e3dc60054ef5aa7ac0170201daf6")]
public partial class DevilScheduleEntryModifier : ScheduleEntryModifier
{
    // Assets/Data/NavigationTargets/Main Character.asset, by GUID so renaming or moving it is fine.
    private const string k_MainCharacterGuid = "9ae35a17083f64acc8df9c139c667af9";

    public DevilScheduleEntryModifier()
    {
        TeleportToStart = new(true);
        Visible = new(false);
        StartLocation = new(MainCharacter());
    }

    private static NavigationTargetAsset MainCharacter()
    {
#if UNITY_EDITOR
        try
        {
            return UnityEditor.AssetDatabase.LoadAssetAtPath<NavigationTargetAsset>(UnityEditor.AssetDatabase.GUIDToAssetPath(k_MainCharacterGuid));
        }
        catch (UnityException)
        {
            return null; // while loading a graph; its saved value is used then
        }
#else
        return null;
#endif
    }
}
