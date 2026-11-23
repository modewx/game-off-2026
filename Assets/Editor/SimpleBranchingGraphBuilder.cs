using Unity.Behavior;
using UnityEditor;
using UnityEngine;
using static RuleGraphBuilder;

// The Priest and Commander graph as hand-edited in StorylineSample on 18 Nov 2026, rebuilt from code into its own asset.
internal static class SimpleBranchingGraphBuilder
{
    private const string k_Path = "Assets/RuleGraphs/SimpleBranchingGraph.asset";
    private const string k_SongFolder = "Assets/Data/Songs";
    private const string k_PriestMoved = "Phase_1_Priest_Moved";
    private const string k_CommanderHeartbroken = "Phase_1_Chancellor_Heartbroken";
    private const string k_PriestTwoSongs = "Priest_2_songs";
    private const string k_TwoSongsAndHeartbroken = "Priest_2_songs_and_heartbroken";

    [MenuItem("Tools/Rules/Rebuild Simple Branching Graph")]
    private static void Rebuild()
    {
        Song pistear = LoadSong("Pistear"), duele = LoadSong("Duele el amor sin ti"), song2 = LoadSong("Song 2");
        if (pistear == null || duele == null || song2 == null) return;

        BehaviorAuthoringGraph graph = RuleGraphBuilder.Rebuild(k_Path, Tree(pistear, duele, song2));
        Debug.Log($"Simple branching graph rebuilt at {k_Path}. Put it on the Priest's and the Commander's BehaviorGraphAgent.", graph);
    }

    private static Spec Tree(Song pistear, Song duele, Song song2) =>
        Node<SequenceComposite>(
            Node<ForRoleModifier>(Fields(("Role", Role.Priest)),
                Entry("Priest_Default", null, 8, 9, "Throne_King_Front",
                    Say("Another quiet day at court."),
                    OnSong(pistear, SetStoryline(Role.Default, k_PriestMoved)),
                    OnSong(duele,
                        SetStoryline(Role.Default, k_PriestMoved),
                        SetStoryline(Role.Commander, k_CommanderHeartbroken))),
                Entry("Priest_Moved", null, 9, 10, "Throne_Start_Stairs",
                    Say("No one sang me any songs")),
                Entry("Priest_Moved", k_PriestMoved, 9, 10, "Throne_Start_Stairs",
                    Say("That song... I must go and pray."),
                    SongBubble(pistear),
                    OnSong(song2,
                        SetStoryline(Role.Commander, k_CommanderHeartbroken),
                        SetStoryline(Role.Default, k_PriestTwoSongs))),
                Node<WhenModifier>(Fields(("Who", Role.Commander), ("StorylineIs", Storyline(k_TwoSongsAndHeartbroken))),
                    Entry("Priest_Moved", k_PriestTwoSongs, 9, 10, "Throne_Start_Stairs",
                        Say("2 songs plus broke her heart"),
                        OnSong(song2, SetStoryline(Role.Default, k_TwoSongsAndHeartbroken)))),
                Entry("Priest_Moved", k_PriestTwoSongs, 9, 10, "Throne_Start_Stairs",
                    Say("You sang me 2 songs I am grateful"))),
            Node<ForRoleModifier>(Fields(("Role", Role.Commander)),
                Entry("Chancellor_Default", null, 8, 9, "Throne_Start_Stairs",
                    Say("The treasury will not count itself."),
                    SongBubble(song2)),
                Entry("Chancellor_Heartbroken", k_CommanderHeartbroken, 9, 10, "Throne_King_Front",
                    Say("Why does that song hurt so much?"),
                    OnSong(pistear, SetStoryline(Role.Default, k_TwoSongsAndHeartbroken)))),
            Node<RepeaterModifier>(
                Node<ExecuteScheduleAction>()));

    private static Spec Entry(string id, string storyline, int startHour, int endHour, string destination, params Spec[] conversation) =>
        Node<HourModifier>(Fields(("From", startHour), ("To", endHour)),
            Node<ScheduleEntryModifier>(
                Fields(("Id", id), ("RequiredStoryline", Storyline(storyline)),
                    ("DestinationLocation", NavigationTargetAssets.FindOrCreate(destination))),
                Node<ConversationInteractionModifier>(Fields(("ConversationId", id)), conversation)));

    private static Spec Say(string line) =>
        Node<SayAction>(Fields(("Line", line), ("Type", BubbleType.Basic), ("LengthSeconds", 2f)));

    // Absorbing this bubble gives the player the song.
    private static Spec SongBubble(Song song) =>
        Node<SayAction>(Fields(("Type", BubbleType.Song), ("Song", song), ("LengthSeconds", 3f)));

    private static Spec OnSong(Song song, params Spec[] reactions) =>
        Node<OnSongModifier>(Fields(("Song", song)), reactions);

    private static Spec SetStoryline(Role who, string storyline) =>
        Node<SetStorylineAction>(Fields(("Who", who), ("ToStoryline", Storyline(storyline))));

    private static Song LoadSong(string name)
    {
        string path = $"{k_SongFolder}/{name}.asset";
        var song = AssetDatabase.LoadAssetAtPath<Song>(path);
        if (song == null) Debug.LogError($"Simple branching graph: no Song at {path}.");
        return song;
    }
}
