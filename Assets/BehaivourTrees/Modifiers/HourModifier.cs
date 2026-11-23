using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;

// The hours of every Schedule Entry below it, from From up to (not including) To. Runs its children in order,
// like a Sequence, so it can hold several For Roles with their entries.
[Serializable, GeneratePropertyBag]
[NodeDescription(name: "Hour", story: "From [From] to [To]", category: "Rules", id: "713d8f1aafc94f09979c12917a654e3d")]
public partial class HourModifier : InOrderComposite
{
    [SerializeReference] public BlackboardVariable<int> From;
    [SerializeReference] public BlackboardVariable<int> To;

    internal int StartHour => From.ValueOrDefault();
    internal int EndHour => To.ValueOrDefault();

    protected override Status OnStart()
    {
        if (EndHour <= StartHour)
            LogFailure($"Hour: To ({EndHour}) has to be after From ({StartHour}), so the Schedule Entries below never apply.");
        return RunChildren();
    }
}
