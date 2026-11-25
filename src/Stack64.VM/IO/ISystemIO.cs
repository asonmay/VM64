namespace Stack64.VM.IO;

// SUMMARY:
// Where system calls send output and get input, so the VM never touches Console.
public interface ISystemIO
{
    // SUMMARY:
    // Writes text to the output.
    void Write(string text);

    // SUMMARY:
    // Reads the next character, or returns -1 at the end of input.
    int ReadChar();
}