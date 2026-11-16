using Stack64.Core.Isa;

namespace Stack64.Tests.Core;

// SUMMARY:
// Tests for InstructionDecoder: legal words decode to the right fields, and illegal words are rejected.
public class InstructionDecoderTests
{
    // SUMMARY:
    // Checks that legal words decode to the right opcode and fields. The words were
    // worked out by hand from the formats in docs/isa.md.
    // Columns: word, opcode, rd, rs, rt, imm.
    [Theory]
    [InlineData(0x00000000u, Opcode.Halt, 0, 0, 0, 0L)]
    [InlineData(0x10123000u, Opcode.Add, 1, 2, 3, 0L)]
    [InlineData(0x20100005u, Opcode.Addi, 1, 0, 0, 5L)]
    [InlineData(0x2011FFFFu, Opcode.Addi, 1, 1, 0, -1L)]
    [InlineData(0x20127FFFu, Opcode.Addi, 1, 2, 0, 32767L)]
    [InlineData(0x2E11FFFFu, Opcode.Movz, 1, 1, 0, 65535L)]
    [InlineData(0x2F23FFFFu, Opcode.Movk, 2, 3, 0, 65535L)]
    [InlineData(0x0100FFFFu, Opcode.Sys, 0, 0, 0, 65535L)]
    [InlineData(0x361F0008u, Opcode.Ld64, 1, 15, 0, 8L)]
    [InlineData(0x3B3FFFF8u, Opcode.St64, 3, 15, 0, -8L)]
    [InlineData(0x4012FFFEu, Opcode.Beq, 0, 1, 2, -2L)]
    [InlineData(0x41120003u, Opcode.Bne, 0, 1, 2, 3L)]
    [InlineData(0x50FFFFFFu, Opcode.Jmp, 0, 0, 0, -1L)]
    [InlineData(0x51800000u, Opcode.Call, 0, 0, 0, -8388608L)]
    [InlineData(0x517FFFFFu, Opcode.Call, 0, 0, 0, 8388607L)]
    [InlineData(0x520E0000u, Opcode.Jr, 0, 14, 0, 0L)]
    public void TryDecode_DecodesLegalWord(uint word, Opcode opcode, int rd, int rs, int rt, long imm)
    {
        Assert.True(InstructionDecoder.TryDecode(word, out DecodedInstruction instruction));

        Assert.Equal(opcode, instruction.Opcode);
        Assert.Equal(rd, instruction.Rd);
        Assert.Equal(rs, instruction.Rs);
        Assert.Equal(rt, instruction.Rt);
        Assert.Equal(imm, instruction.Imm);
    }

    // SUMMARY:
    // Checks that illegal words are rejected: reserved opcodes, nonzero unused fields,
    // and a movz shift above 3.
    [Theory]
    [InlineData(0x21000000u)]
    [InlineData(0xFF000000u)]
    [InlineData(0x00000001u)]
    [InlineData(0x10123001u)]
    [InlineData(0x521E0000u)]
    [InlineData(0x520E1000u)]
    [InlineData(0x2E14FFFFu)]
    [InlineData(0x01100001u)]
    public void TryDecode_RejectsIllegalWord(uint word)
    {
        Assert.False(InstructionDecoder.TryDecode(word, out _));
    }
}
