using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "Set Storyline", story: "Set [Who] storyline to [Storyline]", category: "Rules", id: "41a1a1b1cc7342699e80979e109483c2")]
public partial class SetStorylineAction : StateAction
{
    [SerializeReference] public BlackboardVariable<Role> Who;
    [SerializeReference] public BlackboardVariable<string> Storyline;

    protected override Status OnStart()
    {
        if (State == null)
        {
            LogFailure("The agent has no InternalState.", isError: true);
            return Status.Failure;
        }
        if (string.IsNullOrWhiteSpace(Storyline.ValueOrDefault()))
        {
            LogFailure("Set Storyline needs a storyline.", isError: true);
            return Status.Failure;
        }

        var effect = new StateEffect
        {
            who = Who.ValueOrDefault(),
            pattern = new StatePattern { storyline = Storyline.ValueOrDefault().Trim() },
        };
        SetStateAction.Register(this, State.data.characterRole, effect);
        return Status.Success;
    }
}
