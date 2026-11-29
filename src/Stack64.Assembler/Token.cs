namespace Stack64.Assembler;

// SUMMARY:
// One token from the lexer.
// - Text: the source text as written, except String tokens, where it's the decoded contents
//   without the quotes.
// - Value: the value of a Number or Char token. It's unsigned because a minus sign is its own
//   token, and 0xFFFFFFFFFFFFFFFF needs all 64 bits.
// - Line and Column: where the token starts, both counted from 1.
public readonly struct Token
{
    public TokenKind Kind { get; }
    public string Text { get; }
    public ulong Value { get; }
    public int Line { get; }
    public int Column { get; }

    public Token(TokenKind kind, string text, ulong value, int line, int column)
    {
        Kind = kind;
        Text = text;
        Value = value;
        Line = line;
        Column = column;
    }

    // SUMMARY:
    // Formats the token for test failures and debugging, like Identifier(addi) at 1:8.
    public override string ToString()
    {
        return $"{Kind}({Text}) at {Line}:{Column}";
    }
}
