using System.Collections.Generic;
using System.Linq;
using Unity.Behavior;
using static RuleGraphBuilder;

// The Red Baron's arrival and the Devil's scenes. The Devil keeps its state across cycles, so its storyline is the
// chapter, and its One Shot scenes play once in the whole game. Each scene starts by itself once its conditions hold and
// the player is free, wherever everyone is.
internal static partial class StoryGraphBuilder
{
    private static void DevilStory()
    {
        // The Red Baron walks in and speaks, then the Devil is the one standing there.
        Hidden(Baron, P1, End, "RB_Gone", DevilSpot, null);
        AddEntry(Baron, P1, End, "RB_Approach", DevilSpot, If(InChapter(0), No(Devil, BaronRevealed)), true, SouthEntrance,
            new[] { Scene(Baron, P1, End, null, "T01_Baron", new[] { "T01-1", "T01-2" }, 0f, Set(Devil, BaronRevealed)) });

        AddEntry(Devil, P1, End, "Dev_Default", null, null, false, PlayerSpot,
            new[] { Node<SetInitialStateAction>(Fields(("ToStoryline", Chapter[0]))) });
        Entry(Devil, P1, End, "Dev_Intro", DevilSpot,
            If(InChapter(0), Yes(Devil, BaronRevealed), No(Devil, IntroDone)));

        // Tutorial
        Moment(P1, End, "T01", If(InChapter(0), Yes(Devil, BaronRevealed)),
            new[] { "T01-3", "T01-4", "T01-5" }, Set(Devil, IntroDone));
        Moment(P1, End, "T03", If(InChapter(0), Yes(Devil, IntroDone), AtLeast(Knight, Confession, 1)),
            new[] { "T03-1", "T03-2" });
        Moment(P1, End, "DS1", If(InChapter(0), Yes(Knight, ToldOff)),
            new[] { "DS1-1", "DS1-2" }, SetChapter(1), Restart());

        // Chapter 1, Clergy Blues
        Moment(P1, P2, "PR1", If(InChapter(1)), new[] { "PR1-1" });
        Moment(P5, End, "DS2", If(InChapter(1), Yes(Devil, PriestSolved), Yes(Queen, SentHome)),
            new[] { "DS2-1", "DS2-S1", "DS2-S2", "DS2-S3", "DS2-2" }, SetChapter(2), Restart());

        // Chapter 2, Royal Affair
        Moment(P3, P5, "DS3", If(InChapter(2), Yes(Queen, Confessed)), new[] { "DS3-1", "DS3-2", "DS3-J" });
        Moment(P5, End, "DS4", If(InChapter(2), Yes(Knight, DeathAnnounced)),
            new[] { "DS4-1", "DS4-J", "DS4-2" }, SetChapter(3), Restart());

        // Chapter 3, Communist King
        Moment(P1, P2, "PR2", If(InChapter(3)), new[] { "PR2-1" });
        Moment(P5, End, "CK06", If(InChapter(3), Yes(King, SpeechGood)), new[] { "CK06-1" }, SetChapter(4));

        // The day starts over when it's over, until the story is won. An Hour from the day's end holds once the clock
        // shows no more hours.
        Rule(Devil, End, End + 1, If(NotChapter(4)), Cue(Restart()));
    }

    // A Devil scene: played when its conditions start to hold during these hours. The Sets apply once it's been heard.
    private static void Moment(int from, int to, string id, Condition[] when, string[] ids, params Spec[] sets)
    {
        IEnumerable<Spec> lines = Pick(ids).Select(line => SayLine(Devil, line));
        Rule(Devil, from, to, when, Cue(Node<DevilConversationInteractionModifier>(
            Fields(("ConversationId", id), ("AutoStarts", true), ("Repeat", ConversationRepeat.OneShot)),
            lines.Concat(sets).ToArray())));
    }

    // A reset cycle: the day starts again, keeping the songs, the journal and the Devil's progress.
    private static Spec Restart() =>
        Node<ResetCycleAction>(Fields(("KeepsDevilProgress", true), ("KeepsJournalProgress", true)));
}
