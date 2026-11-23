using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Unity.Behavior;
using Unity.Behavior.GraphFramework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

// One-off: Schedule Entries used to have their own Start Hour and End Hour. For the graphs selected in the Project window,
// moves the entries under one Hour per hour range, ordered by start and then shorter range first (8-9, 9-10, 10-11, 10-12,
// 11-12). The For Roles and Whens that were above an entry are copied under its Hour, once per Hour, keeping the entries'
// left-to-right order; an entry nested in another entry uses the Hour above that one. The hours are read from the saved
// file, because Behavior drops a node's values for fields it no
// longer has as soon as it loads the graph: run this before those graphs are saved again (or restore them from git first).
internal static class HourMigration
{
    private const string k_Menu = "Tools/Rules/Add Hour Above Schedule Entries (Selected Graphs)";
    private const float k_ColumnWidth = 300f;
    private const float k_RowHeight = 170f;

    [MenuItem(k_Menu)]
    private static void MigrateSelected()
    {
        foreach (BehaviorAuthoringGraph graph in Selection.GetFiltered<BehaviorAuthoringGraph>(SelectionMode.Assets))
        {
            string path = AssetDatabase.GetAssetPath(graph);
            Dictionary<(ulong, ulong), (int From, int To)> hours = ReadOldHours(path, out string source);
            if (hours.Count == 0)
            {
                Debug.LogWarning($"{graph.name}: no Schedule Entry hours to move in its file, its staged copy or its last commit (already migrated?).", graph);
                continue;
            }

            CloseGraphWindows(graph);
            int added = Migrate(graph, hours);
            if (added > 0)
            {
                ScheduleEntryIdSync.Apply(graph); // ids take their hours from the new Hours again
                graph.SetAssetDirty();
                graph.BuildRuntimeGraph();
                AssetDatabase.SaveAssetIfDirty(graph);
            }
            Debug.Log($"{graph.name}: added {added} Hour node(s) for {hours.Count} Schedule Entries that had hours (read from {source}).", graph);
            foreach (BehaviorGraphNodeModel hour in graph.Nodes.OfType<BehaviorGraphNodeModel>().Where(IsType<HourModifier>))
            {
                string parent = Parent(hour) is BehaviorGraphNodeModel model ? model.NodeType?.Type?.Name : Parent(hour)?.GetType().Name;
                Debug.Log($"{graph.name}: Hour {Value<int>(hour, "From")}-{Value<int>(hour, "To")} under {parent ?? "NOTHING (not connected)"}, {hour.NextNodeModels.Count()} child node(s).", graph);
            }
        }
    }

    // An open Behavior window saves its graph again when it loses focus, so it's closed before the graph is changed.
    private static void CloseGraphWindows(BehaviorAuthoringGraph graph)
    {
        foreach (EditorWindow window in Resources.FindObjectsOfTypeAll<EditorWindow>())
        {
            if (window.GetType().Name != "BehaviorWindow") continue;
            bool showsGraph = false;
            window.rootVisualElement.Query<GraphView>().ForEach(view => showsGraph |= view.Asset == graph);
            if (!showsGraph) continue;
            window.Close();
            Debug.Log($"{graph.name}: closed its Behavior window before migrating; open the graph again to see the result.", graph);
        }
    }

    [MenuItem(k_Menu, true)]
    private static bool HasSelectedGraph() => Selection.GetFiltered<BehaviorAuthoringGraph>(SelectionMode.Assets).Length > 0;

    private static int Migrate(BehaviorAuthoringGraph graph, Dictionary<(ulong, ulong), (int From, int To)> hours)
    {
        List<NodeModel> runOrder = RunOrder(graph);
        List<BehaviorGraphNodeModel> withHours = graph.Nodes.OfType<BehaviorGraphNodeModel>()
            .Where(node => IsType<ScheduleEntryModifier>(node) && hours.ContainsKey(node.ID.ToParts()))
            .OrderBy(node => runOrder.IndexOf(node))
            .ToList();

        // Outer entries are grouped under one Hour per range. An inner entry just uses the Hour above its outer entry.
        List<BehaviorGraphNodeModel> outer = withHours.Where(entry => !Ancestors(entry).Any(IsType<ScheduleEntryModifier>)).ToList();
        int added = 0;
        foreach (IGrouping<NodeModel, BehaviorGraphNodeModel> sameContainer in outer.GroupBy(Container).ToList())
        {
            if (sameContainer.Key != null) added += Regroup(graph, sameContainer.Key, sameContainer.ToList(), hours);
        }

        foreach (BehaviorGraphNodeModel inner in withHours.Except(outer))
        {
            (int from, int to) = hours[inner.ID.ToParts()];
            BehaviorGraphNodeModel above = HourAbove(inner);
            if (above == null || Value<int>(above, "From") != from || Value<int>(above, "To") != to)
                Debug.LogWarning($"{graph.name}: inner Schedule Entry '{Value<string>(inner, "Id")}' had hours {from}-{to}; it now uses the hours of the Hour above it.", graph);
        }
        return added;
    }

