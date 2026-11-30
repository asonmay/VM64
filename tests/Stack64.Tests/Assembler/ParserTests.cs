using Stack64.Assembler;

namespace Stack64.Tests.Assembler;

// SUMMARY:
// Tests for Parser: statements, every operand kind, shape checks, and error recovery.
public class ParserTests
{
    // SUMMARY:
    // Lexes and parses the source, returning the statements and every diagnostic.
    private static List<Statement> Parse(string source, out List<Diagnostic> diagnostics)
    {
        diagnostics = new List<Diagnostic>();
        List<Token> tokens = new Lexer(source, diagnostics).Tokenize();
        return new Parser(tokens, diagnostics).Parse();
    }

    // SUMMARY:
    // Parses a source that should have no errors.
    private static List<Statement> Parse(string source)
    {
        List<Statement> statements = Parse(source, out List<Diagnostic> diagnostics);
        Assert.Empty(diagnostics);
        return statements;
    }

    // SUMMARY:
    // Parses a single instruction line and returns its operands.
    private static List<Operand> OperandsOf(string source)
    {
        return Assert.IsType<InstructionStatement>(Assert.Single(Parse(source))).Operands;
    }

    // SUMMARY:
    // Checks a label on its own line, a label with an instruction, and a directive, with lines.
    [Fact]
    public void Parse_LabelsInstructionsAndDirectives()
    {
        List<Statement> statements = Parse("start:\n// comment\n\nloop: addi r1, r1, -1\n  .align 8\n");

        Assert.Equal(4, statements.Count);
        Assert.Equal("start", Assert.IsType<LabelStatement>(statements[0]).Name);
        Assert.Equal(1, statements[0].Line);
        Assert.Equal("loop", Assert.IsType<LabelStatement>(statements[1]).Name);
        InstructionStatement addi = Assert.IsType<InstructionStatement>(statements[2]);
        Assert.Equal("addi", addi.Mnemonic);
        Assert.Equal(4, addi.Line);
        Assert.Equal(7, addi.Column);
        DirectiveStatement align = Assert.IsType<DirectiveStatement>(statements[3]);
        Assert.Equal(".align", align.Name);
        Assert.Equal(8, Assert.IsType<ImmediateOperand>(Assert.Single(align.Arguments)).Value);
    }

    // SUMMARY:
    // Checks registers (including aliases), immediates, chars, labels, and address targets.
    [Fact]
    public void Parse_OperandKinds()
    {
        List<Operand> beq = OperandsOf("beq r1, sp, done");
        Assert.Equal(1, Assert.IsType<RegisterOperand>(beq[0]).Register);
        Assert.Equal(15, Assert.IsType<RegisterOperand>(beq[1]).Register);
        Assert.Equal("done", Assert.IsType<LabelOperand>(beq[2]).Name);

        Assert.Equal(-5, Assert.IsType<ImmediateOperand>(OperandsOf("addi r1, r0, -5")[2]).Value);
        Assert.Equal(65, Assert.IsType<ImmediateOperand>(OperandsOf("addi r1, r0, 'A'")[2]).Value);
        Assert.Equal(0x1044, Assert.IsType<ImmediateOperand>(OperandsOf("blt r1, r7, 0x1044")[2]).Value);
        Assert.Equal(14, Assert.IsType<RegisterOperand>(Assert.Single(OperandsOf("jr lr"))).Register);
    }

    // SUMMARY:
    // Checks the three memory operand forms.
    [Theory]
    [InlineData("ld64 r1, [sp]", 0L)]
    [InlineData("ld64 r1, [sp+8]", 8L)]
    [InlineData("ld64 r1, [sp-8]", -8L)]
    public void Parse_MemoryOperands(string source, long expectedOffset)
    {
        MemoryOperand memory = Assert.IsType<MemoryOperand>(OperandsOf(source)[1]);

        Assert.Equal(15, memory.Base);
        Assert.Equal(expectedOffset, memory.Offset);
    }

