using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using Action = Unity.Behavior.Action;

// The song shows greyed out in the song menu for this NPC while every When above it matches.
[Serializable, GeneratePropertyBag]
[NodeDescription(name: "Invalidate Song", story: "Invalidate [Song]", category: "Rules", id: "e91572d8f2514844bcdbd5e925296751")]
public partial class InvalidateSongAction : Action
{
    [SerializeReference] public BlackboardVariable<Song> Song;

    protected override Status OnStart()
    {
        if (Song.ValueOrDefault() == null)
        {
            LogFailure("Invalidate Song needs a Song.", isError: true);
            return Status.Failure;
        }
        if (!GameObject.TryGetComponent(out NpcSchedule schedule))
        {
            LogFailure("Invalidate Song needs an NpcSchedule on the agent.", isError: true);
            return Status.Failure;
        }
        if (NodeContext.FindAbove<OnSongModifier>(this) != null)
        {
            LogFailure("Invalidate Song ignores On Song: it's active whenever the Whens above it match.");
        }

        var conditions = NodeContext.AllAbove<WhenModifier>(this).ConvertAll(w => w.Condition);
        ScheduleEntryModifier entry = NodeContext.FindAbove<ScheduleEntryModifier>(this);
        if (entry != null) conditions.Add(entry.WhileFollowing);
        NpcWorld.Instance.AddInvalidSong(new InvalidSong { owner = schedule.role, song = Song.ValueOrDefault(), conditions = conditions });
        return Status.Success;
    }
}
