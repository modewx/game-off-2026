using System.Globalization;

// "Hello there|1.5" is said for 1.5 seconds; "|4.0" alone has no text, which Say Auto treats as a pause.
// A "|" not followed by a number stays part of the text.
public static class LineTiming
{
    public static (string text, float seconds) Parse(string line, float seconds)
    {
        int bar = line.LastIndexOf('|');
        if (bar >= 0 && float.TryParse(line.Substring(bar + 1), NumberStyles.Float, CultureInfo.InvariantCulture, out float own))
            return (line.Substring(0, bar).TrimEnd(), own);
        return (line, seconds);
    }
}
