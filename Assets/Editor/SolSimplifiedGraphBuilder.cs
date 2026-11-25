using Unity.Behavior;
using UnityEditor;
using UnityEngine;
using static RuleGraphBuilder;

// SimpleBranchingGraph_sol as of 24 Nov 2026, with the same lines, rewritten with Heard Song and Priority:
// - The Commander's own storyline Commander_Lost_It replaces Priest_2_songs_and_heartbroken.
// - The Priest's 9-10 entries that only swapped lines when the Commander lost it are one entry each, with When lines.
// - Radioactive no longer moves the Priest to Testy_Storyline: When Heard picks that entry, so he keeps his storyline.
internal static class SolSimplifiedGraphBuilder
{
    private const string k_Path = "Assets/RuleGraphs/SimpleBranchingGraph_sol_simplified.asset";
    private const string k_Songs = "Assets/Data/Songs";
    private const string k_Conversations = "Assets/Data/Conversations";
    private const string k_Phase0 = "Phase_0_Default";
    private const string k_PriestMoved = "Phase_1_Priest_Moved";
    private const string k_PriestTwoSongs = "Priest_2_songs";
    private const string k_CommanderHeartbroken = "Phase_1_Chancellor_Heartbroken";
    private const string k_CommanderLostIt = "Commander_Lost_It";

    [MenuItem("Tools/Rules/Rebuild Sol Simplified Graph")]
    private static void Rebuild()
    {
        Song pistear = Load<Song>(k_Songs, "Pistear"), duele = Load<Song>(k_Songs, "Duele el amor sin ti");
        Song song2 = Load<Song>(k_Songs, "Song 2"), radioactive = Load<Song>(k_Songs, "Radioactive");
        Conversation knight = Load<Conversation>(k_Conversations, "Kinight_Chancellor_Default_9-10");
        Conversation testy = Load<Conversation>(k_Conversations, "Testy_test2");
        Conversation testy2 = Load<Conversation>(k_Conversations, "Testy_storyline_2");
        if (pistear == null || duele == null || song2 == null || radioactive == null || knight == null || testy == null || testy2 == null) return;

        BehaviorAuthoringGraph graph = RuleGraphBuilder.Rebuild(k_Path, Node<SequenceComposite>(
            EightToNine(pistear, duele, song2),
            NineToTen(pistear, song2, knight),
            TenToEleven(song2, radioactive, testy, testy2),
            Node<RepeaterModifier>(
                Node<ExecuteScheduleAction>(Fields(("UseNavmeshAgentRadiusToDetermineArrive", true))))));

        ScheduleEntryIdSync.Apply(graph);
        graph.SetAssetDirty();
        graph.BuildRuntimeGraph();
        AssetDatabase.SaveAssetIfDirty(graph);
        Debug.Log($"Sol simplified graph rebuilt at {k_Path}.", graph);
    }

    private static Spec EightToNine(Song pistear, Song duele, Song song2) =>
        Hour(8, 9,
            Node<ForRoleModifier>(Fields(("Role", Role.Priest)),
                Entry(null, null, "Throne_King_Front", 0,
                    Interaction("Priest_Default",
                        SaysAuto("I'm coming|1.0\n<fade><size=65%>these mexicans</size></fade>|3.4\nTo my spot|1.0\nMy <slideh>RIGHTFUL</slideh> spot|2.2\n<size=88%>Next to the thronee</size>|1.3\nlike those nights|1.1\n|0.6\n<pend>Miss those nights</pend>|2.5", 3f, 1, true),
                        Say("Another quiet day at court.\nI wish someone sang me a song|2.3\n...|0.6\nSomething <wave>fresh|3.3\nNot in the <fade>banned</fade> list", 2f, true),
                        OnSong(pistear, true, SetStoryline(Role.Default, k_PriestMoved)),
                        OnSong(duele, true,
                            SetStoryline(Role.Default, k_PriestMoved),
                            SetStoryline(Role.Commander, k_CommanderHeartbroken),
                            SaysAuto("Nice!|1.1\nWhere did you hear that?|1.2\nSounds like something exotic|1.6\n|0.5\nActually I <swing>don't like it</swing> very much|1.7", 3f, 1, false),
                            SaysAuto("Did I hear a <wiggle a*3>SONG</wiggle><incr>????</incr></wiggle>|3.3\n|1.2\n<size=80%>I'll take care of this soon...</size>\n", 2f, 1, true, Role.Commander))))),
            Node<ForRoleModifier>(Fields(("Role", Role.Commander)),
                Entry(null, null, "Throne_Start_Stairs", 0,
                    Interaction("Chancellor_Default",
                        Say("Banning songs\nMy <bounce>Favorite</bounce>\n...|1.1\nAnother one", 2f, true),
                        SongBubble(song2),
                        Say("<fade>Gone</fade>", 2f, false)))));

