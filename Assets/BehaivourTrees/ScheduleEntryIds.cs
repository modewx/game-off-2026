using System.Collections.Generic;
using UnityEngine;

// Automatic Schedule Entry ids: "<Role>_<Storyline>_<Start>-<End>#<n>", where n numbers the entries that share everything before the #.
// The editor writes them into each entry's Id (ScheduleEntryIdSync); Next only numbers entries whose Id is still empty when the graph runs.
public static class ScheduleEntryIds
{
    public const string NoRole = "Any";
    public const string NoStoryline = "Default";

    private static readonly Dictionary<string, int> s_Counts = new();

    public static string Key(string role, string storyline, int startHour, int endHour) =>
        $"{(string.IsNullOrEmpty(role) ? NoRole : role)}_{(string.IsNullOrEmpty(storyline) ? NoStoryline : storyline)}_{startHour}-{endHour}";

    public static string Numbered(string key, int number) => $"{key}#{number}";

    public static string Next(string key)
    {
        s_Counts.TryGetValue(key, out int number);
        s_Counts[key] = ++number;
        return Numbered(key, number);
    }

    // Reload Domain is off in this project, so the counts would otherwise carry over into the next Play.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetCounts() => s_Counts.Clear();
}
