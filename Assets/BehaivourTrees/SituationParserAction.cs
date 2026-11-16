

using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "SituationParserAction", story: "Parses Text and Plays Conversation Event", category: "Action", id: "c42710d1391bb3d336632b2246e4995a")]
public partial class SituationParserAction : Action
{
    [SerializeReference]
    public BlackboardVariable<string> TargetString;

    [TextArea(4, 12)]
    public string TextContent = "Enter your multi-line text here...";

    protected override Status OnStart()
    {
        if (TargetString != null)
        {
            TargetString.Value = TextContent;
        }
        return Status.Success;
    }
}

