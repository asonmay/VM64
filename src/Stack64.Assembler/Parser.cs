using Stack64.Core.Isa;

namespace Stack64.Assembler;

// SUMMARY:
// Turns tokens into statements (docs/assembly.md §1, §4, §8). Each line is
// [label:] [instruction | directive], and each operand becomes an Operand subclass.
// Real instructions get their operands checked against OpcodeTable. Unknown mnemonics are
// let through, because they may be pseudo-instructions, which a later step handles.
// When a line has an error, it's reported and the parser skips to the next line. Lines
// the lexer already reported aren't reported again, so one mistake gives one error.
public class Parser
{
    private readonly List<Token> Tokens;
    private readonly List<Diagnostic> Diagnostics;
    private readonly HashSet<int> LinesWithLexerErrors = new HashSet<int>();
    private readonly List<Statement> Statements = new List<Statement>();
    private int Position;

    public Parser(List<Token> tokens, List<Diagnostic> diagnostics)
    {
        Tokens = tokens;
        Diagnostics = diagnostics;
        foreach (Diagnostic diagnostic in diagnostics)
        {
            LinesWithLexerErrors.Add(diagnostic.Line);
        }
    }

    // SUMMARY:
    // Parses every line and returns the statements, in source order.
    public List<Statement> Parse()
    {
        while (Peek().Kind != TokenKind.EndOfFile)
        {
            try
            {
                ParseLine();
            }
            catch (ParseError error)
            {
                Report(error.Message, error.Token.Line, error.Token.Column);
                SkipToNextLine();
            }
        }
        return Statements;
    }

    // SUMMARY:
    // Returns the register number for r0-r15, lr, or sp (any case), or false for anything else.
    public static bool TryParseRegister(string name, out int register)
    {
        string lower = name.ToLowerInvariant();
        if (lower == "lr")
        {
            register = 14;
            return true;
        }
        if (lower == "sp")
        {
            register = 15;
            return true;
        }
        for (int i = 0; i < 16; i++)
        {
            if (lower == $"r{i}")
            {
                register = i;
                return true;
            }
        }
        register = -1;
        return false;
    }

    // SUMMARY:
    // Parses one line: an optional label, then an optional instruction or directive, then the
    // end of the line. The label is added first, so it's kept even if the rest of the line fails.
    private void ParseLine()
    {
        if (Peek().Kind == TokenKind.Identifier && PeekNext().Kind == TokenKind.Colon)
        {
            Token name = Advance();
            Advance();
            if (LooksLikeRegister(name.Text))
            {
                throw new ParseError(name, $"'{name.Text}' is a register name and can't be a label");
            }
            Statements.Add(new LabelStatement(name.Text, name.Line, name.Column));
        }

        Token first = Peek();
        if (first.Kind == TokenKind.Identifier)
        {
            ParseInstruction();
        }
        else if (first.Kind == TokenKind.Directive)
        {
            ParseDirective();
        }
        else if (!AtEndOfLine())
        {
            throw new ParseError(first, $"expected an instruction, directive, or label but found {Describe(first)}");
        }

        ExpectEndOfLine();
    }

    // SUMMARY:
    // Parses an instruction. If it's in OpcodeTable, its operands must match its shape, or
    // it's reported and left out.
    private void ParseInstruction()
    {
        Token mnemonic = Advance();
        InstructionStatement instruction = new InstructionStatement(
            mnemonic.Text.ToLowerInvariant(), ParseOperandList(), mnemonic.Line, mnemonic.Column);

        if (OpcodeTable.TryGetByMnemonic(instruction.Mnemonic, out OpcodeInfo? info))
        {
            string? mismatch = OperandRules.Mismatch(instruction, OperandRules.For(info.OperandShape));
            if (mismatch != null)
            {
                Report(mismatch, mnemonic.Line, mnemonic.Column);
                return;
            }
        }
        Statements.Add(instruction);
    }

    // SUMMARY:
    // Parses a directive and its arguments. The arguments are checked later.
    private void ParseDirective()
    {
        Token name = Advance();
        Statements.Add(new DirectiveStatement(name.Text.ToLowerInvariant(), ParseOperandList(), name.Line, name.Column));
    }

    // SUMMARY:
    // Parses zero or more operands separated by commas, up to the end of the line.
    private List<Operand> ParseOperandList()
    {
        List<Operand> operands = new List<Operand>();
        if (AtEndOfLine())
        {
            return operands;
        }

        operands.Add(ParseOperand());
        while (Peek().Kind == TokenKind.Comma)
        {
            Advance();
            operands.Add(ParseOperand());
        }

        if (!AtEndOfLine())
        {
            throw new ParseError(Peek(), $"expected ',' or end of line but found {Describe(Peek())}");
        }
        return operands;
    }

    // SUMMARY:
    // Parses one operand: a register, a label, a number or char (with an optional minus),
    // a memory operand, or a string.
    private Operand ParseOperand()
    {
        Token token = Peek();
        switch (token.Kind)
        {
            case TokenKind.Identifier:
                Advance();
                if (TryParseRegister(token.Text, out int register))
                {
                    return new RegisterOperand(register, token.Line, token.Column);
                }
                if (LooksLikeRegister(token.Text))
                {
                    throw new ParseError(token, $"unknown register '{token.Text}'");
                }
                return new LabelOperand(token.Text, token.Line, token.Column);
            case TokenKind.Number:
            case TokenKind.Char:
            case TokenKind.Minus:
                return new ImmediateOperand(ParseSignedNumber(), token.Line, token.Column);
            case TokenKind.LBracket:
                return ParseMemoryOperand();
            case TokenKind.String:
                Advance();
                return new StringOperand(token.Text, token.Line, token.Column);
            default:
                throw new ParseError(token, $"expected an operand but found {Describe(token)}");
        }
    }

