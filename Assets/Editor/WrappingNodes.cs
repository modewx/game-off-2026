using System.Collections.Generic;
using System.Linq;
using Unity.Behavior.GraphFramework;
using UnityEditor;
using UnityEngine.UIElements;

// Lays out node text in Behavior graph windows one "word [field]" pair per line, e.g. "requires [Storyline]".
// Each node then sizes itself to its widest line. It only changes the open windows; graphs are unchanged.
[InitializeOnLoad]
internal static class NodeWrapping
{
    private const double k_IntervalSeconds = 0.25;
    private const string k_Line = "rule-line";

    private static double s_NextCheck;

    static NodeWrapping() => EditorApplication.update += Update;

    // Behavior's graph window type is internal to its editor assembly, so it's matched by name.
    private static void Update()
    {
        if (EditorApplication.timeSinceStartup < s_NextCheck) return;
        s_NextCheck = EditorApplication.timeSinceStartup + k_IntervalSeconds;

        foreach (EditorWindow window in new[] { EditorWindow.mouseOverWindow, EditorWindow.focusedWindow })
        {
            if (window != null && window.GetType().Name == "BehaviorWindow")
                window.rootVisualElement.Query<NodeUI>().ForEach(Apply);
        }
    }

    // Behavior recreates the row's labels and fields when the node changes, which removes the lines.
    // Moving fields into lines is safe: Behavior links them right after creating them and finds them by query later.
    public static void Apply(VisualElement node)
    {
        node.Query(className: "Behavior-Reflection").ForEach(row =>
        {
            if (row.childCount > 0 && !row[0].ClassListContains(k_Line)) SplitIntoLines(node, row);
        });
    }

    // A line ends at a field that follows a word, so "[Npc] Says [Line]" stays together;
    // words after the last field stay on the last line.
    private static void SplitIntoLines(VisualElement node, VisualElement row)
    {
        List<VisualElement> parts = row.Children().ToList();
        int lastField = parts.FindLastIndex(part => part is not Label);
        if (lastField < 0) return;

        row.style.flexDirection = FlexDirection.Column;
        row.style.alignItems = Align.Center;

        // Behavior's stylesheet fixes these containers' heights, which would let extra lines spill out of the node.
        // hierarchy.parent, because parent skips to the node for elements added through its content container.
        for (VisualElement parent = row.hierarchy.parent; parent != null && parent != node; parent = parent.hierarchy.parent)
            parent.style.height = StyleKeyword.Auto;

        VisualElement line = null;
        bool hasWord = false;
        for (int i = 0; i < parts.Count; i++)
        {
            if (line == null)
            {
                line = NewLine();
                row.Add(line);
                hasWord = false;
            }
            line.Add(parts[i]);

            if (parts[i] is Label) hasWord = true;
            else if (hasWord && i < lastField) line = null;
        }
    }

    private static VisualElement NewLine()
    {
        var line = new VisualElement();
        line.AddToClassList(k_Line);
        line.style.flexDirection = FlexDirection.Row;
        line.style.alignItems = Align.Center;
        line.style.flexShrink = 0;
        return line;
    }
}
