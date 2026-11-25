using Stack64.VM.IO;

namespace Stack64.Cli;

// SUMMARY:
// An ISystemIO connected to the real terminal, used when the CLI runs a program.
// It lives in the CLI project rather than the VM, so the VM never depends on Console.
public class ConsoleSystemIO : ISystemIO
{
    // SUMMARY:
    // Writes the text to the terminal.
    public void Write(string text)
    {
        Console.Write(text);
    }

    // SUMMARY:
    // Reads the next character typed into the terminal (or piped in), or returns -1 at the
    // end of input. Console.Read already uses -1 for end of input, so it is passed through.
    public int ReadChar()
    {
        return Console.Read();
    }
}