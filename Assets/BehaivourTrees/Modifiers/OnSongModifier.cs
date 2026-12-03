using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;

// Runs its children in order like a Sequence; each reaction under it answers the song.
[Serializable, GeneratePropertyBag]
[NodeDescription(name: "On Song", story: "On hearing [Song]", category: "Rules", id: "afa4467a4dc14e3a8de679bc720f1293")]
public partial class OnSongModifier : InOrderComposite
{
    [SerializeReference] public BlackboardVariable<Song> Song;
    // On: the last line of the Conversation Interaction above becomes a CanReply line, so E opens the song menu on it.
    [SerializeReference] public BlackboardVariable<bool> MakeLastLineCanReply = new(true);
    // On: when it reacts to a song sung to the whole conversation (the runner's Joint Listening), everyone in the
    // conversation counts the song as heard for When Heard. Off: only this NPC does.
    [SerializeReference] public BlackboardVariable<bool> AllListenersHear = new(true);
    // On: the wrong song. Its reactions still play, but the song didn't work: it costs the player coherence and isn't
    // heard, so When Heard doesn't count it and it can be sung again.
    [SerializeReference] public BlackboardVariable<bool> LoseCoherence = new(false);

    internal bool EveryoneHears => AllListenersHear.ValueOrDefault(true);
    internal bool LosesCoherence => LoseCoherence.ValueOrDefault();

    protected override Status OnStart()
    {
        if (Song.ValueOrDefault() == null)
        {
            LogFailure("On Song needs a Song.", isError: true);
            return Status.Failure;
        }
        if (MakeLastLineCanReply.ValueOrDefault())
        {
            ConversationInteractionModifier interaction = NodeContext.FindAbove<ConversationInteractionModifier>(this);
            if (interaction != null) interaction.MakeLastLineCanReply();
            else LogFailure("On Song has Make Last Line Can Reply on, but no Conversation Interaction above it.");
        }
        return RunChildren();
    }
}
