using System.Collections.Generic;
using System.Text;

namespace Stack64.Assembler;

// SUMMARY:
// Turns assembly source text into tokens (docs/assembly.md §2-§7). It doesn't know what
// registers or mnemonics are: r1 and addi are both Identifiers, and the parser decides what
// they mean. Problems go into the shared diagnostics list and lexing keeps going. A token is
// still added for a broken string or char literal, so the parser doesn't report the same
// mistake a second time.
public class Lexer
{
    private readonly string Source;
    private readonly List<Diagnostic> Diagnostics;
    private readonly List<Token> Tokens = new List<Token>();
    private int Position;
    private int Line = 1;
    private int Column = 1;
    private int TokenStart;
    private int TokenLine;
    private int TokenColumn;

    public Lexer(string source, List<Diagnostic> diagnostics)
    {
        Source = source;
        Diagnostics = diagnostics;
    }

    // SUMMARY:
    // Reads the whole source and returns its tokens. The list always ends with EndOfFile.
    public List<Token> Tokenize()
    {
        while (!IsAtEnd())
        {
            TokenStart = Position;
            TokenLine = Line;
            TokenColumn = Column;
            char c = Advance();

            switch (c)
            {
                case ' ':
                case '\t':
                case '\r':
                    break;
                case '\n':
                    Add(TokenKind.Newline, 0);
                    break;
                case ',':
                    Add(TokenKind.Comma, 0);
                    break;
                case ':':
                    Add(TokenKind.Colon, 0);
                    break;
                case '[':
                    Add(TokenKind.LBracket, 0);
                    break;
                case ']':
                    Add(TokenKind.RBracket, 0);
                    break;
                case '+':
                    Add(TokenKind.Plus, 0);
                    break;
                case '-':
                    Add(TokenKind.Minus, 0);
                    break;
                case '/':
                    if (Match('/'))
                    {
                        SkipToEndOfLine();
                    }
                    else
                    {
                        Error("unexpected character '/'");
                    }
                    break;
                case '"':
                    ReadString();
                    break;
                case '\'':
                    ReadChar();
                    break;
                case '.':
                    ReadDirective();
                    break;
                default:
                    if (IsDigit(c))
                    {
                        ReadNumber();
                    }
                    else if (IsIdentifierStart(c))
                    {
                        ReadIdentifier();
                    }
                    else
                    {
                        Error($"unexpected character '{c}'");
                    }
                    break;
            }
        }

        Tokens.Add(new Token(TokenKind.EndOfFile, "", 0, Line, Column));
        return Tokens;
    }

    // SUMMARY:
    // Reads the rest of a label, mnemonic, or register name.
    private void ReadIdentifier()
    {
        while (IsIdentifierPart(Peek()))
        {
            Advance();
        }
        Add(TokenKind.Identifier, 0);
    }

    // SUMMARY:
    // Reads a directive name after the '.', like .word.
    private void ReadDirective()
    {
        if (!IsIdentifierStart(Peek()))
        {
            Error("expected a directive name after '.'");
            return;
        }
        while (IsIdentifierPart(Peek()))
        {
            Advance();
        }
        Add(TokenKind.Directive, 0);
    }

    // SUMMARY:
    // Reads a decimal, 0x hex, or 0b binary number. The whole run of letters, digits, and _
    // is read first, so 1_000 and 12abc are one bad literal instead of a number plus junk.
    // Values that don't fit in 64 bits are errors.
    private void ReadNumber()
    {
        while (IsIdentifierPart(Peek()))
        {
            Advance();
        }
        string word = CurrentText();

        int numberBase = 10;
        string digits = word;
        if (word.Length >= 2 && word[0] == '0' && (word[1] == 'x' || word[1] == 'X'))
        {
            numberBase = 16;
            digits = word.Substring(2);
        }
        else if (word.Length >= 2 && word[0] == '0' && (word[1] == 'b' || word[1] == 'B'))
        {
            numberBase = 2;
            digits = word.Substring(2);
        }

        if (digits.Length == 0)
        {
            Error($"bad number literal '{word}'");
            return;
        }

        ulong value = 0;
        foreach (char digit in digits)
        {
            int digitValue = DigitValue(digit);
            if (digitValue < 0 || digitValue >= numberBase)
            {
                Error($"bad number literal '{word}'");
                return;
            }
            if (value > (ulong.MaxValue - (ulong)digitValue) / (ulong)numberBase)
            {
                Error($"number '{word}' doesn't fit in 64 bits");
                return;
            }
            value = value * (ulong)numberBase + (ulong)digitValue;
        }
        Add(TokenKind.Number, value);
    }

