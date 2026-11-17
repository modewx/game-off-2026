using Unity.Behavior.GraphFramework;
using UnityEditor;
using TextArea = Unity.AppUI.UI.TextArea;

// Draws string blackboard variables as a multi-line box instead of a one-line field.
internal class MultilineStringVariableElement : TypedVariableElement<string, TextArea>
{
    public MultilineStringVariableElement(BlackboardView view, VariableModel variableModel, bool isEditable)
        : base(view, variableModel, isEditable)
    {
        m_Field.autoResize = true; // the box grows with the text
    }
}

// Behavior already registers a one-line box for strings; replace it every time the editor loads.
[InitializeOnLoad]
internal static class MultilineBlackboardStringRegistration
{
    static MultilineBlackboardStringRegistration()
    {
        // Use this overload: the generic RegisterVariableModelUI<,>() in Behavior 1.0.17 registers the wrong type.
        NodeRegistry.RegisterVariableModelUI(typeof(TypedVariableModel<string>), typeof(MultilineStringVariableElement));
    }
}