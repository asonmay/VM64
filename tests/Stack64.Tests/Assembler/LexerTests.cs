using Stack64.Assembler;

namespace Stack64.Tests.Assembler;

// SUMMARY:
// Tests for Lexer: token lists, number and char formats, strings, positions, and errors.
public class LexerTests
{
    // SUMMARY:
    // Lexes the source and returns its tokens and diagnostics.
    private static List<Token> Lex(string source, out List<Diagnostic> diagnostics)
    {
        diagnostics = new List<Diagnostic>();
        return new Lexer(source, diagnostics).Tokenize();
    }

    // SUMMARY:
    // Lexes a source that should have no errors and returns its tokens.
    private static List<Token> Lex(string source)
    {
        List<Token> tokens = Lex(source, out List<Diagnostic> diagnostics);
        Assert.Empty(diagnostics);
        return tokens;
    }

    // SUMMARY:
    // Checks the full token list for a line with a label, an instruction, and a comment.
    [Fact]
    public void Tokenize_ExampleLine()
    {
        List<Token> tokens = Lex("loop:  addi r1, r1, -1   // decrement\n");

        Assert.Equal(
            new[] { TokenKind.Identifier, TokenKind.Colon, TokenKind.Identifier, TokenKind.Identifier, TokenKind.Comma,
                    TokenKind.Identifier, TokenKind.Comma, TokenKind.Minus, TokenKind.Number, TokenKind.Newline, TokenKind.EndOfFile },
            tokens.Select(t => t.Kind));
        Assert.Equal(new[] { "loop", ":", "addi", "r1", ",", "r1", ",", "-", "1", "\n", "" }, tokens.Select(t => t.Text));
    }

    // SUMMARY:
    // Checks a memory operand and a directive.
    [Fact]
    public void Tokenize_MemoryOperandAndDirective()
    {
        List<Token> tokens = Lex("st64 lr, [sp-8]\n.asciz");

        Assert.Equal(
            new[] { TokenKind.Identifier, TokenKind.Identifier, TokenKind.Comma, TokenKind.LBracket, TokenKind.Identifier,
                    TokenKind.Minus, TokenKind.Number, TokenKind.RBracket, TokenKind.Newline, TokenKind.Directive, TokenKind.EndOfFile },
            tokens.Select(t => t.Kind));
        Assert.Equal(".asciz", tokens[9].Text);
    }

    // SUMMARY:
    // Checks each number format, including the largest 64-bit value.
    [Theory]
    [InlineData("42", 42UL)]
    [InlineData("0x2A", 42UL)]
    [InlineData("0X2a", 42UL)]
    [InlineData("0b1010", 10UL)]
    [InlineData("0xFFFFFFFFFFFFFFFF", ulong.MaxValue)]
    [InlineData("18446744073709551615", ulong.MaxValue)]
    public void Tokenize_NumberFormats(string source, ulong expected)
    {
        Token token = Lex(source)[0];

        Assert.Equal(TokenKind.Number, token.Kind);
        Assert.Equal(expected, token.Value);
    }

    // SUMMARY:
    // Checks that bad number literals give exactly one error each.
    [Theory]
    [InlineData("0x")]
    [InlineData("0b2")]
    [InlineData("1_000")]
    [InlineData("12abc")]
    [InlineData("0x10000000000000000")]
    public void Tokenize_BadNumberIsOneError(string source)
    {
        Lex(source, out List<Diagnostic> diagnostics);

        Assert.Single(diagnostics);
    }

    // SUMMARY:
    // Checks char literals, including escapes.
    [Theory]
    [InlineData("'A'", 65UL)]
    [InlineData("'\\n'", 10UL)]
    [InlineData("'\\''", 39UL)]
    [InlineData("'\\0'", 0UL)]
    public void Tokenize_CharLiterals(string source, ulong expected)
    {
        Token token = Lex(source)[0];

        Assert.Equal(TokenKind.Char, token.Kind);
        Assert.Equal(expected, token.Value);
    }

    // SUMMARY:
    // Checks that strings decode escapes and that // inside a string isn't a comment.
    [Fact]
    public void Tokenize_StringDecodesEscapes()
    {
        List<Token> tokens = Lex(".ascii \"a//b\\t\\\"hi\\\"\\n\"");

        Assert.Equal(TokenKind.String, tokens[1].Kind);
        Assert.Equal("a//b\t\"hi\"\n", tokens[1].Text);
        Assert.Equal(TokenKind.EndOfFile, tokens[2].Kind);
    }

    // SUMMARY:
    // Checks that line and column are right for a token on line 3.
    [Fact]
    public void Tokenize_TracksLineAndColumn()
    {
        List<Token> tokens = Lex("halt\n\n    add r1, r2, r3");

        Token add = tokens[3];
        Assert.Equal("add", add.Text);
        Assert.Equal(3, add.Line);
        Assert.Equal(5, add.Column);
    }

    // SUMMARY:
    // Checks that an unterminated string is one error and the next line still lexes.
    [Fact]
    public void Tokenize_UnterminatedStringContinuesOnNextLine()
    {
        List<Token> tokens = Lex(".ascii \"oops\nhalt", out List<Diagnostic> diagnostics);

        Diagnostic error = Assert.Single(diagnostics);
        Assert.Equal("unterminated string", error.Message);
        Assert.Equal(1, error.Line);
        Assert.Equal(8, error.Column);
        Assert.Equal(
            new[] { TokenKind.Directive, TokenKind.String, TokenKind.Newline, TokenKind.Identifier, TokenKind.EndOfFile },
            tokens.Select(t => t.Kind));
    }

    // SUMMARY:
    // Checks that unknown characters, unknown escapes, and bad char literals are errors.
    [Theory]
    [InlineData("add r1, r2, #3")]
    [InlineData("\"bad \\q escape\"")]
    [InlineData("'ab'")]
    [InlineData("''")]
    [InlineData("'A")]
    [InlineData("add / r1")]
    public void Tokenize_BadInputIsOneError(string source)
    {
        Lex(source, out List<Diagnostic> diagnostics);

        Assert.Single(diagnostics);
    }

    // SUMMARY:
    // Checks that an empty file is just EndOfFile.
    [Fact]
    public void Tokenize_EmptyFileIsEndOfFile()
    {
        Token token = Assert.Single(Lex(""));

        Assert.Equal(TokenKind.EndOfFile, token.Kind);
    }
}