    // Replaces the branches leading to these entries in their container with one Hour per range, placed where the first
    // branch was so the Hours still run before the container's later children (e.g. the Repeater with Execute Schedule).
    private static int Regroup(BehaviorAuthoringGraph graph, NodeModel container, List<BehaviorGraphNodeModel> entries,
        Dictionary<(ulong, ulong), (int From, int To)> hours)
    {
        Dictionary<BehaviorGraphNodeModel, List<BehaviorGraphNodeModel>> chains = entries.ToDictionary(entry => entry, entry => Wrappers(entry));
        List<BehaviorGraphNodeModel> oldWrappers = chains.Values.SelectMany(chain => chain).Distinct().ToList();
        var moving = new HashSet<NodeModel>(oldWrappers.Cast<NodeModel>().Concat(entries));
        List<NodeModel> laterSiblings = Children(container).Where(child => !moving.Contains(child)).ToList();

        float startX = entries.Min(entry => (chains[entry].Count > 0 ? chains[entry][0] : entry).Position.x);
        laterSiblings.RemoveAll(sibling => sibling.Position.x < startX);
        float y = container.Position.y + k_RowHeight;
        float x = startX;

        NodeInfo hourInfo = Unity.Behavior.NodeRegistry.GetInfo(typeof(HourModifier));
        PortModel containerOutput = Output(container);
        if (containerOutput == null || entries.Any(entry => Input(entry) == null))
        {
            Debug.LogError($"{graph.name}: couldn't find the ports to link Hours under {container}; nothing was changed there.", graph);
            return 0;
        }
        var created = new List<BehaviorGraphNodeModel>();
        int added = 0;
        foreach (IGrouping<(int From, int To), BehaviorGraphNodeModel> range in entries
                     .GroupBy(entry => hours[entry.ID.ToParts()])
                     .OrderBy(range => range.Key.From).ThenBy(range => range.Key.To))
        {
            var hour = (BehaviorGraphNodeModel)graph.CreateNode(hourInfo.ModelType, new Vector2(x, y), containerOutput, new object[] { hourInfo });
            hour.SetField("From", range.Key.From);
            hour.SetField("To", range.Key.To);
            created.Add(hour);
            added++;

            // One copy of each For Role / When per parent under this Hour, shared by the entries that were under it.
            var copies = new Dictionary<(NodeModel Parent, BehaviorGraphNodeModel Original), BehaviorGraphNodeModel>();
            foreach (BehaviorGraphNodeModel entry in range) // still in run order
            {
                NodeModel parent = hour;
                float depthY = y + k_RowHeight;
                foreach (BehaviorGraphNodeModel wrapper in chains[entry])
                {
                    if (!copies.TryGetValue((parent, wrapper), out BehaviorGraphNodeModel copy))
                        copies[(parent, wrapper)] = copy = Copy(graph, wrapper, new Vector2(x, depthY), parent);
                    parent = copy;
                    depthY += k_RowHeight;
                }
                float width = SubtreeWidth(entry);
                Move(graph, entry, parent, new Vector2(x, depthY));
                x += width;
            }
        }

        // Old For Roles and Whens left with nothing under them go; deepest first, so an emptied When frees its For Role.
        foreach (BehaviorGraphNodeModel wrapper in oldWrappers.OrderByDescending(Depth))
        {
            if (!wrapper.HasOutgoingConnections) graph.DeleteNode(wrapper);
        }
        // An old For Role / When that still holds other nodes (e.g. an Invalidate Song) stays, after the Hours.
        laterSiblings.AddRange(oldWrappers.Where(wrapper => graph.Nodes.Contains(wrapper) && Parent(wrapper) == container));

        // The container's later children move right of the Hours, keeping their order after them.
        float shift = x - startX;
        foreach (NodeModel sibling in laterSiblings)
        {
            foreach (NodeModel node in Subtree(sibling)) node.Position += new Vector2(shift, 0f);
        }

        // Each Hour has to hang from the container, or the graph never runs it.
        foreach (BehaviorGraphNodeModel hour in created)
        {
            PortModel hourInput = Input(hour);
            if (hourInput.Connections.Contains(containerOutput)) continue;
            Debug.LogWarning($"{graph.name}: Hour {Value<int>(hour, "From")}-{Value<int>(hour, "To")} had lost its link to its parent; reconnected.", graph);
            graph.ConnectEdge(containerOutput, hourInput);
        }
        return added;
    }

