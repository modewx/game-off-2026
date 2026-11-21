using Unity.Behavior;
using Unity.Behavior.GraphFramework;
using UnityEngine.UIElements;
using AppUITextArea = Unity.AppUI.UI.TextArea;
using AppUITextField = Unity.AppUI.UI.TextField;



[System.Serializable]
[NodeModelInfo(typeof(SayAction)), NodeModelInfo(typeof(SayMultiAction)), NodeModelInfo(typeof(SaysAutoAction))]   //  add this, for custo modes
internal class MultilineActionNodeModel : ActionNodeModel
{
    public MultilineActionNodeModel(NodeInfo nodeInfo) : base(nodeInfo) { }

    // Behavior calls this when a node is duplicated.
    protected MultilineActionNodeModel(MultilineActionNodeModel original, BehaviorAuthoringGraph asset)
        : base(original, asset) { }
}

// Draws these nodes on the canvas like any other action, but shows each string field
// as a short preview ("first line..."). Edit the full text in the Inspector panel.
[NodeUI(typeof(MultilineActionNodeModel))]
internal class MultilineActionNodeUI : ActionNodeUI
{
    const int k_PreviewLength = 24; // characters shown before "..."
    const string k_PreviewName = "MultilinePreview";

    public MultilineActionNodeUI(NodeModel nodeModel) : base(nodeModel)
    {
        UpdatePreviews();
        NodeWrapping.Apply(this);
        SongField.ShowOnlyForSongs(this, link => link);
    }

    // Behavior calls this after every change to the graph (including edits in the Inspector).
    public override void Refresh(bool isDragging)
    {
        base.Refresh(isDragging);
        if (!isDragging)
        {
            UpdatePreviews();
            NodeWrapping.Apply(this);
            SongField.ShowOnlyForSongs(this, link => link);
        }
    }

    private void UpdatePreviews()
    {
        this.Query<BehaviorLinkField<string, AppUITextField>>().ForEach(link =>
        {
            AppUITextField singleLine = link.Field;
            VisualElement fieldContainer = singleLine.parent;

            Label preview = fieldContainer.Q<Label>(k_PreviewName);
            if (preview == null)
            {
                preview = new Label { name = k_PreviewName };
                preview.style.paddingLeft = 4;
                preview.style.paddingRight = 20; // room for the link button
                preview.style.paddingTop = 0;
                preview.style.paddingBottom = 0;
                preview.style.marginTop = 0;
                preview.style.marginBottom = 0;
                fieldContainer.Insert(fieldContainer.IndexOf(singleLine) + 1, preview);
                singleLine.style.display = DisplayStyle.None;

                // Behavior's stylesheet fixes these containers' heights; once the node wraps, the preview spilled out below.
                for (VisualElement element = fieldContainer; element != null && element != link.parent; element = element.parent)
                    element.style.height = StyleKeyword.Auto;
            }

            string text = Model?.GetVariableLink(link.FieldName, typeof(string))?.Value as string;
            preview.text = Shorten(text);
            preview.tooltip = text; // hover to see the whole text
        });
    }

    private static string Shorten(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        int lineEnd = text.IndexOf('\n');
        string firstLine = lineEnd >= 0 ? text.Substring(0, lineEnd) : text;
        bool cut = lineEnd >= 0 || firstLine.Length > k_PreviewLength;
        if (firstLine.Length > k_PreviewLength)
        {
            firstLine = firstLine.Substring(0, k_PreviewLength);
        }
        return cut ? firstLine.TrimEnd() + "..." : firstLine;
    }
}

// Turns every string field of these nodes into a multi-line box in the Inspector panel.
[NodeInspectorUI(typeof(MultilineActionNodeModel))]
internal class MultilineActionNodeInspectorUI : BehaviorGraphNodeInspectorUI
{
    public MultilineActionNodeInspectorUI(NodeModel nodeModel) : base(nodeModel) { }

    protected override void RefreshNodeProperties()
    {
        base.RefreshNodeProperties();

        // Behavior draws string fields with App UI's one-line TextField.
        this.Query<BehaviorLinkField<string, AppUITextField>>().ForEach(link =>
        {
            AppUITextField singleLine = link.Field;
            // Fill the box from the node's saved value, not the hidden one-line field.
            string saved = link.Model.GetVariableLink(link.FieldName, typeof(string))?.Value as string;
            var box = new AppUITextArea(saved ?? singleLine.value)
            {
                autoResize = true, // grows with its text
                // App UI then inserts the newline for Enter itself; left to Unity's text field, Enter crashed the Editor.
                // Only Ctrl+Enter would submit, and nothing listens to that.
                submitOnEnter = true,
                submitModifiers = UnityEngine.EventModifiers.Control,
            };

            // Behavior's stylesheet stops text inside link fields from wrapping; let long lines wrap
            // so the box grows downward instead of sideways. PreWrap, not Normal: Normal drops a trailing
            // newline from the layout, and pressing Enter at the end then crashed Unity's cursor lookup.
            box.Query<TextElement>().ForEach(text => text.style.whiteSpace = WhiteSpace.PreWrap);

            // Typing in the box goes through the original field, which saves it to the node.
            box.RegisterValueChangedCallback(evt => singleLine.value = evt.newValue);

            // Show the multi-line box where the one-line field was.
            VisualElement fieldContainer = singleLine.parent;          // .FieldContainer
            fieldContainer.Insert(fieldContainer.IndexOf(singleLine) + 1, box);
            singleLine.style.display = DisplayStyle.None;

            // Behavior's stylesheet fixes these at 20px tall and centres their content,
            // so a taller box spills over the fields above and below. Let them grow instead.
            VisualElement linkFieldContainer = fieldContainer.parent;  // .LinkFieldContainer
            VisualElement row = link.parent;                           // label + field row
            foreach (VisualElement element in new[] { fieldContainer, linkFieldContainer, link, row })
            {
                element.style.height = StyleKeyword.Auto;
            }
            fieldContainer.style.justifyContent = Justify.FlexStart;
            linkFieldContainer.style.alignItems = Align.FlexStart;
            row.style.alignItems = Align.FlexStart; // keep the label at the top
            row.style.marginBottom = 6;             // extra gap before the next field
        });

        SongField.ShowOnlyForSongs(this, link => link.parent);
    }
}

// Say's Song field only matters when Type is Song. A Type linked to a blackboard variable can be anything, so it stays visible then.
internal static class SongField
{
    public static void ShowOnlyForSongs(VisualElement root, System.Func<BaseLinkField, VisualElement> toHide)
    {
        root.Query<BaseLinkField>().ForEach(link =>
        {
            if (link.FieldName != "Song" || link.Model == null) return;
            IVariableLink type = link.Model.GetVariableLink("Type", typeof(BubbleType));
            bool show = type == null || type.BlackboardVariable != null || type.Value is BubbleType.Song;
            toHide(link).style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
        });
    }
}
