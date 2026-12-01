using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Behavior;
using Unity.Behavior.GraphFramework;
using UnityEditor;
using UnityEngine;

// Builds a rule graph from a tree of node specs. Shared by the Tools > Rules > Rebuild ... menu items.
internal static class RuleGraphBuilder
{
    private const float k_ColumnWidth = 300f;
    private const float k_RowHeight = 170f;

    internal sealed class Spec
    {
        public Type Type;
        public (string Name, object Value)[] Fields;
        public Spec[] Children;
    }

    internal static Spec Node<T>(params Spec[] children) => Node<T>(Array.Empty<(string, object)>(), children);

    internal static Spec Node<T>((string, object)[] fields, params Spec[] children) =>
        new() { Type = typeof(T), Fields = fields, Children = children };

    internal static (string, object)[] Fields(params (string, object)[] fields) => fields;

    // The Storyline asset with this id, created if missing. Null for no storyline, so the field stays empty.
    internal static StorylineAsset Storyline(string id) => id == null ? null : StorylineAssets.FindOrCreate(id);

    // Rebuilds an existing asset in place, so agents that use it keep their reference. Hand edits are replaced.
    internal static BehaviorAuthoringGraph Rebuild(string path, Spec root)
    {
        BehaviorAuthoringGraph graph = LoadOrCreate(path);
        foreach (NodeModel node in graph.Nodes.Where(node => node is not StartNodeModel).ToList()) graph.DeleteNode(node);

        StartNodeModel start = graph.Nodes.OfType<StartNodeModel>().First();
        start.TryDefaultOutputPortModel(out PortModel startOutput);
        var assigned = new List<(BehaviorGraphNodeModel Node, string Field)>();
        Build(graph, root, startOutput, 1, start.Position.x, assigned);

        RuleGraphsSetup.UseRuleBlackboard(graph); // links Execute Schedule's Bubble, rebuilds and saves
        // Unity Behavior silently removes a field whose value doesn't fit it, so what was set is checked afterwards.
        foreach ((BehaviorGraphNodeModel node, string field) in assigned)
        {
            if (!node.Fields.Any(f => f.FieldName == field && f.LocalValue?.ObjectValue != null))
                Debug.LogError($"{graph.name}: {node.NodeType.Type.Name} lost its {field} field when the graph was rebuilt.", graph);
        }
        AssetDatabase.SaveAssets();
        Selection.activeObject = graph;
        return graph;
    }

    private static BehaviorAuthoringGraph LoadOrCreate(string path)
    {
        var graph = AssetDatabase.LoadAssetAtPath<BehaviorAuthoringGraph>(path);
        if (graph != null) return graph;

        string folder = System.IO.Path.GetDirectoryName(path);
        if (!AssetDatabase.IsValidFolder(folder))
            AssetDatabase.CreateFolder(System.IO.Path.GetDirectoryName(folder), System.IO.Path.GetFileName(folder));
        graph = ScriptableObject.CreateInstance<BehaviorAuthoringGraph>();
        graph.name = System.IO.Path.GetFileNameWithoutExtension(path);
        AssetDatabase.CreateAsset(graph, path);
        graph.ValidateAsset(); // adds the graph's own blackboard and the On Start node
        return graph;
    }

    // Places each node above its first child and keeps siblings left to right, which is the order Behavior runs them in.
    private static float Build(BehaviorAuthoringGraph graph, Spec spec, PortModel parentOutput, int depth, float x,
        List<(BehaviorGraphNodeModel, string)> assigned)
    {
        NodeInfo info = Unity.Behavior.NodeRegistry.GetInfo(spec.Type);
        var node = (BehaviorGraphNodeModel)graph.CreateNode(info.ModelType, new Vector2(x, depth * k_RowHeight), parentOutput, new object[] { info });
        foreach ((string name, object value) in spec.Fields)
        {
            if (value == null) continue;
            // A check or scripted event asset is a subclass of its field's type. SetField would store it under its own
            // type, which the field doesn't accept.
            if (value is PlayerCheck check) node.GetOrCreateField(name, typeof(PlayerCheck)).LocalValue.ObjectValue = check;
            else if (value is ScriptedEvent scripted)
                node.GetOrCreateField(name, typeof(ScriptedEvent)).LocalValue.ObjectValue = scripted;
            else node.SetField(name, value);
            assigned.Add((node, name));
        }

        if (spec.Children.Length == 0) return x + k_ColumnWidth;
        node.TryDefaultOutputPortModel(out PortModel output);
        foreach (Spec child in spec.Children) x = Build(graph, child, output, depth + 1, x, assigned);
        return x;
    }
}
