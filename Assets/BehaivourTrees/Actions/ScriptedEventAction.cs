using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;

// Starts a Scripted Event when a Set State there would apply: under On Song or On Player when it fires, under a Conversation
// Interaction once it's heard, anywhere else as the graph builds (each cycle) if the Whens above match.
[Serializable, GeneratePropertyBag]
[NodeDescription(name: "Scripted Event", story: "Run [Event]", category: "Rules", id: "601a060d61314295871b7fa9fa4a39c6")]
public partial class ScriptedEventAction : StateAction
{
    [SerializeReference] public BlackboardVariable<ScriptedEvent> Event;
    // On: under a Conversation Interaction, starts once the player has heard it and its Say Autos have ended.
    [SerializeReference] public BlackboardVariable<bool> WaitForInteraction = new(true);

    protected override Status OnStart()
    {
        if (Event.ValueOrDefault() == null)
        {
            LogFailure("Scripted Event needs an Event.", isError: true);
            return Status.Failure;
        }
        if (State == null)
        {
            LogFailure("The agent has no InternalState.", isError: true);
            return Status.Failure;
        }
        var effect = new StateEffect { scriptedEvent = Event.ValueOrDefault() };
        SetStateAction.Register(this, State.data.characterRole, effect, WaitForInteraction.ValueOrDefault(true));
        return Status.Success;
    }
}
