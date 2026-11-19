using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "Set State", story: "Set [Who] state", category: "Rules", id: "e5dab6cb1c0c49bebaf69d5dcd244aef")]
public partial class SetStateAction : StateAction
{
    [SerializeReference] public BlackboardVariable<Role> Who;
    // Fields left at NoValue or empty aren't changed.
    [SerializeReference] public BlackboardVariable<EmotionalState> Emotion;
    [SerializeReference] public BlackboardVariable<OptionalBool> ShifgrethorBroken;
    [SerializeReference] public BlackboardVariable<StorylineAsset> ToStoryline;

    protected override Status OnStart()
    {
        if (State == null)
        {
            LogFailure("The agent has no InternalState.", isError: true);
            return Status.Failure;
        }

        var effect = new StateEffect
        {
            who = Who.ValueOrDefault(),
            pattern = new StatePattern
            {
                emotion = Emotion.ValueOrDefault(),
                shifgrethorBroken = ShifgrethorBroken.ValueOrDefault(),
                storyline = ToStoryline.StorylineId(),
            },
        };
        if (effect.pattern.Count == 0) LogFailure("Set State has no values set, so it changes nothing.");

        Register(this, State.data.characterRole, effect);
        return Status.Success;
    }

    // Under On Song it becomes a reaction to that song; anywhere else it sets the starting state now.
    internal static void Register(Node node, Role owner, StateEffect effect)
    {
        var conditions = NodeContext.AllAbove<WhenModifier>(node).ConvertAll(w => w.Condition);
        OnSongModifier onSong = NodeContext.FindAbove<OnSongModifier>(node);
        if (onSong == null)
        {
            if (NpcWorld.Instance.Holds(owner, conditions)) NpcWorld.Instance.Apply(owner, effect);
            return;
        }

        // On Song inside a conversation (or entry) only reacts while the NPC follows that entry.
        ScheduleEntryModifier entry = NodeContext.FindAbove<ScheduleEntryModifier>(onSong);
        if (entry != null) conditions.Add(entry.WhileFollowing);
        NpcWorld.Instance.AddSongEffect(new SongEffect { owner = owner, song = onSong.Song.ValueOrDefault(), conditions = conditions, effect = effect });
    }
}
