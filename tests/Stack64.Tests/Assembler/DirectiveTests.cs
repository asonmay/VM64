using Stack64.Assembler;
using Stack64.VM;
using Stack64.VM.IO;
using static Stack64.Tests.VM.TestPrograms;

namespace Stack64.Tests.Assembler;

// SUMMARY:
// Tests for the data directives: exact bytes, alignment, labels on data, instruction
// alignment, and errors.
public class DirectiveTests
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
    // Checks the exact bytes for each directive, little-endian for the multi-byte ones.
    [Theory]
    [InlineData(".byte 1, 0, 0xFF, -1, 'x'", new byte[] { 0x01, 0x00, 0xFF, 0xFF, 0x78 })]
    [InlineData(".half 0x1234, -1", new byte[] { 0x34, 0x12, 0xFF, 0xFF })]
    [InlineData(".word 0xCAFEBABE", new byte[] { 0xBE, 0xBA, 0xFE, 0xCA })]
    [InlineData(".word -2147483648", new byte[] { 0x00, 0x00, 0x00, 0x80 })]
    [InlineData(".quad 0x0102030405060708", new byte[] { 0x08, 0x07, 0x06, 0x05, 0x04, 0x03, 0x02, 0x01 })]
    [InlineData(".quad -1", new byte[] { 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF })]
    [InlineData(".ascii \"hi\"", new byte[] { 0x68, 0x69 })]
    [InlineData(".asciz \"a\\n\\\"\"", new byte[] { 0x61, 0x0A, 0x22, 0x00 })]
    [InlineData(".zero 3", new byte[] { 0x00, 0x00, 0x00 })]
    [InlineData(".zero 0", new byte[] { })]
    public void Assemble_DirectiveBytes(string source, byte[] expected)
    {
        Assert.Equal(expected, Assemble(source).Binary);
    }

    // SUMMARY:
    // Checks .align pads up to the next multiple, and adds nothing when already aligned.
    [Theory]
    [InlineData(".byte 7\n.align 4\n.byte 9", new byte[] { 7, 0, 0, 0, 9 })]
    [InlineData(".word 7\n.align 4\n.byte 9", new byte[] { 7, 0, 0, 0, 9 })]
    [InlineData(".byte 7\n.align 1\n.byte 9", new byte[] { 7, 9 })]
    [InlineData(".byte 7\n.align 8\n.byte 9", new byte[] { 7, 0, 0, 0, 0, 0, 0, 0, 9 })]
    public void Assemble_AlignPads(string source, byte[] expected)
    {
        Assert.Equal(expected, Assemble(source).Binary);
    }

    // SUMMARY:
    // Checks labels after data get the right address, and .word/.quad store label addresses,
    // including a label defined later.
    [Fact]
    public void Assemble_LabelsOnData()
    {
        AssemblyResult result = Assemble(
            "table: .word later, table\n" +
            "msg:   .ascii \"Hello\"\n" +
            "later:\n" +
            "       .quad msg\n");

        Assert.Equal(0x1000UL, result.Symbols["table"]);
        Assert.Equal(0x1008UL, result.Symbols["msg"]);
        Assert.Equal(0x100DUL, result.Symbols["later"]);
        Assert.Equal(new byte[] { 0x0D, 0x10, 0x00, 0x00, 0x00, 0x10, 0x00, 0x00 }, result.Binary[0..8]);
        Assert.Equal(new byte[] { 0x08, 0x10, 0, 0, 0, 0, 0, 0 }, result.Binary[13..21]);
    }

    // SUMMARY:
    // Checks a program that prints a string from its own data, with the address loaded by hand
    // (li comes in task 250).
    [Fact]
    public void Assemble_HelloWorldRuns()
    {
        string source =
            "      movz r1, 0x1010, 0\n" +
            "      addi r2, r0, 14\n" +
            "      sys  4\n" +
            "      halt\n" +
            "      .align 16\n" +
            "msg:  .ascii \"Hello, world!\\n\"\n";
        AssemblyResult result = Assemble(source);
        BufferedSystemIO io = new BufferedSystemIO();
        Machine machine = new Machine(MemorySize, io);
        machine.LoadProgram(result.Binary);

        Assert.Equal(0x1010UL, result.Symbols["msg"]);
        Assert.Equal(StopReason.Halted, machine.Run(StepLimit).Reason);
        Assert.Equal("Hello, world!\n", io.Output);
    }

    // SUMMARY:
    // Checks that an instruction right after an odd-length string is an error, and that
    // .align 4 fixes it.
    [Fact]
    public void Assemble_InstructionMustBeAligned()
    {
        Diagnostic error = Assert.Single(ProgramAssembler.Assemble("msg: .ascii \"hi\"\n     halt").Diagnostics);
        Assert.Equal("instruction at 0x1002 is not 4-byte aligned (add .align 4)", error.Message);
        Assert.Equal(2, error.Line);

        Assert.Equal(new byte[] { 0x68, 0x69, 0, 0, 0, 0, 0, 0 }, Assemble("msg: .ascii \"hi\"\n.align 4\nhalt").Binary);
    }

    // SUMMARY:
    // Checks each directive error's message and that it's on line 2.
    [Theory]
    [InlineData(".byte 256", "256 is out of range for .byte (-128 to 255)")]
    [InlineData(".byte -129", "-129 is out of range for .byte (-128 to 255)")]
    [InlineData(".half 65536", "65536 is out of range for .half (-32768 to 65535)")]
    [InlineData(".word 0x100000000", "4294967296 is out of range for .word (-2147483648 to 4294967295)")]
    [InlineData(".byte", ".byte needs at least one value")]
    [InlineData(".byte r1", ".byte takes numbers")]
    [InlineData(".byte start", ".byte takes numbers")]
    [InlineData(".quad \"hi\"", ".quad takes numbers or labels")]
    [InlineData(".word nowhere", "undefined label 'nowhere'")]
    [InlineData(".ascii 5", ".ascii takes one string")]
    [InlineData(".asciz", ".asciz takes one string")]
    [InlineData(".zero -1", "-1 is out of range for .zero (0 to 16777216)")]
    [InlineData(".zero 1, 2", ".zero takes one number")]
    [InlineData(".align 3", ".align needs a power of 2 but got 3")]
    [InlineData(".align 0", "0 is out of range for .align (1 to 16777216)")]
    [InlineData(".string \"hi\"", "unknown directive '.string'")]
    public void Assemble_DirectiveErrors(string badLine, string expectedMessage)
    {
        AssemblyResult result = ProgramAssembler.Assemble("start: halt\n" + badLine + "\n");

        Diagnostic error = Assert.Single(result.Diagnostics);
        Assert.Equal(expectedMessage, error.Message);
        Assert.Equal(2, error.Line);
        Assert.Empty(result.Binary);
    }
}
