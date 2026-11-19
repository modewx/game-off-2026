using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Behavior;
using Unity.Behavior.GraphFramework;
using UnityEditor;
using UnityEngine;

// Conversation Interaction, For Role and On Song used to take a single child. Graphs saved before they took several keep the
// old one-child nodes, and their runtime graph loses that child, so each is swapped for a new node with the same values and links.
// Runs by itself after every script reload, and does nothing once no graph has old nodes left.
[InitializeOnLoad]
internal static class MultiChildNodeUpgrade
{
    private static readonly Type[] k_Upgraded = { typeof(ConversationInteractionModifier), typeof(ForRoleModifier), typeof(OnSongModifier) };

    static MultiChildNodeUpgrade() => EditorApplication.delayCall += UpgradeIfNeeded;

    private static void UpgradeIfNeeded()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (Graphs().Any(graph => OldNodes(graph).Count > 0)) UpgradeAll();
    }

    [MenuItem("Tools/Rules/Upgrade Single-Child Nodes In All Graphs")]
    private static void UpgradeAll()
    {
        int nodes = 0, graphs = 0;
        foreach (BehaviorAuthoringGraph graph in Graphs())
        {
            List<ModifierNodeModel> old = OldNodes(graph);
            if (old.Count == 0) continue;

            foreach (ModifierNodeModel node in old) Replace(graph, node);
            graph.SetAssetDirty();
            graph.BuildRuntimeGraph();
            AssetDatabase.SaveAssetIfDirty(graph);
            nodes += old.Count;
            graphs++;
            Debug.Log($"{graph.name}: upgraded {old.Count} node(s).", graph);
        }
        Debug.Log($"Single-child node upgrade: {nodes} node(s) in {graphs} graph(s).");
    }

    private static IEnumerable<BehaviorAuthoringGraph> Graphs() =>
        AssetDatabase.FindAssets($"t:{nameof(BehaviorAuthoringGraph)}")
            .Select(guid => AssetDatabase.LoadAssetAtPath<BehaviorAuthoringGraph>(AssetDatabase.GUIDToAssetPath(guid)))
            .Where(graph => graph != null);

    private static List<ModifierNodeModel> OldNodes(BehaviorAuthoringGraph graph) =>
        graph.Nodes.OfType<ModifierNodeModel>().Where(node => k_Upgraded.Contains(node.NodeType?.Type)).ToList();

    private static void Replace(BehaviorAuthoringGraph graph, ModifierNodeModel old)
    {
        NodeInfo info = Unity.Behavior.NodeRegistry.GetInfo(old.NodeType.Type);
        List<PortModel> parentOutputs = old.IncomingConnections.ToList();
        List<PortModel> childInputs = old.OutgoingConnections.ToList();
        List<BehaviorGraphNodeModel.FieldModel> fields = old.m_FieldValues.Select(field => field.Duplicate()).ToList();
        Vector2 position = old.Position;
        graph.DeleteNode(old);

        var node = (BehaviorGraphNodeModel)graph.CreateNode(info.ModelType, position, null, new object[] { info });
        node.m_FieldValues = fields;
        node.TryDefaultInputPortModel(out PortModel input);
        node.TryDefaultOutputPortModel(out PortModel output);
        foreach (PortModel parent in parentOutputs) graph.ConnectEdge(parent, input);
        foreach (PortModel child in childInputs) graph.ConnectEdge(output, child);
    }
}
