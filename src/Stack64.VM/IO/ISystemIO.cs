namespace Stack64.VM.IO;

// SUMMARY:
// The text input and output the machine uses for system calls (see docs/isa.md §7).
// The VM only talks to this interface and never to Console directly, so whoever creates
// the Machine decides where output goes and where input comes from: the real console for
// the CLI, a buffer for tests, and a web page later for the web UI.
public interface ISystemIO
{
    // SUMMARY:
    // Writes the text to the output.
    void Write(string text);

    // SUMMARY:
    // Reads the next character of input and returns it, or returns -1 at the end of input.
    int ReadChar();
}