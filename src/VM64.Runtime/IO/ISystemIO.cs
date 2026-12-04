namespace VM64.Runtime.IO;

// SUMMARY:
// Where system calls send output and get input, so the VM never touches Console.
// - EndOfInput: ReadChar's result when no more input will ever come.
// - NoInputYet: ReadChar's result when input may still come, like a web page waiting for
//   a key. The machine then pauses instead of blocking (see docs/isa.md §7).
public interface ISystemIO
{
    const int EndOfInput = -1;
    const int NoInputYet = -2;

    // SUMMARY:
    // Writes text to the output.
    void Write(string text);

    // SUMMARY:
    // Reads the next character, or returns EndOfInput or NoInputYet if there isn't one.
    int ReadChar();
}