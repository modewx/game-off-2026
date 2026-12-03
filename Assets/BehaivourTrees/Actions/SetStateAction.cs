using System;
using System.Collections.Generic;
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
    [SerializeReference] public BlackboardVariable<DrunkLevel> Drunk;
    [SerializeReference] public BlackboardVariable<Activity> Activity;
    [SerializeReference] public BlackboardVariable<BodyType> BodyType;
    [SerializeReference] public BlackboardVariable<OptionalBool> ShifgrethorBroken;
    [SerializeReference] public BlackboardVariable<StorylineAsset> ToStoryline;
    // Sets Who's value of this Fact to Fact Value (a Bool: 1 true, 0 false). Empty: no Fact is set.
    [SerializeReference] public BlackboardVariable<FactAsset> Fact;
    [SerializeReference] public BlackboardVariable<float> FactValue = new(1f);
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

        var effect = new StateEffect
        {
            who = Who.ValueOrDefault(),
            pattern = new StatePattern
            {
                emotion = Emotion.ValueOrDefault(),
                drunk = Drunk.ValueOrDefault(),
                activity = Activity.ValueOrDefault(),
                bodyType = BodyType.ValueOrDefault(),
                shifgrethorBroken = ShifgrethorBroken.ValueOrDefault(),
                storyline = ToStoryline.StorylineId(),
                fact = Fact.ValueOrDefault(),
                factValue = FactValue.ValueOrDefault(),
            },
        };
        if (effect.pattern.Count == 0) LogFailure("Set State has no values set, so it changes nothing.");
        FactAsset fact = effect.pattern.fact;
        if (fact != null && !fact.Fits(effect.pattern.factValue))
            LogFailure($"Set State: Fact {fact.Id} is a {fact.Type}, but Fact Value is {effect.pattern.factValue}.");

        Register(this, State.data.characterRole, effect, WaitForInteraction.ValueOrDefault(true));
        return Status.Success;
    }

    // Under On Song it becomes a reaction to that song, under On Player to the player; under a Conversation Interaction it
    // waits for that interaction (unless waitForInteraction is off), also one an On Player plays; anywhere else it sets the
    // starting state now.
    internal static void Register(Node node, Role owner, StateEffect effect, bool waitForInteraction)
    {
        var conditions = NodeContext.ConditionsAbove(node);
        OnSongModifier onSong = NodeContext.FindAbove<OnSongModifier>(node);
        OnPlayerModifier onPlayer = onSong == null ? NodeContext.FindAbove<OnPlayerModifier>(node) : null;
        ConversationInteractionModifier interaction = waitForInteraction ? NodeContext.FindAbove<ConversationInteractionModifier>(node) : null;
        if (onPlayer != null && interaction != null && NodeContext.AllAbove<Node>(interaction).Contains(onPlayer)) onPlayer = null;
        bool delayed = onSong == null && onPlayer == null && interaction != null;
        float wait = NodeContext.WaitAbove(node, typeof(ConversationInteractionModifier), typeof(OnSongModifier), typeof(OnPlayerModifier)).seconds;
        if (wait > 0f && !delayed) Debug.LogWarning($"The Wait above {node.GetType().Name} does nothing: it only holds back a Set under a Conversation Interaction.");
        if (onSong == null && onPlayer == null)
        {
            if (delayed) interaction.AddDelayedEffect(new DelayedEffect { conditions = conditions, effect = effect, seconds = wait });
            else if (NpcWorld.Instance.Holds(owner, conditions)) NpcWorld.Instance.Apply(owner, effect);
            return;
        }
        if (onPlayer != null)
        {
            List<StateCondition> triggerConditions = onPlayer.TriggerConditions(node, out int startHour, out int endHour);
            NpcWorld.Instance.AddPlayerTrigger(new PlayerTrigger
            {
                owner = owner, conditions = triggerConditions, startHour = startHour, endHour = endHour, effect = effect,
            });
            return;
        }

        // On Song inside a conversation (or entry) only reacts while the NPC follows that entry.
        ScheduleEntryModifier entry = NodeContext.FindAbove<ScheduleEntryModifier>(onSong);
        if (entry != null) conditions.Add(entry.WhileFollowing);
        NpcWorld.Instance.AddSongEffect(new SongEffect
        {
            owner = owner, song = onSong.Song.ValueOrDefault(), conditions = conditions, effect = effect, everyoneHears = onSong.EveryoneHears,
            losesCoherence = onSong.LosesCoherence,
            conversation = NodeContext.FindAbove<ConversationInteractionModifier>(onSong)?.GetConversation(),
        });
    }
}
