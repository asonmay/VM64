using Stack64.Assembler;
using Stack64.VM;
using Stack64.VM.IO;
using static Stack64.Tests.VM.TestPrograms;

namespace Stack64.Tests.Assembler;

// SUMMARY:
// Tests for pseudo-instructions: each expands to exactly its real instructions, li picks the
// right size and value, the spec's example programs run, and errors keep their line.
public class PseudoInstructionTests
{
    // SUMMARY:
    // Assembles a source that should have no errors.
    private static AssemblyResult Assemble(string source)
    {
        AssemblyResult result = ProgramAssembler.Assemble(source);
        Assert.Empty(result.Diagnostics);
        return result;
    }

    // SUMMARY:
    // Assembles and runs a program to halt, returning the machine.
    private static Machine Run(string source, BufferedSystemIO io)
    {
        Machine machine = new Machine(MemorySize, io);
        machine.LoadProgram(Assemble(source).Binary);
        Assert.Equal(StopReason.Halted, machine.Run(StepLimit).Reason);
        return machine;
    }

    // SUMMARY:
    // Checks each pseudo-instruction assembles to the same bytes as its expansion.
    [Theory]
    [InlineData("nop", "addi r0, r0, 0")]
    [InlineData("mov r1, r10", "add r1, r10, r0")]
    [InlineData("subi r1, r1, 1", "addi r1, r1, -1")]
    [InlineData("subi r1, r1, -32767", "addi r1, r1, 32767")]
    [InlineData("not r2, r2", "xori r2, r2, -1")]
    [InlineData("neg r3, r3", "sub r3, r0, r3")]
    [InlineData("bgt r1, r2, 0x1000", "blt r2, r1, 0x1000")]
    [InlineData("ble r1, r2, 0x1000", "bge r2, r1, 0x1000")]
    [InlineData("bgtu r1, r2, 0x1000", "bltu r2, r1, 0x1000")]
    [InlineData("bleu r1, r2, 0x1000", "bgeu r2, r1, 0x1000")]
    [InlineData("beqz r1, 0x1000", "beq r1, r0, 0x1000")]
    [InlineData("bnez r1, 0x1000", "bne r1, r0, 0x1000")]
    [InlineData("ret", "jr lr")]
    [InlineData("li r1, 5", "addi r1, r0, 5")]
    [InlineData("li r1, -1", "addi r1, r0, -1")]
    [InlineData("li r1, 0x12345", "movz r1, 0x2345, 0\nmovk r1, 0x1, 16")]
    [InlineData("li r1, 0x10000", "movz r1, 0x1, 16")]
    public void Assemble_PseudoMatchesExpansion(string pseudo, string expansion)
    {
        Assert.Equal(Assemble(expansion).Binary, Assemble(pseudo).Binary);
    }

    // SUMMARY:
    // Checks li's instruction count and the value it actually loads when run.
    [Theory]
    [InlineData("5", 5L, 1)]
    [InlineData("-1", -1L, 1)]
    [InlineData("-32768", -32768L, 1)]
    [InlineData("32768", 32768L, 1)]
    [InlineData("0x12345", 0x12345L, 2)]
    [InlineData("0x123456789ABCDEF0", 0x123456789ABCDEF0L, 4)]
    [InlineData("-100000", -100000L, 4)]
    [InlineData("0x7FFF000000000000", 0x7FFF000000000000L, 1)]
    public void Assemble_LiLoadsValue(string value, long expected, int instructionCount)
    {
        string source = $"li r1, {value}\nhalt";

        Machine machine = Run(source, new BufferedSystemIO());

        Assert.Equal(instructionCount + 1, Assemble(source).Binary.Length / 4);
        Assert.Equal((ulong)expected, machine.GetRegister(1));
    }

    // SUMMARY:
    // Checks li with a label is always 2 instructions and loads the address, even forward.
    [Fact]
    public void Assemble_LiLoadsLabelAddress()
    {
        string source = "li r1, data\nhalt\n.align 8\ndata: .quad 7";

        AssemblyResult result = Assemble(source);
        Machine machine = Run(source, new BufferedSystemIO());

        Assert.Equal(0x1010UL, result.Symbols["data"]);
        Assert.Equal(0x1010UL, machine.GetRegister(1));
    }

    // SUMMARY:
    // Checks the hello world program from docs/assembly.md §13, exactly as written there.
    [Fact]
    public void Assemble_SpecHelloWorld()
    {
        string source =
            "// Prints \"Hello, world!\" and a newline, then stops.\n" +
            "main:\n" +
            "    li   r1, message        // r1 = address of the string\n" +
            "    li   r2, 14             // r2 = length in bytes\n" +
            "    sys  4                  // print string\n" +
            "    halt\n" +
            "\n" +
            "message:\n" +
            "    .ascii \"Hello, world!\\n\"\n";
        BufferedSystemIO io = new BufferedSystemIO();

        Run(source, io);

        Assert.Equal("Hello, world!\n", io.Output);
    }

    // SUMMARY:
    // Checks the array-sum program from docs/assembly.md §13, which uses li, mov, beqz, subi,
    // call, and ret together with .align and .quad.
    [Fact]
    public void Assemble_SpecArraySum()
    {
        string source =
            "main:\n" +
            "    li   r1, numbers\n" +
            "    li   r2, 5\n" +
            "    call sum\n" +
            "    sys  2\n" +
            "    li   r1, '\\n'\n" +
            "    sys  1\n" +
            "    halt\n" +
            "sum:\n" +
            "    mov  r7, r0\n" +
            "sum_loop:\n" +
            "    beqz r2, sum_done\n" +
            "    ld64 r8, [r1]\n" +
            "    add  r7, r7, r8\n" +
            "    addi r1, r1, 8\n" +
            "    subi r2, r2, 1\n" +
            "    jmp  sum_loop\n" +
            "sum_done:\n" +
            "    mov  r1, r7\n" +
            "    ret\n" +
            "    .align 8\n" +
            "numbers:\n" +
            "    .quad 10, 20, 30, 40, -5\n";
        BufferedSystemIO io = new BufferedSystemIO();

        Run(source, io);

        Assert.Equal("95\n", io.Output);
    }

    // SUMMARY:
    // Checks pseudo-instruction errors, including ones found later in pass 2, report the
    // pseudo's own line (line 7).
    [Theory]
    [InlineData("subi r1, r1, -32768", "-32768 is out of range for subi (-32767 to 32768)")]
    [InlineData("mov r1", "mov expects register, register but got register")]
    [InlineData("li r1, r2", "li expects register, immediate or label but got register, register")]
    [InlineData("ret r1", "ret expects no operands but got register")]
    [InlineData("bgt r1, r2, nowhere", "undefined label 'nowhere'")]
    [InlineData("li r1, nowhere", "undefined label 'nowhere'")]
    public void Assemble_PseudoErrorsKeepTheirLine(string badLine, string expectedMessage)
    {
        string source = "halt\nhalt\nhalt\nhalt\nhalt\nhalt\n" + badLine + "\n";

        Diagnostic error = Assert.Single(ProgramAssembler.Assemble(source).Diagnostics);

        Assert.Equal(expectedMessage, error.Message);
        Assert.Equal(7, error.Line);
    }
}