    private static BehaviorGraphNodeModel Copy(BehaviorAuthoringGraph graph, BehaviorGraphNodeModel original, Vector2 position, NodeModel parent)
    {
        NodeInfo info = Unity.Behavior.NodeRegistry.GetInfo(original.NodeType.Type);
        var copy = (BehaviorGraphNodeModel)graph.CreateNode(info.ModelType, position, Output(parent), new object[] { info });
        copy.m_FieldValues.Clear();
        foreach (BehaviorGraphNodeModel.FieldModel field in original.Fields) copy.m_FieldValues.Add(field.Duplicate());
        return copy;
    }

    // Reconnects the entry under its new parent; the nodes below it move along with it.
    private static void Move(BehaviorAuthoringGraph graph, BehaviorGraphNodeModel entry, NodeModel parent, Vector2 position)
    {
        PortModel input = Input(entry);
        foreach (PortModel parentOutput in input.Connections.ToList()) graph.DeleteEdge(parentOutput, input);
        graph.ConnectEdge(Output(parent), input);

        Vector2 delta = position - entry.Position;
        foreach (NodeModel node in Subtree(entry)) node.Position += delta;
    }

    // Looked up by name: a composite loaded from an older file reports no default output port although it has one.
    private static PortModel Output(NodeModel node) => node.PortModels.FirstOrDefault(port => port.IsDefaultOutputPort);

    private static PortModel Input(NodeModel node) => node.PortModels.FirstOrDefault(port => port.IsDefaultInputPort);

    private static bool IsType<T>(NodeModel node) => node is BehaviorGraphNodeModel model && model.NodeType?.Type == typeof(T);

    private static NodeModel Parent(NodeModel node) => node.PreviousNodeModels.FirstOrDefault();

    private static IEnumerable<NodeModel> Ancestors(NodeModel node)
    {
        var seen = new HashSet<NodeModel>();
        for (NodeModel parent = Parent(node); parent != null && seen.Add(parent); parent = Parent(parent)) yield return parent;
    }

    private static int Depth(NodeModel node) => Ancestors(node).Count();

    private static BehaviorGraphNodeModel HourAbove(NodeModel node) =>
        Ancestors(node).FirstOrDefault(IsType<HourModifier>) as BehaviorGraphNodeModel;

    // The For Roles and Whens right above an entry, outermost first.
    private static List<BehaviorGraphNodeModel> Wrappers(BehaviorGraphNodeModel entry)
    {
        var chain = new List<BehaviorGraphNodeModel>();
        NodeModel parent = Parent(entry);
        while (parent is BehaviorGraphNodeModel model && (IsType<ForRoleModifier>(model) || IsType<WhenModifier>(model)))
        {
            chain.Insert(0, model);
            parent = Parent(parent);
        }
        return chain;
    }

    // The node the entry's branch hangs from: above its outermost For Role / When, or above the entry itself.
    private static NodeModel Container(BehaviorGraphNodeModel entry)
    {
        List<BehaviorGraphNodeModel> chain = Wrappers(entry);
        return Parent(chain.Count > 0 ? chain[0] : entry);
    }

    // Stacked nodes first, then connected children left to right: the order Behavior runs them in.
    private static IEnumerable<NodeModel> Children(NodeModel node)
    {
        IEnumerable<NodeModel> stacked = node is SequenceNodeModel sequence ? sequence.Nodes : Enumerable.Empty<NodeModel>();
        return stacked.Concat(node.OutgoingConnections.Select(port => port.NodeModel).OrderBy(child => child.Position.x));
    }

    private static List<NodeModel> Subtree(NodeModel root)
    {
        var nodes = new List<NodeModel>();
        Visit(root, nodes, new HashSet<NodeModel>());
        return nodes;
    }

    private static List<NodeModel> RunOrder(BehaviorAuthoringGraph graph)
    {
        var order = new List<NodeModel>();
        var seen = new HashSet<NodeModel>();
        IEnumerable<NodeModel> roots = graph.Nodes
            .Where(node => node.Parents.Count == 0 && !node.HasIncomingConnections)
            .OrderBy(node => node is StartNodeModel ? 0 : 1)
            .ThenBy(node => node.Position.x);
        foreach (NodeModel root in roots) Visit(root, order, seen);
        return order;
    }

