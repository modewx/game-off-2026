using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

// Testing shortcut: Tools > Rules > Story Test Start picks the chapter the next Play session of the story scene begins
// in. Once Play has started it sets the Devil's storyline (the chapter) and hands over the songs of the earlier
// chapters. It changes no asset, so there's nothing to undo before committing. Editor only, saved per machine.
[InitializeOnLoad]
internal static class StoryTestStart
{
    private const string k_Key = "Story.StartChapter";
    private const string k_Menu = "Tools/Rules/Story Test Start/";
    private const string k_Tutorial = k_Menu + "Tutorial (normal game)";
    private const string k_Chapter1 = k_Menu + "Chapter 1 - Clergy Blues";
    private const string k_Chapter2 = k_Menu + "Chapter 2 - Royal Affair";
    private const string k_Chapter3 = k_Menu + "Chapter 3 - Communist King";

    private static readonly string[] k_Storylines =
        { "Story_Ch0_Tutorial", "Story_Ch1_ClergyBlues", "Story_Ch2_RoyalAffair", "Story_Ch3_CommunistKing" };

    private static int Chapter => Mathf.Clamp(EditorPrefs.GetInt(k_Key, 0), 0, k_Storylines.Length - 1);

    static StoryTestStart() => EditorApplication.playModeStateChanged += change =>
    {
        if (change == PlayModeStateChange.ExitingPlayMode) EditorApplication.update -= Apply;
        if (change != PlayModeStateChange.EnteredPlayMode || Chapter == 0) return;
        if (SceneManager.GetActiveScene().path == StoryGraphBuilder.ScenePath) EditorApplication.update += Apply;
    };

    // Waits for the Devil's graph to have registered, so its starting state doesn't replace the chapter set here.
    private static void Apply()
    {
        if (Time.frameCount < 3 || !NpcWorld.Instance.HasRules(Role.Devil) || Player.Runner == null) return;
        EditorApplication.update -= Apply;

        NpcWorld.Instance.Apply(Role.Devil,
            new StateEffect { who = Role.Default, pattern = new StatePattern { storyline = k_Storylines[Chapter] } });
        string[] titles = SongsBefore(Chapter);
        foreach (string title in titles)
        {
            Song song = AssetFiles.Find<Song>(existing => existing.Id.StartsWith("Story_") && existing.Title == title);
            if (song == null) Debug.LogError($"[Story] No story song titled \"{title}\". Rebuild the story graph.");
            else if (!Player.Runner.progress.songs.Contains(song)) Player.Runner.progress.songs.Add(song);
        }
        Debug.Log($"[Story] Test start: {k_Storylines[Chapter]}, with the songs {string.Join(", ", titles.Select(t => $"\"{t}\""))}.");
    }

    // The songs a normal game would have collected before this chapter.
    private static string[] SongsBefore(int chapter) => chapter == 1
        ? new[] { "Knight has a girlfriend" }
        : new[]
        {
            "Knight has a girlfriend", "The King approved my project", "The kingdom has no money", "The Church is Money",
            "Forgiveness+", "King knows and approves", "He's on your side",
        };

    [MenuItem(k_Tutorial)] private static void Pick0() => Choose(0);
    [MenuItem(k_Chapter1)] private static void Pick1() => Choose(1);
    [MenuItem(k_Chapter2)] private static void Pick2() => Choose(2);
    [MenuItem(k_Chapter3)] private static void Pick3() => Choose(3);

    [MenuItem(k_Tutorial, true)] private static bool Check0() => Check(k_Tutorial, 0);
    [MenuItem(k_Chapter1, true)] private static bool Check1() => Check(k_Chapter1, 1);
    [MenuItem(k_Chapter2, true)] private static bool Check2() => Check(k_Chapter2, 2);
    [MenuItem(k_Chapter3, true)] private static bool Check3() => Check(k_Chapter3, 3);

    private static void Choose(int chapter)
    {
        EditorPrefs.SetInt(k_Key, chapter);
        Debug.Log($"[Story] The next Play session starts in {k_Storylines[chapter]}.");
    }

    private static bool Check(string menu, int chapter)
    {
        Menu.SetChecked(menu, Chapter == chapter);
        return !EditorApplication.isPlayingOrWillChangePlaymode;
    }
}