    // SUMMARY:
    // Reads a character literal like 'A' or '\n' after the opening quote. Its value is the
    // character's byte.
    private void ReadChar()
    {
        if (Peek() == '\'')
        {
            Advance();
            Error("empty character literal");
            Add(TokenKind.Char, 0);
            return;
        }

        int value = 0;
        if (!IsAtEnd() && Peek() != '\n')
        {
            value = ReadCharacterOrEscape();
        }

        if (!Match('\''))
        {
            while (!IsAtEnd() && Peek() != '\n' && Peek() != '\'')
            {
                Advance();
            }
            if (Match('\''))
            {
                Error("a character literal must be exactly one character");
            }
            else
            {
                Error("unterminated character literal");
            }
        }
        Add(TokenKind.Char, value < 0 ? 0 : (ulong)value);
    }

    // SUMMARY:
    // Reads a string after the opening quote, decoding escapes. A string can't span lines,
    // so it stops at the end of the line if there's no closing quote.
    private void ReadString()
    {
        StringBuilder text = new StringBuilder();
        while (!IsAtEnd() && Peek() != '"' && Peek() != '\n')
        {
            int value = ReadCharacterOrEscape();
            if (value >= 0)
            {
                text.Append((char)value);
            }
        }

        if (!Match('"'))
        {
            Error("unterminated string");
        }
        Tokens.Add(new Token(TokenKind.String, text.ToString(), 0, TokenLine, TokenColumn));
    }

    // SUMMARY:
    // Reads one character or escape inside a string or char literal and returns its byte.
    // Returns -1 for a bad escape or a non-ASCII character (after adding an error), or for a
    // backslash at the end of the line (the caller reports that as unterminated).
    private int ReadCharacterOrEscape()
    {
        int startLine = Line;
        int startColumn = Column;
        char c = Advance();

        if (c == '\\')
        {
            if (IsAtEnd() || Peek() == '\n')
            {
                return -1;
            }
            char escape = Advance();
            switch (escape)
            {
                case 'n':
                    return '\n';
                case 't':
                    return '\t';
                case '\\':
                    return '\\';
                case '"':
                    return '"';
                case '\'':
                    return '\'';
                case '0':
                    return 0;
                default:
                    Diagnostics.Add(new Diagnostic($"unknown escape '\\{escape}'", startLine, startColumn));
                    return -1;
            }
        }

        if (c > 127)
        {
            Diagnostics.Add(new Diagnostic($"'{c}' is not an ASCII character", startLine, startColumn));
            return -1;
        }
        return c;
    }

    // SUMMARY:
    // Skips a // comment, stopping before the newline so it still becomes a token.
    private void SkipToEndOfLine()
    {
        while (!IsAtEnd() && Peek() != '\n')
        {
            Advance();
        }
    }

    // SUMMARY:
    // Adds a token made of the text from tokenStart to the current position.
    private void Add(TokenKind kind, ulong value)
    {
        Tokens.Add(new Token(kind, CurrentText(), value, TokenLine, TokenColumn));
    }

    // SUMMARY:
    // Adds an error at the start of the current token.
    private void Error(string message)
    {
        Diagnostics.Add(new Diagnostic(message, TokenLine, TokenColumn));
    }

    // SUMMARY:
    // The source text of the current token so far.
    private string CurrentText()
    {
        return Source.Substring(TokenStart, Position - TokenStart);
    }

    // SUMMARY:
    // Consumes one character and returns it, moving the line and column along.
    private char Advance()
    {
        char c = Source[Position];
        Position++;
        if (c == '\n')
        {
            Line++;
            Column = 1;
        }
        else
        {
            Column++;
        }
        return c;
    }

    // SUMMARY:
    // Returns the next character without consuming it, or '\0' at the end.
    private char Peek()
    {
        return IsAtEnd() ? '\0' : Source[Position];
    }

    // SUMMARY:
    // Consumes the next character only if it's the expected one.
    private bool Match(char expected)
    {
        if (Peek() != expected || IsAtEnd())
        {
            return false;
        }
        Advance();
        return true;
    }

    // SUMMARY:
    // True once every character has been read.
    private bool IsAtEnd()
    {
        return Position >= Source.Length;
    }

    // SUMMARY:
    // True for ASCII digits 0-9.
    private static bool IsDigit(char c)
    {
        return c >= '0' && c <= '9';
    }

    // SUMMARY:
    // True for characters that can start an identifier: ASCII letters and _.
    private static bool IsIdentifierStart(char c)
    {
        return (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || c == '_';
    }

    // SUMMARY:
    // True for characters that can continue an identifier: letters, digits, and _.
    private static bool IsIdentifierPart(char c)
    {
        return IsIdentifierStart(c) || IsDigit(c);
    }

    // SUMMARY:
    // The value of a digit in any base up to 16 (0-9, a-f, A-F), or -1 if it isn't one.
    private static int DigitValue(char c)
    {
        if (c >= '0' && c <= '9')
        {
            return c - '0';
        }
        if (c >= 'a' && c <= 'f')
        {
            return c - 'a' + 10;
        }
        if (c >= 'A' && c <= 'F')
        {
            return c - 'A' + 10;
        }
        return -1;
    }
}
