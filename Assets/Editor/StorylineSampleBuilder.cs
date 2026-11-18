using System;
using System.Linq;
using Unity.Behavior;
using Unity.Behavior.GraphFramework;
using UnityEditor;
using UnityEngine;

// Builds a sample rules graph: the Priest and the Chancellor branching on two songs played to the Priest.
internal static class StorylineSampleBuilder
{
    private const string k_Path = "Assets/RuleGraphs/StorylineSample.asset";
    private const string k_PistearPath = "Assets/Data/Songs/Pistear.asset";
    private const string k_DuelePath = "Assets/Data/Songs/Duele el amor sin ti.asset";
    private const string k_PriestMoved = "Phase_1_Priest_Moved";
    private const string k_ChancellorHeartbroken = "Phase_1_Chancellor_Heartbroken";
    private const float k_ColumnWidth = 300f;
    private const float k_RowHeight = 170f;

    private sealed class Spec
    {
        public Type Type;
        public (string Name, object Value)[] Fields;
        public Spec[] Children;
    }

    // Rebuilds the existing asset in place, so agents that use it keep their reference. Hand edits are replaced.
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

        BehaviorAuthoringGraph graph = LoadOrCreate();
        foreach (NodeModel node in graph.Nodes.Where(node => node is not StartNodeModel).ToList()) graph.DeleteNode(node);

        StartNodeModel start = graph.Nodes.OfType<StartNodeModel>().First();
        start.TryDefaultOutputPortModel(out PortModel startOutput);
        Build(graph, Tree(pistear, duele), startOutput, 1, start.Position.x);

        RuleGraphsSetup.UseRuleBlackboard(graph); // links Execute Schedule's Bubble, rebuilds and saves
        AssetDatabase.SaveAssets();
        Selection.activeObject = graph;
        Debug.Log($"Storyline sample rebuilt at {k_Path}. Put it on the Priest's and the Chancellor's BehaviorGraphAgent.", graph);
    }

    private static BehaviorAuthoringGraph LoadOrCreate()
    {
        var graph = AssetDatabase.LoadAssetAtPath<BehaviorAuthoringGraph>(k_Path);
        if (graph != null) return graph;

        string folder = System.IO.Path.GetDirectoryName(k_Path);
        if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets", System.IO.Path.GetFileName(folder));
        graph = ScriptableObject.CreateInstance<BehaviorAuthoringGraph>();
        graph.name = System.IO.Path.GetFileNameWithoutExtension(k_Path);
        AssetDatabase.CreateAsset(graph, k_Path);
        graph.ValidateAsset(); // adds the graph's own blackboard and the On Start node
        return graph;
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
                            Node<SequenceComposite>(
                                SetStoryline(Role.Default, k_PriestMoved),
                                SetStoryline(Role.Chancellor, k_ChancellorHeartbroken)))),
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
        return Node<ScheduleEntryModifier>(
            Fields(("Id", id), ("Storyline", storyline), ("StartHour", 8), ("EndHour", 20),
                ("DestinationLocation", NavigationTargetAssets.FindOrCreate(destination))),
            Node<ConversationInteractionModifier>(Fields(("ConversationId", id)), content));
    }

    private static Spec SetStoryline(Role who, string storyline) =>
        Node<SetStorylineAction>(Fields(("Who", who), ("Storyline", storyline)));

    private static (string, object)[] Fields(params (string, object)[] fields) => fields;

    private static Spec Node<T>(params Spec[] children) => Node<T>(Array.Empty<(string, object)>(), children);

    private static Spec Node<T>((string, object)[] fields, params Spec[] children) =>
        new() { Type = typeof(T), Fields = fields, Children = children };

    // Places each node above its first child and keeps siblings left to right, which is the order Behavior runs them in.
    private static float Build(BehaviorAuthoringGraph graph, Spec spec, PortModel parentOutput, int depth, float x)
    {
        NodeInfo info = Unity.Behavior.NodeRegistry.GetInfo(spec.Type);
        var node = (BehaviorGraphNodeModel)graph.CreateNode(info.ModelType, new Vector2(x, depth * k_RowHeight), parentOutput, new object[] { info });
        foreach ((string name, object value) in spec.Fields)
        {
            if (value != null) node.SetField(name, value);
        }

        if (spec.Children.Length == 0) return x + k_ColumnWidth;
        node.TryDefaultOutputPortModel(out PortModel output);
        foreach (Spec child in spec.Children) x = Build(graph, child, output, depth + 1, x);
        return x;
    }
}