    private static Spec NineToTen(Song pistear, Song song2, Conversation knight) =>
        Hour(9, 10,
            Node<ForRoleModifier>(Fields(("Role", Role.Priest)),
                Entry(k_Phase0, null, "Throne_Start_Stairs", 0,
                    Interaction(knight,
                        SaysAuto("\n|3.6\n<size=92%>What does she <pend>want</pend></size>", 3f, 1, false))),
                // Was Priest_Phase_1_Priest_Moved_9-10 #1 and #2.
                Entry(k_PriestMoved, null, "Between_Tables_Right", 0,
                    Interaction("Priest_Moved_B",
                        LostIt(Node<SequenceComposite>(
                            SaysAuto("<size=80%><wiggle>Haha</wiggle></size>\n", 3f, 1, true),
                            Say("Good Job!|2.3\n<bounce>2 Songs</bounce> in a night\n<fade>Can't remember last time this happened</fade>\n...|2.3\nI wish I could hear another one...\na <swing>different</swing> one", 3f, true, pistear))),
                        NotLostIt(Node<SequenceComposite>(
                            SaysAuto("Ok alright...|0.7\n<wiggle>Now moving ...</wiggle>|1.2\n|1.2\nUghh ...\n<fade>I hate this spot</fade>", 3f, 1, true),
                            Say("That song... not the best.\nBut at least some <fade>music...</fade>|2.8\nNow sing this to her:|1.8", 2f, true),
                            SongBubble(pistear),
                            Say("It will make her go <rot>craaaayzy</rot>|2.6\n<size=95%>And maybe <slideh>sing me</slideh> another song?</size>|2.1\nI'ts ok if it's banned|1.6\nShe can't hear us from here|1.8\n\n\n", 2f, true))),
                        OnSong(song2, true,
                            SetStoryline(Role.Default, k_PriestTwoSongs),
                            LostIt(SaysAuto("Ahhh|1.2\nI feel <incr>complete</incr>", 3f, 1, false)),
                            NotLostIt(SaysAuto("Ah good|1.3\nBut remember to <shake>piss her off</shake>|3.2\n", 3f, 1, true))))),
                // Was Priest_Priest_2_songs_9-10 #1 and #2.
                Entry(k_PriestTwoSongs, null, "Between_Tables_Right", 0,
                    Interaction("Priest_Moved",
                        LostIt(Node<SequenceComposite>(
                            Say("Ah nice 2 songs for me", 2f, true),
                            Say("And made her lose it\nGood Job!|2.1\n|2.2", 2f, true),
                            Say("<size=85%>Meet me at the <incr>entrance</incr></size>|2.4\n...|0.6\nIn the next hour\n", 2f, true))),
                        NotLostIt(Node<SequenceComposite>(
                            Say("You sang me 2 songs\nThis is good|1.5\nOr rather <dangle>not bad</dangle>\n\n", 2f, true),
                            Say("<size=85%>Meet me at the <incr>entrance</incr></size> in the next hour", 2f, false)))))),
            Node<ForRoleModifier>(Fields(("Role", Role.Commander)),
                Entry(k_Phase0, "Throne_Start_Stairs", "Throne_Start_Stairs", 0,
                    Interaction(knight,
                        SaysAuto("</shake>KNIGHT</shake>|3.2\nCome here|1.7\n", 3f, 1, false))),
                Entry(k_CommanderHeartbroken, null, "Throne_King_Front", 0,
                    Interaction("Chancellor_Heartbroken",
                        SaysAuto("No more songs here!|1.3\n<shake a*2>GET AWAY FROM THE THRONE</shake>|5\n<size=60%><dangle>Filthy</dangle> Knight...</size>|1.3\n", 2f, 1, true),
                        Say("No <rot>music</rot> in The Court!", 2f, false),
                        OnSong(pistear, true,
                            SetStoryline(Role.Default, k_CommanderLostIt),
                            SaysAuto("I SAID <shake size=130%>NO MUSIC!!!</shake>", 3f, 1, false)))),
                Entry(k_CommanderLostIt, null, "Throne_King_Front", 0,
                    Interaction("Very_angry",
                        Say("<size=120%>Get <shake>OFF</shake> my sight!!</size>", 2f, false)))));

