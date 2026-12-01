using Stack64.Cli;

namespace Stack64.Tests.Cli;

// SUMMARY:
// Tests for ConsoleSystemIO's line-ending cleanup: every kind of Enter becomes one '\n'.
public class ConsoleSystemIOTests
{
    // SUMMARY:
    // Reads every character until the end of input and returns them as a string.
    private static string ReadAll(string typed)
    {
        ConsoleSystemIO io = new ConsoleSystemIO(new StringReader(typed));
        string result = "";
        for (int c = io.ReadChar(); c != -1; c = io.ReadChar())
        {
            result += (char)c;
        }
        return result;
    }

    // SUMMARY:
    // Checks '\n' (pipes, Linux), '\r' (a macOS/Linux terminal under .NET), and "\r\n"
    // (Windows) all come out as '\n', including blank lines.
    [Theory]
    [InlineData("Mason\n50\n", "Mason\n50\n")]
    [InlineData("Mason\r50\r", "Mason\n50\n")]
    [InlineData("Mason\r\n50\r\n", "Mason\n50\n")]
    [InlineData("a\r\n\r\nb", "a\n\nb")]
    [InlineData("a\r\rb", "a\n\nb")]
    [InlineData("", "")]
    public void ReadChar_EveryEnterIsOneNewline(string typed, string expected)
    {
        Assert.Equal(expected, ReadAll(typed));
    }
}
