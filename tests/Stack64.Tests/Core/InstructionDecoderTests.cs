using Stack64.Core.Isa;

namespace Stack64.Tests.Core;

public class InstructionDecoderTests
{
    /// <summary>
    /// Checks that legal words decode to the right opcode and fields. The words were
    /// worked out by hand from the formats in docs/isa.md.
    /// Columns: word, opcode, rd, rs, rt, imm.
    /// </summary>
    [Theory]
    [InlineData(0x00000000u, Opcode.Halt, 0, 0, 0, 0L)]        // halt
    [InlineData(0x10123000u, Opcode.Add, 1, 2, 3, 0L)]         // add r1, r2, r3
    [InlineData(0x20100005u, Opcode.Addi, 1, 0, 0, 5L)]        // addi r1, r0, 5
    [InlineData(0x2011FFFFu, Opcode.Addi, 1, 1, 0, -1L)]       // addi r1, r1, -1   (sign extension)
    [InlineData(0x20127FFFu, Opcode.Addi, 1, 2, 0, 32767L)]    // largest positive immediate
    [InlineData(0x2E11FFFFu, Opcode.Movz, 1, 1, 0, 65535L)]    // movz r1, 0xFFFF, 16   (unsigned, rs = shift)
    [InlineData(0x2F23FFFFu, Opcode.Movk, 2, 3, 0, 65535L)]    // movk r2, 0xFFFF, 48
    [InlineData(0x0100FFFFu, Opcode.Sys, 0, 0, 0, 65535L)]     // sys 65535   (unsigned)
    [InlineData(0x361F0008u, Opcode.Ld64, 1, 15, 0, 8L)]       // ld64 r1, [r15+8]
    [InlineData(0x3B3FFFF8u, Opcode.St64, 3, 15, 0, -8L)]      // st64 r3, [r15-8]
    [InlineData(0x4012FFFEu, Opcode.Beq, 0, 1, 2, -2L)]        // beq r1, r2, back 2 instructions
    [InlineData(0x41120003u, Opcode.Bne, 0, 1, 2, 3L)]         // bne r1, r2, forward 3
    [InlineData(0x50FFFFFFu, Opcode.Jmp, 0, 0, 0, -1L)]        // jmp back 1   (24-bit sign extension)
    [InlineData(0x51800000u, Opcode.Call, 0, 0, 0, -8388608L)] // most negative 24-bit offset
    [InlineData(0x517FFFFFu, Opcode.Call, 0, 0, 0, 8388607L)]  // most positive 24-bit offset
    [InlineData(0x520E0000u, Opcode.Jr, 0, 14, 0, 0L)]         // jr r14   (ret)
    public void TryDecode_DecodesLegalWord(uint word, Opcode opcode, int rd, int rs, int rt, long imm)
    {
        Assert.True(InstructionDecoder.TryDecode(word, out DecodedInstruction instruction));

        Assert.Equal(opcode, instruction.Opcode);
        Assert.Equal(rd, instruction.Rd);
        Assert.Equal(rs, instruction.Rs);
        Assert.Equal(rt, instruction.Rt);
        Assert.Equal(imm, instruction.Imm);
    }

    /// <summary>
    /// Checks that illegal words are rejected: reserved opcodes, nonzero unused fields,
    /// and a movz shift above 3.
    /// </summary>
    [Theory]
    [InlineData(0x21000000u)] // reserved opcode (no subi)
    [InlineData(0xFF000000u)] // opcode past the last group
    [InlineData(0x00000001u)] // halt with a nonzero unused bit
    [InlineData(0x10123001u)] // add with nonzero low 12 bits
    [InlineData(0x521E0000u)] // jr with a nonzero rd field
    [InlineData(0x520E1000u)] // jr with a nonzero rt field
    [InlineData(0x2E14FFFFu)] // movz with shift 4
    [InlineData(0x01100001u)] // sys with a nonzero rd field
    public void TryDecode_RejectsIllegalWord(uint word)
    {
        Assert.False(InstructionDecoder.TryDecode(word, out _));
    }
}
