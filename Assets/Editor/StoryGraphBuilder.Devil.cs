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
        // The Red Baron walks over from the hall to greet the jester at the entrance and speaks, then the Devil is the
        // one standing there.
        Hidden(Baron, P1, End, "RB_Gone", DevilSpot, null);
        AddEntry(Baron, P1, End, "RB_Approach", DevilSpot, If(InChapter(0), No(Devil, BaronRevealed)), true, CarpetCenter,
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

        DevilGuidance();

        // The day starts over when it's over, until the story is won. An Hour from the day's end holds once the clock
        // shows no more hours.
        Rule(Devil, End, End + 1, If(NotChapter(4)), Cue(Restart()));
    }

    // What keeps the player moving: how to play, and where to go next. A tip is said once in the game; a reminder each
    // time its conditions start to hold again, e.g. once a day when its hours begin. The lines are the rows under
    // "Devil guidance" in the Writing Script; tips said inside a talk are rows under the line they follow there.
    private static void DevilGuidance()
    {
        // Holds from the start of each day until the Queen has had her first words, some seconds in.
        Condition dayStart = FactIs(King, AudienceStep, 0);
        // The chapters with a sober King to arrange: Royal Affair and Communist King.
        Condition[] later = If(NotChapter(0), NotChapter(1), NotChapter(4));
        Condition[] Later(params Condition[] more) => later.Concat(more).ToArray();

        // Tutorial
        Tip(P1, End, If(InChapter(0), FactIs(Knight, Confession, 2)), "DT01-1");
        Tip(P1, End, If(InChapter(0), AtLeast(Knight, Confession, 3), Has(Girlfriend), NotHeard(Princess, Girlfriend)),
            "DT02-1", "DT02-2");
        Remind(P1, End, If(InChapter(0), AtLeast(Knight, Confession, 3), Lacks(Girlfriend)), "DT03-1");
        Remind(P2, End, If(InChapter(0), Yes(Devil, IntroDone), FactIs(Knight, Confession, 0)), "DT04-1");

        // Rewinding and the song menu. The coherence tips count on the song menu starting with 3.
        Tip(P1, End, If(NotChapter(0), NotChapter(4), WhenPlayer(s_Missed, NumberCompare.AtLeast, 1f)), "DG01-1");
        Tip(P1, End, If(NotChapter(4), WhenPlayer(s_Coherence, NumberCompare.Below, 3f)), "DG02-1");
        Remind(P1, End, If(NotChapter(4), WhenPlayer(s_Coherence, NumberCompare.Below, 2f)), "DG03-1");

        // Chapter 1, Clergy Blues: what to do with each song as it's learned, and when to be where.
        Tip(P1, End, If(InChapter(1), Has(Approved), Lacks(ChurchMoney)), "H101-1");
        Tip(P1, End, If(InChapter(1), Has(NoMoney), NotHeard(Duchess, NoMoney)), "H102-1");
        Tip(P1, End, If(InChapter(1), Has(ChurchMoney), NotHeard(Duchess, NoMoney)), "H103-1");
        Remind(P1, End, If(InChapter(1), Heard(Duchess, NoMoney), Lacks(ChurchMoney)), "H104-1");
        Remind(P1, P5, If(InChapter(1), Heard(Duchess, NoMoney), Has(ChurchMoney), No(Devil, PriestSolved)), "H105-1");
        Tip(P1, End, If(InChapter(1), Yes(Devil, PriestSolved)), "H106-1");
        Remind(P1, P2, If(InChapter(1), dayStart, Has(Approved), Lacks(ChurchMoney)), "H111-1");
        Remind(P1, P2, If(InChapter(1), dayStart, Has(ChurchMoney), No(Devil, PriestSolved)), "H112-1");
        Remind(P2, P3, If(InChapter(1), Lacks(NoMoney)), "H121-1");
        Remind(P4, P5, If(InChapter(1), Heard(Duchess, NoMoney), Has(ChurchMoney), No(Devil, PriestSolved)), "H141-1");
        Remind(P5, End, If(InChapter(1), No(Devil, PriestSolved)), "H151-1");

        // Chapters 2 and 3: Forgiveness+ early, the lovers at seven, and in chapter 3 the door at eight.
        Remind(P1, P2, If(InChapter(2), dayStart), "H201-1");
        Remind(P1, P3, Later(Yes(Commander, Distracted), No(Queen, Confessed)), "H202-1");
        Remind(P2, P4, Later(Heard(Commander, Forgiveness), No(Commander, Distracted)), "H203-1");
        Remind(P3, P4, Later(Yes(Commander, Distracted), No(Queen, Confessed)), "H204-1");
        Remind(P3, P4, Later(No(Commander, Distracted), NotHeard(Commander, Forgiveness), No(Queen, Confessed)), "H205-1");
        Tip(P1, End, If(InChapter(3), Yes(Devil, PlotKnown)), "H301-1");
        Remind(P4, P5, If(InChapter(3), Yes(Queen, Confessed), NotHeard(Inquisitor, OnYourSide)), "H302-1");
        Remind(P4, P5, If(InChapter(3), No(Queen, Confessed), NotHeard(Inquisitor, OnYourSide)), "H303-1");
        Remind(P4, End, If(InChapter(3), Yes(Queen, Confessed), Heard(Inquisitor, OnYourSide)), "H304-1");
    }

    // A Devil scene: played when its conditions start to hold during these hours. The Sets apply once it's been heard.
    private static void Moment(int from, int to, string id, Condition[] when, string[] ids, params Spec[] sets) =>
        Speak(from, to, id, ConversationRepeat.OneShot, when, ids, sets);

    // Said once in the whole game.
    private static void Tip(int from, int to, Condition[] when, params string[] ids) =>
        Speak(from, to, ids[0].Split('-')[0], ConversationRepeat.OneShot, when, ids);

    // Said again each time its conditions start to hold.
    private static void Remind(int from, int to, Condition[] when, params string[] ids) =>
        Speak(from, to, ids[0].Split('-')[0], ConversationRepeat.Looping, when, ids);

    private static void Speak(int from, int to, string id, ConversationRepeat repeat, Condition[] when, string[] ids,
        params Spec[] sets)
    {
        IEnumerable<Spec> lines = Pick(ids).Select(line => SayLine(Devil, line));
        Rule(Devil, from, to, when, Cue(Node<DevilConversationInteractionModifier>(
            Fields(("ConversationId", id), ("AutoStarts", true), ("Repeat", repeat)), lines.Concat(sets).ToArray())));
    }

    // A reset cycle: the day starts again, keeping the songs, the journal and the Devil's progress.
    private static Spec Restart() =>
        Node<ResetCycleAction>(Fields(("KeepsDevilProgress", true), ("KeepsJournalProgress", true)));
}