    private static void Visit(NodeModel node, List<NodeModel> order, HashSet<NodeModel> seen)
    {
        if (!seen.Add(node)) return;
        order.Add(node);
        foreach (NodeModel child in Children(node)) Visit(child, order, seen);
    }

    private static float SubtreeWidth(NodeModel root)
    {
        List<NodeModel> nodes = Subtree(root);
        return Mathf.Max(k_ColumnWidth, nodes.Max(node => node.Position.x) - nodes.Min(node => node.Position.x) + k_ColumnWidth);
    }

    private static T Value<T>(BehaviorGraphNodeModel node, string name)
    {
        BehaviorGraphNodeModel.FieldModel field = node.Fields.FirstOrDefault(f => f.FieldName == name);
        object value = field?.LinkedVariable != null ? field.LinkedVariable.ObjectValue : field?.LocalValue?.ObjectValue;
        return value is T typed ? typed : default;
    }

    // The graph's old hours by entry ID: from its file, or, once the open Behavior window has saved the graph without them,
    // from its staged copy or its last commit (node IDs never change).
    private static Dictionary<(ulong, ulong), (int From, int To)> ReadOldHours(string path, out string source)
    {
        (string Name, System.Func<string> Read)[] sources =
        {
            ("its file", () => File.ReadAllText(path)),
            ("its staged copy in git", () => Git($"show \":{path}\"")),
            ("its last commit in git", () => Git($"show \"HEAD:{path}\"")),
        };
        foreach ((string name, System.Func<string> read) in sources)
        {
            string text = read();
            if (string.IsNullOrEmpty(text)) continue;
            Dictionary<(ulong, ulong), (int From, int To)> hours = ParseOldHours(text);
            if (hours.Count == 0) continue;
            source = name;
            return hours;
        }
        source = null;
        return new Dictionary<(ulong, ulong), (int From, int To)>();
    }

    // Null when git isn't available or has no such version.
    private static string Git(string arguments)
    {
        try
        {
            var start = new System.Diagnostics.ProcessStartInfo("git", arguments)
            {
                WorkingDirectory = Directory.GetCurrentDirectory(),
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            };
            using System.Diagnostics.Process process = System.Diagnostics.Process.Start(start);
            string output = process.StandardOutput.ReadToEnd();
            process.WaitForExit();
            return process.ExitCode == 0 ? output : null;
        }
        catch (System.Exception)
        {
            return null;
        }
    }

    // Entry ID → its old hours, for each Schedule Entry that still has an End Hour (0 meant "from the entry above").
    private static Dictionary<(ulong, ulong), (int From, int To)> ParseOldHours(string text)
    {
        var hours = new Dictionary<(ulong, ulong), (int, int)>();
        // Each object in the file has its own managed references, so ids are only looked up within one object.
        foreach (string document in Regex.Split(text, @"^--- !u!", RegexOptions.Multiline))
        {
            var blocks = new Dictionary<string, string>();
            foreach (Match block in Regex.Matches(document, @"^    - rid: (-?\d+)\n(.*?)(?=^    - rid: |\z)", RegexOptions.Multiline | RegexOptions.Singleline))
                blocks[block.Groups[1].Value] = block.Groups[2].Value;

            foreach (string data in blocks.Values)
            {
                if (!data.Contains("m_SerializableType: ScheduleEntryModifier,")) continue;
                Match id = Regex.Match(data, @"ID:\s+m_Value0: (\d+)\s+m_Value1: (\d+)");
                Match fieldList = Regex.Match(data, @"m_FieldValues:\n((?:        - rid: -?\d+\n)*)");
                if (!id.Success || !fieldList.Success) continue;

                int start = 0, end = 0;
                foreach (Match fieldRid in Regex.Matches(fieldList.Groups[1].Value, @"rid: (-?\d+)"))
                {
                    if (!blocks.TryGetValue(fieldRid.Groups[1].Value, out string field)) continue;
                    Match name = Regex.Match(field, @"FieldName: (StartHour|EndHour)\n");
                    Match local = Regex.Match(field, @"LocalValue:\s+rid: (-?\d+)");
                    if (!name.Success || !local.Success || !blocks.TryGetValue(local.Groups[1].Value, out string variable)) continue;
                    Match number = Regex.Match(variable, @"m_Value: (-?\d+)\s*$", RegexOptions.Multiline);
                    if (!number.Success) continue;
                    if (name.Groups[1].Value == "StartHour") start = int.Parse(number.Groups[1].Value);
                    else end = int.Parse(number.Groups[1].Value);
                }
                if (end != 0) hours[(ulong.Parse(id.Groups[1].Value), ulong.Parse(id.Groups[2].Value))] = (start, end);
            }
        }
        return hours;
    }
}
