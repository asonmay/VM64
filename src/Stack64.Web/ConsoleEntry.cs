namespace Stack64.Web;

// SUMMARY:
// One line in the Console tab: when it happened, what happened, and its kind ("info",
// "success", "warning", or "error"), which picks its color.
public class ConsoleEntry
{
    public string Time { get; }
    public string Text { get; }
    public string Kind { get; }

    public ConsoleEntry(string time, string text, string kind)
    {
        Time = time;
        Text = text;
        Kind = kind;
    }
}