    // SUMMARY:
    // Parses [reg], [reg+n], or [reg-n].
    private MemoryOperand ParseMemoryOperand()
    {
        Token open = Advance();
        Token baseToken = Peek();
        if (baseToken.Kind != TokenKind.Identifier || !TryParseRegister(baseToken.Text, out int baseRegister))
        {
            throw new ParseError(baseToken, $"expected a base register after '[' but found {Describe(baseToken)}");
        }
        Advance();

        long offset = 0;
        if (Peek().Kind == TokenKind.Plus)
        {
            Advance();
            offset = ParseSignedNumber();
        }
        else if (Peek().Kind == TokenKind.Minus)
        {
            offset = ParseSignedNumber();
        }

        if (Peek().Kind != TokenKind.RBracket)
        {
            throw new ParseError(Peek(), $"expected ']' but found {Describe(Peek())}");
        }
        Advance();
        return new MemoryOperand(baseRegister, offset, open.Line, open.Column);
    }

    // SUMMARY:
    // Parses a number or char with an optional minus in front. A positive value keeps its
    // 64-bit pattern (see ImmediateOperand). A negative one must fit in a long, so the
    // smallest allowed is -0x8000000000000000.
    private long ParseSignedNumber()
    {
        bool negative = false;
        if (Peek().Kind == TokenKind.Minus)
        {
            Advance();
            negative = true;
        }

        Token number = Peek();
        if (number.Kind != TokenKind.Number && number.Kind != TokenKind.Char)
        {
            throw new ParseError(number, $"expected a number but found {Describe(number)}");
        }
        Advance();

        if (!negative)
        {
            return unchecked((long)number.Value);
        }
        if (number.Value > 0x8000000000000000UL)
        {
            throw new ParseError(number, $"-{number.Text} is too small for 64 bits");
        }
        return unchecked(-(long)number.Value);
    }

    // SUMMARY:
    // Consumes the Newline at the end of a statement. End of file also counts.
    private void ExpectEndOfLine()
    {
        if (Peek().Kind == TokenKind.Newline)
        {
            Advance();
            return;
        }
        if (Peek().Kind != TokenKind.EndOfFile)
        {
            throw new ParseError(Peek(), $"expected end of line but found {Describe(Peek())}");
        }
    }

    // SUMMARY:
    // Error recovery: skips every token up to and including the next Newline.
    private void SkipToNextLine()
    {
        while (Peek().Kind != TokenKind.Newline && Peek().Kind != TokenKind.EndOfFile)
        {
            Advance();
        }
        if (Peek().Kind == TokenKind.Newline)
        {
            Advance();
        }
    }

    // SUMMARY:
    // Adds an error, unless the lexer already reported an error on that line.
    private void Report(string message, int line, int column)
    {
        if (!LinesWithLexerErrors.Contains(line))
        {
            Diagnostics.Add(new Diagnostic(message, line, column));
        }
    }

    // SUMMARY:
    // True for real register names and for names that look like one, like r16 or r01. So r16
    // gives "unknown register" instead of quietly becoming a label, and neither can be a label.
    private static bool LooksLikeRegister(string name)
    {
        if (TryParseRegister(name, out _))
        {
            return true;
        }
        if (name.Length < 2 || (name[0] != 'r' && name[0] != 'R'))
        {
            return false;
        }
        for (int i = 1; i < name.Length; i++)
        {
            if (name[i] < '0' || name[i] > '9')
            {
                return false;
            }
        }
        return true;
    }

    // SUMMARY:
    // How a token is named in error messages: 'text', or "end of line" / "end of file".
    private static string Describe(Token token)
    {
        if (token.Kind == TokenKind.Newline)
        {
            return "end of line";
        }
        if (token.Kind == TokenKind.EndOfFile)
        {
            return "end of file";
        }
        return $"'{token.Text}'";
    }

    // SUMMARY:
    // True if the next token ends the statement.
    private bool AtEndOfLine()
    {
        return Peek().Kind == TokenKind.Newline || Peek().Kind == TokenKind.EndOfFile;
    }

    // SUMMARY:
    // Returns the next token without consuming it. The list always ends with EndOfFile, so
    // reading past the end just keeps returning it.
    private Token Peek()
    {
        return Tokens[Math.Min(Position, Tokens.Count - 1)];
    }

    // SUMMARY:
    // Returns the token after the next one, without consuming anything.
    private Token PeekNext()
    {
        return Tokens[Math.Min(Position + 1, Tokens.Count - 1)];
    }

    // SUMMARY:
    // Consumes the next token and returns it.
    private Token Advance()
    {
        Token token = Peek();
        if (Position < Tokens.Count - 1)
        {
            Position++;
        }
        return token;
    }

    // SUMMARY:
    // Thrown inside a line when it can't be parsed. Parse catches it, reports it, and skips
    // to the next line. Token is where the problem is.
    private class ParseError : Exception
    {
        public Token Token { get; }

        public ParseError(Token token, string message) : base(message)
        {
            Token = token;
        }
    }
}
