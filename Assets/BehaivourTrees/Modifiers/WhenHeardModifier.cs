using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;

// Like When, for the songs that worked on Who: an On Song of Who's reacted to them, or one of someone else's in the same
// conversation with All Listeners Hear on. Times counts the entries a song worked in, as it can be sung again once the
// NPC follows another entry. No Song: how many different songs worked.
[Serializable, GeneratePropertyBag]
[NodeDescription(name: "When Heard", story: "When [Who] heard [Song] [Compare] [Times] times", category: "Rules", id: "57de40985c33438396b9e19487e9caf6")]
public partial class WhenHeardModifier : ConditionModifier
{
    [SerializeReference] public BlackboardVariable<Role> Who;
    [SerializeReference] public BlackboardVariable<bool> Negate;
    [SerializeReference] public BlackboardVariable<Song> Song;
    [SerializeReference] public BlackboardVariable<NumberCompare> Compare = new(NumberCompare.AtLeast);
    [SerializeReference] public BlackboardVariable<int> Times = new(1);

    public override StateCondition Condition => new()
    {
        who = Who.ValueOrDefault(),
        negate = Negate.ValueOrDefault(),
        heard = new HeardCondition
        {
            song = Song.ValueOrDefault(),
            compare = Compare.ValueOrDefault(NumberCompare.AtLeast),
            times = Times.ValueOrDefault(1),
        },
    };

    protected override Status OnStart()
    {
        if (Who.ValueOrDefault() != Role.Default && !NpcWorld.Instance.Has(Who.ValueOrDefault()))
            LogFailure($"When Heard: no NPC has the role {Who.ValueOrDefault()}.");
        return base.OnStart();
    }
}
