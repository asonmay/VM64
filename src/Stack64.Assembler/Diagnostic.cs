namespace Stack64.Assembler;

// SUMMARY:
// One error found in the source, with the line and column where it starts. The lexer,
// parser, and assembler passes all add to one shared list, so every error is reported at once.
public class Diagnostic
{
    public string Message { get; }
    public int Line { get; }
    public int Column { get; }

    public Diagnostic(string message, int line, int column)
    {
        Message = message;
        Line = line;
        Column = column;
    }

    // SUMMARY:
    // Formats it like 12:5: error: unknown mnemonic 'adi'. The CLI adds the file name in front.
    public override string ToString()
    {
        return $"{Line}:{Column}: error: {Message}";
    }
}
