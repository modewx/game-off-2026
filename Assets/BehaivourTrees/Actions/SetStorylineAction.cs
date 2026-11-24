using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "Set Storyline", story: "Set [Who] To storyline [ToStoryline]", category: "Rules", id: "41a1a1b1cc7342699e80979e109483c2")]
public partial class SetStorylineAction : StateAction
{
    [SerializeReference] public BlackboardVariable<Role> Who;
    [SerializeReference] public BlackboardVariable<StorylineAsset> ToStoryline;
    // On: under a Conversation Interaction, applies once the player has heard it and its Say Autos have ended.
    // Off: applies when the graph starts.
    [SerializeReference] public BlackboardVariable<bool> WaitForInteraction = new(true);

    protected override Status OnStart()
    {
        if (State == null)
        {
            LogFailure("The agent has no InternalState.", isError: true);
            return Status.Failure;
        }
        string storyline = ToStoryline.StorylineId();
        if (storyline.Length == 0)
        {
            LogFailure("Set Storyline needs a storyline.", isError: true);
            return Status.Failure;
        }

        var effect = new StateEffect
        {
            who = Who.ValueOrDefault(),
            pattern = new StatePattern { storyline = storyline },
        };
        SetStateAction.Register(this, State.data.characterRole, effect, WaitForInteraction.ValueOrDefault(true));
        return Status.Success;
    }
}
