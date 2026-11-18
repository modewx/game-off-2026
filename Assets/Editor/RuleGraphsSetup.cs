using System.IO;
using System.Linq;
using Unity.Behavior;
using Unity.Behavior.GraphFramework;
using UnityEditor;
using UnityEngine;

// Uses Behavior's internal authoring API, which the package exposes to Assembly-CSharp-Editor.
internal static class RuleGraphsSetup
{
    private const string k_Folder = "Assets/RuleGraphs";
    private const string k_BlackboardName = "RuleBlackboard";
    private const string k_BubblePrefabPath = "Assets/Prefabs/SpeechBubblePrefab/SpeechBubble.prefab";
    private const string k_BubbleVariable = "SpeechBubble";
    [MenuItem("Tools/Rules/Use Rule Blackboard On Selected Graphs")]
    [MenuItem("Assets/Rules/Use Rule Blackboard")]
    private static void UseOnSelectedGraphs()
    {
        BehaviorAuthoringGraph[] graphs = SelectedGraphs();
        if (graphs.Length == 0)
        {
            Debug.LogWarning($"Rule blackboard: no Behavior graph selected ({Selection.assetGUIDs.Length} asset(s) selected). Select a graph in the Project window first.");
            return;
        }

        foreach (BehaviorAuthoringGraph graph in graphs) UseRuleBlackboard(graph);
        AssetDatabase.SaveAssets();
    }

    internal static void UseRuleBlackboard(BehaviorAuthoringGraph graph)
    {
        BehaviorBlackboardAuthoringAsset blackboard = GetOrCreateBlackboard(out VariableModel bubble);
        if (blackboard == null) return;

        MoveToFolder(graph);
        if (!graph.m_Blackboards.Contains(blackboard)) graph.m_Blackboards.Add(blackboard);

        int linked = 0;
        foreach (BehaviorGraphNodeModel node in graph.Nodes.OfType<BehaviorGraphNodeModel>())
        {
            if (node.NodeType.Type != typeof(ExecuteScheduleAction)) continue;
            node.SetField(nameof(ExecuteScheduleAction.Bubble), bubble, typeof(GameObject));
            linked++;
        }

        graph.SetAssetDirty();
        graph.BuildRuntimeGraph();
        AssetDatabase.SaveAssetIfDirty(graph);
        Debug.Log($"{graph.name}: in {k_Folder}, uses {blackboard.name}, linked Bubble on {linked} Execute Schedule node(s).", graph);
    }

    private static BehaviorAuthoringGraph[] SelectedGraphs() =>
        Selection.assetGUIDs
            .SelectMany(guid => AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(guid)))
            .OfType<BehaviorAuthoringGraph>()
            .Distinct()
            .ToArray();

    private static BehaviorBlackboardAuthoringAsset GetOrCreateBlackboard(out VariableModel bubble)
    {
        bubble = null;
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(k_BubblePrefabPath);
        if (prefab == null)
        {
            Debug.LogError($"No speech bubble prefab at {k_BubblePrefabPath}.");
            return null;
        }

        if (!AssetDatabase.IsValidFolder(k_Folder)) AssetDatabase.CreateFolder("Assets", Path.GetFileName(k_Folder));

        string path = $"{k_Folder}/{k_BlackboardName}.asset";
        var blackboard = AssetDatabase.LoadAssetAtPath<BehaviorBlackboardAuthoringAsset>(path);
        if (blackboard == null)
        {
            blackboard = ScriptableObject.CreateInstance<BehaviorBlackboardAuthoringAsset>();
            blackboard.name = k_BlackboardName;
            AssetDatabase.CreateAsset(blackboard, path);
            blackboard.AssetID = new SerializableGUID(AssetDatabase.AssetPathToGUID(path));
        }

        bubble = blackboard.Variables.Find(variable => variable != null && variable.Name == k_BubbleVariable);
        if (bubble == null)
        {
            bubble = new TypedVariableModel<GameObject> { Name = k_BubbleVariable, m_Value = prefab };
            blackboard.Variables.Add(bubble);
            blackboard.SetAssetDirty();
        }

        blackboard.BuildRuntimeBlackboard();
        blackboard.SaveAsset();
        return blackboard;
    }

    private static void MoveToFolder(Object asset)
    {
        string path = AssetDatabase.GetAssetPath(asset);
        string target = $"{k_Folder}/{Path.GetFileName(path)}";
        if (path == target) return;

        string error = AssetDatabase.MoveAsset(path, target);
        if (!string.IsNullOrEmpty(error)) Debug.LogError($"Couldn't move {path}: {error}", asset);
    }
}
