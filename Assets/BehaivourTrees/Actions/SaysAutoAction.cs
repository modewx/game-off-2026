using System;
using System.Collections.Generic;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using Action = Unity.Behavior.Action;

// Chatter said by the NPC's AutomaticChatter outside conversations, e.g. while walking. Not added to any conversation.
// Under a Schedule Entry it's only used while the NPC follows that entry; under When, while the conditions hold.
// Under On Song it's said when the NPC hears the song. Mode says how it joins what the NPC is saying then: when it hears
// the song, or anywhere else when its entry begins.
// Under a Conversation Interaction, the Set nodes there wait for it to end, as Wait Timeout says, unless it says its lines forever.
// With no Lines and Mode Replace, it says nothing: it only makes its entry, when the entry has no chatter, cut the previous chatter.
[Serializable, GeneratePropertyBag]
[NodeDescription(name: "Say Auto", story: "automatically says [Lines]", category: "Action", id: "3f9a62fafe0f4d1f9dba6041d5b1babb")]
public partial class SaysAutoAction : Action, IUsesConversationInteraction
{
    // Who says it; Default is the NPC this graph runs on. The conditions above still apply to that NPC.
    [SerializeReference] public BlackboardVariable<Role> Role = new(global::Role.Default);
    // One phrase per line, said in turn. End one with |seconds (e.g. "Hello there|1.5") to show it that long instead of Seconds Per Line.
    // A line with only |seconds (e.g. "|4.0") is a pause before the next line.
    [SerializeReference] public BlackboardVariable<string> Lines;
    [SerializeReference] public BlackboardVariable<float> SecondsPerLine = new(3f);
    // Pause before each loop after the first; 0 starts again straight away.
    [SerializeReference] public BlackboardVariable<float> SecondsTillLoop = new(0f);
    // Times the lines are said through; -1 says them forever.
    [SerializeReference] public BlackboardVariable<int> LoopTimes = new(1);
    // On: the first line waits until the NPC is in the camera's view.
    [SerializeReference] public BlackboardVariable<bool> PlayWhenFirstOnScreen = new(false);
    // Reply: said first, then what the NPC was saying carries on (the previous entry's chatter only to the end of its pass).
    // Replace: what the NPC was saying stops.
    // Insert After: what the NPC was saying finishes first (the previous entry's chatter only its pass).
    // Under On Song, Replace and Insert After last while the NPC follows the entry it's on once the song's effects apply.
    // An entry with no chatter acts as Insert After.
    [SerializeReference] public BlackboardVariable<AutoSayMode> Mode = new(AutoSayMode.Reply);
    // Under a Conversation Interaction: how long the Set nodes there wait for it once the conversation is heard.
    // -1: until its last line. 0: they don't wait for it. Above 0: at most that many seconds.
    [SerializeReference] public BlackboardVariable<float> WaitTimeout = new(-1f);

    private ConversationInteractionModifier m_ConversationInteraction;

    public ConversationInteractionModifier GetConversationInteraction() => m_ConversationInteraction;

    public void SetConversationInteraction(ConversationInteractionModifier interaction) => m_ConversationInteraction = interaction;

    protected override Status OnStart()
    {
        if (!GameObject.TryGetComponent(out NpcSchedule schedule))
        {
            LogFailure("Auto Says needs an NpcSchedule on the agent.", isError: true);
            return Status.Failure;
        }

        var lines = new List<AutomaticLine>();
        foreach (string text in (Lines.ValueOrDefault() ?? string.Empty).Split('\n'))
        {
            if (string.IsNullOrWhiteSpace(text)) continue;
            (string said, float seconds) = LineTiming.Parse(text.Trim(), SecondsPerLine.ValueOrDefault(3f));
            lines.Add(new AutomaticLine { text = said, seconds = seconds });
        }
        OnSongModifier onSong = NodeContext.FindAbove<OnSongModifier>(this);
        AutoSayMode mode = Mode.ValueOrDefault();
        if (lines.Count == 0 && (onSong != null || mode != AutoSayMode.Replace))
        {
            LogFailure(onSong != null ? "Auto Says has no lines." : "Auto Says has no lines and its Mode isn't Replace, so it does nothing.");
            return Status.Success;
        }

        var conditions = NodeContext.AllAbove<WhenModifier>(this).ConvertAll(w => w.Condition);
        ScheduleEntryModifier entry = NodeContext.FindAbove<ScheduleEntryModifier>(this);
        if (entry != null) conditions.Add(entry.WhileFollowing);

        var phase = new AutomaticConversation
        {
            interval = SecondsTillLoop.ValueOrDefault(),
            lines = lines,
            loopTimes = LoopTimes.ValueOrDefault(-1),
            playWhenFirstOnScreen = PlayWhenFirstOnScreen.ValueOrDefault(),
            mode = mode,
            interruptsPrevious = mode == AutoSayMode.Replace,
        };

        global::Role speaker = Role.ValueOrDefault();
        if (speaker == global::Role.Default) speaker = schedule.role;

        if (onSong != null)
        {
            NpcWorld.Instance.AddSongChatter(new SongChatter
            {
                owner = schedule.role,
                speaker = speaker,
                song = onSong.Song.ValueOrDefault(),
                conditions = conditions,
                phase = phase,
                mode = mode,
            });
            return Status.Success;
        }

        // The chatter's conditions are checked for the speaker, so Default has to name this NPC.
        conditions = conditions.ConvertAll(c =>
        {
            if (c.who == global::Role.Default) c.who = schedule.role;
            return c;
        });
        var chatter = new Chatter { owner = speaker, conditions = conditions, phase = phase };
        NpcWorld.Instance.AddChatter(chatter);
        float timeout = WaitTimeout.ValueOrDefault(-1f);
        if (m_ConversationInteraction != null && !chatter.FlagOnly && phase.loopTimes > 0 && timeout != 0f)
            m_ConversationInteraction.AddChatterWait(new ChatterWait { chatter = chatter, timeout = timeout });
        return Status.Success;
    }
}