    // SUMMARY:
    // Checks that mnemonics, registers, and directives ignore case but labels keep theirs.
    [Fact]
    public void Parse_CaseRules()
    {
        List<Statement> statements = Parse("Loop: ADDI R1, SP, 1\n.ASCIZ \"hi\"\nJMP Loop");

        Assert.Equal("Loop", Assert.IsType<LabelStatement>(statements[0]).Name);
        Assert.Equal("addi", Assert.IsType<InstructionStatement>(statements[1]).Mnemonic);
        DirectiveStatement asciz = Assert.IsType<DirectiveStatement>(statements[2]);
        Assert.Equal(".asciz", asciz.Name);
        Assert.Equal("hi", Assert.IsType<StringOperand>(Assert.Single(asciz.Arguments)).Value);
        Assert.Equal("Loop", Assert.IsType<LabelOperand>(Assert.Single(((InstructionStatement)statements[3]).Operands)).Name);
    }

    // SUMMARY:
    // Checks that unknown mnemonics (pseudo-instructions) are let through without a shape check.
    [Fact]
    public void Parse_PseudoInstructionsPassThrough()
    {
        List<Operand> li = OperandsOf("li r1, message");

        Assert.IsType<RegisterOperand>(li[0]);
        Assert.Equal("message", Assert.IsType<LabelOperand>(li[1]).Name);
    }

    // SUMMARY:
    // Checks the 64-bit edges: the largest unsigned value is kept as its bit pattern, and the
    // most negative long is allowed.
    [Fact]
    public void Parse_SixtyFourBitEdges()
    {
        DirectiveStatement quad = Assert.IsType<DirectiveStatement>(Assert.Single(Parse(".quad 0xFFFFFFFFFFFFFFFF, -0x8000000000000000")));

        Assert.Equal(-1L, Assert.IsType<ImmediateOperand>(quad.Arguments[0]).Value);
        Assert.Equal(long.MinValue, Assert.IsType<ImmediateOperand>(quad.Arguments[1]).Value);
    }

    // SUMMARY:
    // Checks each syntax error's message and that it points at line 2.
    [Theory]
    [InlineData("addi r1 r2, 5", "expected ',' or end of line but found 'r2'")]
    [InlineData("addi r1, r16, 5", "unknown register 'r16'")]
    [InlineData("addi r1, r2", "addi expects register, register, immediate but got register, register")]
    [InlineData("ld64 r1, r2", "ld64 expects register, memory operand but got register, register")]
    [InlineData("halt r1", "halt expects no operands but got register")]
    [InlineData("sp: halt", "'sp' is a register name and can't be a label")]
    [InlineData("ld64 r1, [5]", "expected a base register after '[' but found '5'")]
    [InlineData("ld64 r1, [sp+8", "expected ']' but found end of line")]
    [InlineData("addi r1, r0,", "expected an operand but found end of line")]
    [InlineData(", halt", "expected an instruction, directive, or label but found ','")]
    [InlineData(".quad -0x8000000000000001", "-0x8000000000000001 is too small for 64 bits")]
    public void Parse_ErrorsHaveMessageAndLine(string badLine, string expectedMessage)
    {
        Parse("halt\n" + badLine + "\nhalt", out List<Diagnostic> diagnostics);

        Diagnostic error = Assert.Single(diagnostics);
        Assert.Equal(expectedMessage, error.Message);
        Assert.Equal(2, error.Line);
    }

    // SUMMARY:
    // Checks that two bad lines give two errors and the good lines around them still parse.
    [Fact]
    public void Parse_RecoversAfterBadLines()
    {
        List<Statement> statements = Parse("addi r1 r2, 5\nhalt\nadd r1, r2\nsys 1", out List<Diagnostic> diagnostics);

        Assert.Equal(new[] { 1, 3 }, diagnostics.Select(d => d.Line));
        Assert.Equal(new[] { "halt", "sys" }, statements.Cast<InstructionStatement>().Select(s => s.Mnemonic));
    }

    // SUMMARY:
    // Checks that a label is kept even when the rest of its line is bad, so later uses of it
    // don't also fail.
    [Fact]
    public void Parse_KeepsLabelWhenRestOfLineFails()
    {
        List<Statement> statements = Parse("loop: addi r1,, 1", out List<Diagnostic> diagnostics);

        Assert.Single(diagnostics);
        Assert.Equal("loop", Assert.IsType<LabelStatement>(Assert.Single(statements)).Name);
    }

    // SUMMARY:
    // Checks that a line the lexer already reported doesn't get a second error from the parser.
    [Fact]
    public void Parse_DoesNotRepeatLexerErrors()
    {
        Parse("addi r1, r0, 0x\nhalt", out List<Diagnostic> diagnostics);

        Assert.Equal("bad number literal '0x'", Assert.Single(diagnostics).Message);
    }
}