    private static Spec TenToEleven(Song song2, Song radioactive, Conversation testy, Conversation testy2) =>
        Hour(10, 11,
            Node<ForRoleModifier>(Fields(("Role", Role.Priest)),
                Entry(null, "Throne_Start_Stairs", "Throne_Start_Entrance", 0,
                    Interaction(testy,
                        // No Set Testy_Storyline: Radioactive working is remembered, and the When Heard below picks it up.
                        OnSong(radioactive, true,
                            SaysAuto("Do I like that song?...", 3f, 1, false),
                            LostIt(SaysAuto("And you broke her\n<wiggle a*2>Brutal....</wiggle>", 3f, -1, false))))),
                // Was Priest_Testy_Storyline_10-11. Priority 1: wins even over storyline entries added at this hour later.
                Node<WhenHeardModifier>(Fields(("Song", radioactive)),
                    Entry(null, "Throne_Start_Entrance", null, 1,
                        Interaction(testy2,
                            SaysAuto("That song was whack, my brothah!", 3f, 3, false),
                            LostIt(SaysAuto("Well Done!\nYou sang all the songs\n<pend><rainb>This is the secret ending!</rainb><pend>\n...\n<size=90%>why did I say that in <slideh>sissy voice?</slideh></size>|1.4\nMhmhm|0.9\nYour taste in music is <incr>Ghastly</incr> Sir|3.4\nor Madam or guy or...|1.7\nnevermind\n\n", 3f, 1, false)),
                            NotLostIt(SaysAuto("Thanks for the bad music|2.5\n...|1.3\nI think I've lost <fade>hope</fade>\n\n", 3f, 1, false)),
                            OnSong(song2, false,
                                NotLostIt(SaysAuto("Too late for that song...\n", 3f, 1, false))))))),
            // Was Any_Priest_2_songs_and_heartbroken_10-11: only the Commander gets there.
            Node<ForRoleModifier>(Fields(("Role", Role.Commander)),
                Entry(k_CommanderLostIt, "Throne_King_Front", "Throne_Start_Stairs", 0,
                    Interaction("end",
                        SaysAuto("What is that Knight scheming??", 3f, 1, false),
                        Say("Don't bother me...\n<wiggle>Clown</wiggle>\n", 2f, true)))));

    private static Spec Hour(int from, int to, params Spec[] children) =>
        Node<HourModifier>(Fields(("From", from), ("To", to)), children);

    private static Spec Entry(string storyline, string start, string destination, int priority, Spec interaction) =>
        Node<ScheduleEntryModifier>(
            Fields(("RequiredStoryline", Storyline(storyline)),
                ("StartLocation", start != null ? NavigationTargetAssets.FindOrCreate(start) : null),
                ("DestinationLocation", destination != null ? NavigationTargetAssets.FindOrCreate(destination) : null),
                ("Priority", priority)),
            interaction);

    private static Spec Interaction(string id, params Spec[] children) =>
        Node<ConversationInteractionModifier>(Fields(("ConversationId", id)), children);

    private static Spec Interaction(Conversation conversation, params Spec[] children) =>
        Node<ConversationInteractionModifier>(Fields(("ConversationObject", conversation)), children);

    private static Spec LostIt(Spec child) => CommanderLostIt(false, child);
    private static Spec NotLostIt(Spec child) => CommanderLostIt(true, child);

    private static Spec CommanderLostIt(bool negate, Spec child) =>
        Node<WhenModifier>(Fields(("Who", Role.Commander), ("Negate", negate), ("StorylineIs", Storyline(k_CommanderLostIt))), child);

    // Starts Whenever, as every Say Auto in sol does.
    private static Spec SaysAuto(string lines, float secondsPerLine, int loopTimes, bool playWhenFirstOnScreen, Role role = Role.Default) =>
        Node<SaysAutoAction>(Fields(("Role", role), ("Lines", lines), ("SecondsPerLine", secondsPerLine), ("LoopTimes", loopTimes),
            ("PlayWhenFirstOnScreen", playWhenFirstOnScreen), ("Starts", ChatterStart.Whenever)));

    private static Spec Say(string line, float lengthSeconds, bool bubblePerLine, Song song = null) =>
        Node<SayAction>(Fields(("Line", line), ("Type", BubbleType.Basic), ("Song", song), ("LengthSeconds", lengthSeconds),
            ("BubblePerLine", bubblePerLine)));

    private static Spec SongBubble(Song song) =>
        Node<SayAction>(Fields(("Type", BubbleType.Song), ("Song", song), ("LengthSeconds", 3f)));

    private static Spec OnSong(Song song, bool makeLastLineCanReply, params Spec[] reactions) =>
        Node<OnSongModifier>(Fields(("Song", song), ("MakeLastLineCanReply", makeLastLineCanReply)), reactions);

    private static Spec SetStoryline(Role who, string storyline) =>
        Node<SetStorylineAction>(Fields(("Who", who), ("ToStoryline", Storyline(storyline))));

    private static T Load<T>(string folder, string name) where T : Object
    {
        string path = $"{folder}/{name}.asset";
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset == null) Debug.LogError($"Sol simplified graph: no {typeof(T).Name} at {path}.");
        return asset;
    }
}
