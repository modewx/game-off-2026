using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Behavior;
using Unity.Behavior.GraphFramework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

// Keeps each Schedule Entry's Id at "<Role>_<Storyline>_<Start>-<End>#<n>" (ScheduleEntryIds) unless its Manual Id is on.
// Role comes from the For Role above it, hours from the Hour above it, and storyline as the entry resolves it
// (including from the entry above it).
// n numbers the entries that share the rest of the id in run order (left to right), so removing one renumbers the others.
// A graph is checked a few times a second once it has been edited; one that is only loaded keeps its ids until then.
[InitializeOnLoad]
internal static class ScheduleEntryIdSync
{
    private const double k_IntervalSeconds = 0.25;

    private static readonly Dictionary<BehaviorAuthoringGraph, long> s_Versions = new();
    private static double s_NextCheck;

    static ScheduleEntryIdSync() => EditorApplication.update += Update;

    private static void Update()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
        if (EditorApplication.timeSinceStartup < s_NextCheck) return;
        s_NextCheck = EditorApplication.timeSinceStartup + k_IntervalSeconds;

        foreach (BehaviorAuthoringGraph graph in Resources.FindObjectsOfTypeAll<BehaviorAuthoringGraph>())
        {
            if (!EditorUtility.IsPersistent(graph)) continue;
            bool known = s_Versions.TryGetValue(graph, out long version);
            s_Versions[graph] = graph.VersionTimestamp;
            if (!known || version == graph.VersionTimestamp || !Apply(graph)) continue;

            s_Versions[graph] = graph.VersionTimestamp;
            Refresh(graph);
        }
    }

    [MenuItem("Tools/Rules/Update Schedule Entry Ids In All Graphs")]
    private static void ApplyToAll()
    {
        int changed = 0;
        foreach (string guid in AssetDatabase.FindAssets($"t:{nameof(BehaviorAuthoringGraph)}"))
        {
            var graph = AssetDatabase.LoadAssetAtPath<BehaviorAuthoringGraph>(AssetDatabase.GUIDToAssetPath(guid));
            if (graph == null || !Apply(graph)) continue;
            AssetDatabase.SaveAssetIfDirty(graph);
            Refresh(graph);
            changed++;
        }
        Debug.Log($"Schedule Entry ids updated in {changed} graph(s).");
    }

    // True when an Id changed. The runtime graph is rebuilt so Play uses the new ids even before the graph is saved.
    internal static bool Apply(BehaviorAuthoringGraph graph)
    {
        var entries = new List<(BehaviorGraphNodeModel Node, string Key)>();
        var visited = new HashSet<NodeModel>();
        IEnumerable<NodeModel> roots = graph.Nodes
            .Where(node => node.Parents.Count == 0 && !node.HasIncomingConnections)
            .OrderBy(node => node is StartNodeModel ? 0 : 1)
            .ThenBy(node => node.Position.x);
        foreach (NodeModel root in roots) Collect(root, null, null, 0, 0, visited, entries);

        bool changed = false;
        var counts = new Dictionary<string, int>();
        foreach ((BehaviorGraphNodeModel node, string key) in entries)
        {
            counts.TryGetValue(key, out int number);
            counts[key] = ++number;
            string id = ScheduleEntryIds.Numbered(key, number);
            if (Value<string>(node, "Id") == id) continue;
            node.SetField("Id", id);
            changed = true;
        }
        if (!changed) return false;

        graph.SetAssetDirty();
        graph.BuildRuntimeGraph();
        return true;
    }

    private static void Collect(NodeModel node, string role, string storyline, int start, int end,
        HashSet<NodeModel> visited, List<(BehaviorGraphNodeModel Node, string Key)> entries)
    {
        if (!visited.Add(node)) return;

        if (node is BehaviorGraphNodeModel model)
        {
            Type type = model.NodeType?.Type;
            if (type == typeof(ForRoleModifier)) role = Value<Role>(model, "Role").ToString();
            else if (type == typeof(HourModifier))
            {
                start = Value<int>(model, "From");
                end = Value<int>(model, "To");
            }
            else if (type != null && typeof(ScheduleEntryModifier).IsAssignableFrom(type))
            {
                StorylineAsset own = Value<StorylineAsset>(model, "RequiredStoryline");
                if (own != null) storyline = own.Id;
                if (!Value<bool>(model, "ManualId") && Field(model, "Id")?.LinkedVariable == null)
                    entries.Add((model, ScheduleEntryIds.Key(role, storyline, start, end)));
            }
        }

        foreach (NodeModel child in Children(node)) Collect(child, role, storyline, start, end, visited, entries);
    }

    // Stacked nodes first, then connected children left to right: the order Behavior runs them in.
    private static IEnumerable<NodeModel> Children(NodeModel node)
    {
        IEnumerable<NodeModel> stacked = node is SequenceNodeModel sequence ? sequence.Nodes : Enumerable.Empty<NodeModel>();
        return stacked.Concat(node.OutgoingConnections.Select(port => port.NodeModel).OrderBy(child => child.Position.x));
    }

    private static BehaviorGraphNodeModel.FieldModel Field(BehaviorGraphNodeModel node, string name) =>
        node.Fields.FirstOrDefault(field => field.FieldName == name);

    private static T Value<T>(BehaviorGraphNodeModel node, string name)
    {
        BehaviorGraphNodeModel.FieldModel field = Field(node, name);
        object value = field?.LinkedVariable != null ? field.LinkedVariable.ObjectValue : field?.LocalValue?.ObjectValue;
        return value is T typed ? typed : default;
    }

    // Behavior's graph window type is internal to its editor assembly, so it's matched by name.
    internal static void Refresh(BehaviorAuthoringGraph graph)
    {
        foreach (EditorWindow window in Resources.FindObjectsOfTypeAll<EditorWindow>())
        {
            if (window.GetType().Name != "BehaviorWindow") continue;
            window.rootVisualElement.Query<GraphView>().ForEach(view =>
            {
                if (view.Asset == graph) view.RefreshFromAsset();
            });
        }
    }
}
