using Stack64.VM.IO;

namespace Stack64.Cli;

// SUMMARY:
// An ISystemIO connected to the real terminal, used when the CLI runs a program.
// It lives in the CLI project rather than the VM, so the VM never depends on Console.
// Line endings are cleaned up on the way in, so programs always see Enter as '\n':
// a terminal can send '\r' for Enter (.NET switches macOS/Linux terminals into that mode),
// and Windows sends "\r\n".
public class ConsoleSystemIO : ISystemIO
{
    private readonly TextReader Input;
    private bool LastWasCarriageReturn;

    public ConsoleSystemIO(TextReader? input = null)
    {
        Input = input ?? Console.In;
    }

    // SUMMARY:
    // Writes the text to the terminal.
    public void Write(string text)
    {
        Console.Write(text);
    }

    // SUMMARY:
    // Reads the next character, or returns -1 at the end of input. A '\r' comes back as
    // '\n', and the '\n' of a "\r\n" pair is skipped, so one Enter is always one '\n'.
    public int ReadChar()
    {
        int c = Input.Read();
        if (LastWasCarriageReturn && c == '\n')
        {
            c = Input.Read();
        }

        LastWasCarriageReturn = c == '\r';
        if (c == '\r')
        {
            return '\n';
        }
        return c;
    }
}
