using System.Buffers.Binary;
using Stack64.Assembler;
using Stack64.Core.Isa;

namespace Stack64.Tests.Assembler;

// SUMMARY:
// Tests for Disassembler: one per operand shape, plus negatives, branch targets, and illegal words.
public class DisassemblerTests
{
    private const ulong Address = 0x1000;

    // SUMMARY:
    // Encodes an instruction with Core's encoder and disassembles it at the given address.
    private static string Disassemble(Opcode opcode, int rd = 0, int rs = 0, int rt = 0, long imm = 0, ulong address = Address)
    {
        uint word = InstructionEncoder.Encode(new DecodedInstruction(opcode, rd, rs, rt, imm));
        return Disassembler.Disassemble(word, address);
    }

    // SUMMARY:
    // Checks the exact text for one example of each operand shape.
    [Fact]
    public void Disassemble_FormatsEveryShape()
    {
        Assert.Equal("halt", Disassemble(Opcode.Halt));
        Assert.Equal("add r1, r2, r3", Disassemble(Opcode.Add, rd: 1, rs: 2, rt: 3));
        Assert.Equal("addi r1, r2, 5", Disassemble(Opcode.Addi, rd: 1, rs: 2, imm: 5));
        Assert.Equal("movz r1, 0x1234, 16", Disassemble(Opcode.Movz, rd: 1, rs: 1, imm: 0x1234));
        Assert.Equal("ld64 r1, [sp+8]", Disassemble(Opcode.Ld64, rd: 1, rs: 15, imm: 8));
        Assert.Equal("beq r1, r0, 0x1010", Disassemble(Opcode.Beq, rs: 1, rt: 0, imm: 4));
        Assert.Equal("call 0x1040", Disassemble(Opcode.Call, imm: 16));
        Assert.Equal("jr lr", Disassemble(Opcode.Jr, rs: 14));
        Assert.Equal("sys 1", Disassemble(Opcode.Sys, imm: 1));
    }

    // SUMMARY:
    // Checks that negative immediates and memory offsets print with a minus sign.
    [Fact]
    public void Disassemble_FormatsNegativeValues()
    {
        Assert.Equal("addi r1, r1, -5", Disassemble(Opcode.Addi, rd: 1, rs: 1, imm: -5));
        Assert.Equal("st64 lr, [sp-8]", Disassemble(Opcode.St64, rd: 14, rs: 15, imm: -8));
        Assert.Equal("ld8u r2, [r3+0]", Disassemble(Opcode.Ld8U, rd: 2, rs: 3, imm: 0));
    }

    // SUMMARY:
    // Checks that branch and jump targets are absolute addresses, including backward ones.
    [Fact]
    public void Disassemble_PrintsAbsoluteTargets()
    {
        Assert.Equal("bne r10, r0, 0x1000", Disassemble(Opcode.Bne, rs: 10, rt: 0, imm: -4, address: 0x1010));
        Assert.Equal("jmp 0x1010", Disassemble(Opcode.Jmp, imm: 0, address: 0x1010));
    }

    // SUMMARY:
    // Checks the movz/movk shift is printed as the shift amount, not the 0-3 field value.
    [Theory]
    [InlineData(0, "movk r5, 0xFFFF, 0")]
    [InlineData(2, "movk r5, 0xFFFF, 32")]
    [InlineData(3, "movk r5, 0xFFFF, 48")]
    public void Disassemble_PrintsShiftAmount(int shiftField, string expected)
    {
        Assert.Equal(expected, Disassemble(Opcode.Movk, rd: 5, rs: shiftField, imm: 0xFFFF));
    }

    // SUMMARY:
    // Checks that words that don't decode come out as .word directives.
    [Theory]
    [InlineData(0x6C6C6548u, ".word 0x6C6C6548")]
    [InlineData(0x10123001u, ".word 0x10123001")]
    [InlineData(0x2E450000u, ".word 0x2E450000")]
    public void Disassemble_IllegalWordBecomesWordDirective(uint word, string expected)
    {
        Assert.Equal(expected, Disassembler.Disassemble(word, Address));
    }

    // SUMMARY:
    // Checks that an all-zero word is halt.
    [Fact]
    public void Disassemble_ZeroWordIsHalt()
    {
        Assert.Equal("halt", Disassembler.Disassemble(0x00000000u, Address));
    }

    // SUMMARY:
    // Encodes instructions into little-endian program bytes, then adds any extra bytes at the end.
    private static byte[] Program(byte[] extra, params DecodedInstruction[] instructions)
    {
        byte[] program = new byte[instructions.Length * 4 + extra.Length];
        for (int i = 0; i < instructions.Length; i++)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(program.AsSpan(i * 4), InstructionEncoder.Encode(instructions[i]));
        }
        extra.CopyTo(program, instructions.Length * 4);
        return program;
    }

    // SUMMARY:
    // Checks a small program's listing: addresses, raw hex, and text on every line.
    [Fact]
    public void DisassembleListing_FormatsEachWord()
    {
        byte[] program = Program([],
            new DecodedInstruction(Opcode.Addi, 1, 0, 0, 5),
            new DecodedInstruction(Opcode.Add, 2, 1, 1, 0),
            new DecodedInstruction(Opcode.Halt, 0, 0, 0, 0));

        string expected =
            "0x1000  20100005  addi r1, r0, 5\n" +
            "0x1004  10211000  add r2, r1, r1\n" +
            "0x1008  00000000  halt\n";
        Assert.Equal(expected, Disassembler.DisassembleListing(program, Address));
    }

    // SUMMARY:
    // Checks that 1-3 leftover bytes at the end become a .byte line.
    [Fact]
    public void DisassembleListing_LeftoverBytesBecomeByteDirective()
    {
        byte[] program = Program([0x48, 0x69], new DecodedInstruction(Opcode.Halt, 0, 0, 0, 0));

        string expected =
            "0x1000  00000000  halt\n" +
            "0x1004  4869      .byte 0x48, 0x69\n";
        Assert.Equal(expected, Disassembler.DisassembleListing(program, Address));
    }

    // SUMMARY:
    // Checks that an empty program gives an empty listing.
    [Fact]
    public void DisassembleListing_EmptyProgramIsEmpty()
    {
        Assert.Equal("", Disassembler.DisassembleListing([], Address));
    }

    // SUMMARY:
    // Checks register naming: lr and sp for r14 and r15.
    [Theory]
    [InlineData(0, "r0")]
    [InlineData(13, "r13")]
    [InlineData(14, "lr")]
    [InlineData(15, "sp")]
    public void RegisterName_UsesAliases(int register, string expected)
    {
        Assert.Equal(expected, Disassembler.RegisterName(register));
    }
}
