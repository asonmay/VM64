namespace Stack64.Assembler;

// SUMMARY:
// The kinds of tokens the lexer produces. Directive is a dotted name like .word, and
// Newline is a token because assembly has one statement per line.
public enum TokenKind
{
    Identifier,
    Number,
    String,
    Char,
    Directive,
    Comma,
    Colon,
    LBracket,
    RBracket,
    Plus,
    Minus,
    Newline,
    EndOfFile,
}
