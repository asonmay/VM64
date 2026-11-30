using System.Buffers.Binary;
using Stack64.Assembler;
using Stack64.Core.Isa;
using Stack64.VM;
using Stack64.VM.IO;
using static Stack64.Tests.VM.TestPrograms;

namespace Stack64.Tests.Assembler;

// SUMMARY:
// Tests for ProgramAssembler: source text assembles to the same bytes as hand-encoded
// programs, runs on the VM, records symbols, and reports each kind of error.
public class ProgramAssemblerTests
{
    // SUMMARY:
    // Encodes instructions into little-endian bytes, the way TestPrograms loads them.
    private static byte[] Encode(params DecodedInstruction[] instructions)
    {
        byte[] bytes = new byte[instructions.Length * 4];
        for (int i = 0; i < instructions.Length; i++)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(i * 4), InstructionEncoder.Encode(instructions[i]));
        }
        return bytes;
    }

    // SUMMARY:
    // Assembles a source that should have no errors.
    private static AssemblyResult Assemble(string source)
    {
        AssemblyResult result = ProgramAssembler.Assemble(source);
        Assert.Empty(result.Diagnostics);
        return result;
    }

    // SUMMARY:
    // Loads a binary into a new machine and runs it to halt.
    private static Machine RunBinary(byte[] binary, BufferedSystemIO io)
    {
        Machine machine = new Machine(MemorySize, io);
        machine.LoadProgram(binary);
        Assert.Equal(StopReason.Halted, machine.Run(StepLimit).Reason);
        return machine;
    }

    // SUMMARY:
    // Checks that the countdown program from ProgramTests, written as text, assembles to the
    // exact same bytes as the hand-encoded version and prints the same output.
    [Fact]
    public void Assemble_Countdown_MatchesHandEncodingAndRuns()
    {
        string source =
            "        addi r10, r0, 10\n" +
            "loop:   add  r1, r10, r0\n" +
            "        sys  2\n" +
            "        addi r1, r0, '\\n'\n" +
            "        sys  1\n" +
            "        addi r10, r10, -1\n" +
            "        bne  r10, r0, loop\n" +
            "        halt\n";
        byte[] expected = Encode(
            I(Opcode.Addi, rd: 10, rs: 0, imm: 10),
            R(Opcode.Add, rd: 1, rs: 10, rt: 0),
            Sys(Syscall.PrintInt),
            I(Opcode.Addi, rd: 1, rs: 0, imm: '\n'),
            Sys(Syscall.PrintChar),
            I(Opcode.Addi, rd: 10, rs: 10, imm: -1),
            B(Opcode.Bne, rs: 10, rt: 0, offset: -5),
            Halt());

        AssemblyResult result = Assemble(source);
        BufferedSystemIO io = new BufferedSystemIO();
        RunBinary(result.Binary, io);

        Assert.Equal(expected, result.Binary);
        Assert.Equal("10\n9\n8\n7\n6\n5\n4\n3\n2\n1\n", io.Output);
    }

    // SUMMARY:
    // Checks a forward branch, a call to a label defined later, a backward loop, and a return.
    [Fact]
    public void Assemble_ForwardBackwardAndCall()
    {
        string source =
            "      addi r1, r0, 3\n" +
            "      beq  r0, r0, skip\n" +
            "      addi r1, r0, 99\n" +
            "skip: call countdown\n" +
            "      halt\n" +
            "countdown:\n" +
            "      addi r1, r1, -1\n" +
            "      bne  r1, r0, countdown\n" +
            "      jr   lr\n";
        byte[] expected = Encode(
            I(Opcode.Addi, rd: 1, rs: 0, imm: 3),
            B(Opcode.Beq, rs: 0, rt: 0, offset: 2),
            I(Opcode.Addi, rd: 1, rs: 0, imm: 99),
            J(Opcode.Call, offset: 2),
            Halt(),
            I(Opcode.Addi, rd: 1, rs: 1, imm: -1),
            B(Opcode.Bne, rs: 1, rt: 0, offset: -1),
            R(Opcode.Jr, rd: 0, rs: 14, rt: 0));

        AssemblyResult result = Assemble(source);
        Machine machine = RunBinary(result.Binary, new BufferedSystemIO());

        Assert.Equal(expected, result.Binary);
        Assert.Equal(0UL, machine.GetRegister(1));
    }

    // SUMMARY:
    // Checks every operand shape encodes to the same word as Core's encoder, including the
    // movz shift field, a memory operand, and a jump to an absolute address.
    [Fact]
    public void Assemble_EveryShape()
    {
        string source =
            "halt\n" +
            "sub r4, r0, r4\n" +
            "slli r4, r4, 63\n" +
            "movk r1, 0xDEAD, 48\n" +
            "st64 lr, [sp-8]\n" +
            "bltu r1, r2, 0x1000\n" +
            "jmp 0x1000\n" +
            "callr r9\n" +
            "sys 65535\n";
        byte[] expected = Encode(
            Halt(),
            R(Opcode.Sub, rd: 4, rs: 0, rt: 4),
            I(Opcode.Slli, rd: 4, rs: 4, imm: 63),
            I(Opcode.Movk, rd: 1, rs: 3, imm: 0xDEAD),
            I(Opcode.St64, rd: 14, rs: 15, imm: -8),
            B(Opcode.Bltu, rs: 1, rt: 2, offset: -5),
            J(Opcode.Jmp, offset: -6),
            R(Opcode.Callr, rd: 0, rs: 9, rt: 0),
            new DecodedInstruction(Opcode.Sys, 0, 0, 0, 65535));

        Assert.Equal(expected, Assemble(source).Binary);
    }

    // SUMMARY:
    // Checks the symbol table: a label on its own line gets the next instruction's address,
    // two labels can share an address, and names keep their case.
    [Fact]
    public void Assemble_RecordsSymbols()
    {
        AssemblyResult result = Assemble("start: halt\nLoop:\nloop:\n  halt\nend: halt\n");

        Assert.Equal(0x1000UL, result.Symbols["start"]);
        Assert.Equal(0x1004UL, result.Symbols["Loop"]);
        Assert.Equal(0x1004UL, result.Symbols["loop"]);
        Assert.Equal(0x1008UL, result.Symbols["end"]);
    }

    // SUMMARY:
    // Checks each assembler error: its message, that it's on line 2, and that it means no binary.
    [Theory]
    [InlineData("halt: halt", "Duplicate label 'halt'")]
    [InlineData("jmp nowhere", "undefined label 'nowhere'")]
    [InlineData("addi r1, r0, 32768", "32768 is out of range for addi (-32768 to 32767)")]
    [InlineData("andi r1, r0, -32769", "-32769 is out of range for andi (-32768 to 32767)")]
    [InlineData("slli r1, r1, 64", "64 is out of range for slli (0 to 63)")]
    [InlineData("movz r1, 65536, 0", "65536 is out of range for movz (0 to 65535)")]
    [InlineData("movz r1, 1, 8", "movz shift must be 0, 16, 32, or 48 but got 8")]
    [InlineData("ld64 r1, [sp+32768]", "32768 is out of range for a memory offset (-32768 to 32767)")]
    [InlineData("sys -1", "-1 is out of range for sys (0 to 65535)")]
    [InlineData("beq r1, r0, 0x1002", "beq target 0x1002 is not a multiple of 4")]
    [InlineData("beq r1, r0, 0x30000", "beq target 0x30000 is out of range")]
    [InlineData("call 0x4000000", "call target 0x4000000 is out of range")]
    [InlineData("adi r1, r0, 1", "unknown mnemonic 'adi'")]
    public void Assemble_ErrorsHaveMessageAndLine(string badLine, string expectedMessage)
    {
        AssemblyResult result = ProgramAssembler.Assemble("halt: halt\n" + badLine + "\nhalt");

        Diagnostic error = Assert.Single(result.Diagnostics);
        Assert.Equal(expectedMessage, error.Message);
        Assert.Equal(2, error.Line);
        Assert.Empty(result.Binary);
    }

    // SUMMARY:
    // Checks that range errors point at the operand's column, not the start of the line.
    [Fact]
    public void Assemble_ErrorPointsAtOperand()
    {
        Diagnostic error = Assert.Single(ProgramAssembler.Assemble("addi r1, r0, 99999").Diagnostics);

        Assert.Equal(1, error.Line);
        Assert.Equal(14, error.Column);
    }

    // SUMMARY:
    // Checks that lexer and parser errors come back in the result too, with every error from
    // every line, and that symbols are still returned.
    [Fact]
    public void Assemble_CollectsErrorsFromEveryStage()
    {
        AssemblyResult result = ProgramAssembler.Assemble("ok: addi r1, r0, 0x\naddi r1, r16, 5\njmp missing\n");

        Assert.Equal(new[] { 1, 2, 3 }, result.Diagnostics.Select(d => d.Line));
        Assert.Empty(result.Binary);
        Assert.Equal(0x1000UL, result.Symbols["ok"]);
    }

    // SUMMARY:
    // Checks that an empty source assembles to an empty binary with no errors.
    [Fact]
    public void Assemble_EmptySource()
    {
        Assert.Empty(Assemble("").Binary);
    }
}
