using System.Linq;
using Unity.Behavior;
using UnityEditor;
using UnityEngine;
using static RuleGraphBuilder;

// Builds a sample rules graph: the Priest and the Chancellor branching on two songs played to the Priest.
internal static class StorylineSampleBuilder
{
    private const string k_Path = "Assets/RuleGraphs/StorylineSample.asset";
    private const string k_PistearPath = "Assets/Data/Songs/Pistear.asset";
    private const string k_DuelePath = "Assets/Data/Songs/Duele el amor sin ti.asset";
    private const string k_PriestMoved = "Phase_1_Priest_Moved";
    private const string k_ChancellorHeartbroken = "Phase_1_Chancellor_Heartbroken";

    [MenuItem("Tools/Rules/Rebuild Storyline Sample Graph")]
    private static void Rebuild()
    {
        var pistear = AssetDatabase.LoadAssetAtPath<Song>(k_PistearPath);
        var duele = AssetDatabase.LoadAssetAtPath<Song>(k_DuelePath);
        if (pistear == null || duele == null)
        {
            Debug.LogError($"Storyline sample: couldn't load {k_PistearPath} or {k_DuelePath}.");
            return;
        }

        BehaviorAuthoringGraph graph = RuleGraphBuilder.Rebuild(k_Path, Tree(pistear, duele));
        Debug.Log($"Storyline sample rebuilt at {k_Path}. Put it on the Priest's and the Chancellor's BehaviorGraphAgent.", graph);
    }

    // Entries without a storyline are fallback routines; storyline entries outrank them while the storyline holds.
    // On Song under a conversation is what lets the player answer it with that song.
    private static Spec Tree(Song pistear, Song duele) =>
        Node<SequenceComposite>(
            Node<ForRoleModifier>(Fields(("Role", Role.Priest)),
                Node<SequenceComposite>(
                    Entry("Priest_Default", null, "Throne_King_Front", "Another quiet day at court.",
                        Node<OnSongModifier>(Fields(("Song", pistear)),
                            SetStoryline(Role.Default, k_PriestMoved)),
                        Node<OnSongModifier>(Fields(("Song", duele)),
                            SetStoryline(Role.Default, k_PriestMoved),
                            SetStoryline(Role.Chancellor, k_ChancellorHeartbroken))),
                    Entry("Priest_Moved", k_PriestMoved, "Throne_Start_Stairs", "That song... I must go and pray.",
                        Node<OnSongModifier>(Fields(("Song", duele)),
                            SetStoryline(Role.Chancellor, k_ChancellorHeartbroken))))),
            Node<ForRoleModifier>(Fields(("Role", Role.Chancellor)),
                Node<SequenceComposite>(
                    Entry("Chancellor_Default", null, "Throne_Start_Stairs", "The treasury will not count itself."),
                    Entry("Chancellor_Heartbroken", k_ChancellorHeartbroken, "Throne_King_Front", "Why does that song hurt so much?"))),
            Node<RepeaterModifier>(
                Node<ExecuteScheduleAction>()));

    private static Spec Entry(string id, string storyline, string destination, string line, params Spec[] songReactions)
    {
        Spec say = Node<SayAction>(Fields(("Line", line), ("Type", BubbleType.Basic)));
        Spec content = songReactions.Length == 0 ? say : Node<SequenceComposite>(new[] { say }.Concat(songReactions).ToArray());
        return Node<HourModifier>(Fields(("From", 8), ("To", 20)),
            Node<ScheduleEntryModifier>(
                Fields(("Id", id), ("RequiredStoryline", Storyline(storyline)),
                    ("DestinationLocation", NavigationTargetAssets.FindOrCreate(destination))),
                Node<ConversationInteractionModifier>(Fields(("ConversationId", id)), content)));
    }

    private static Spec SetStoryline(Role who, string storyline) =>
        Node<SetStorylineAction>(Fields(("Who", who), ("ToStoryline", Storyline(storyline))));
}
