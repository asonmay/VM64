using Stack64.Core.Isa;

namespace Stack64.Tests.Core;

public class InstructionEncoderTests
{
    /// <summary>
    /// Checks that instructions encode to the exact word the spec gives. The expected words
    /// were worked out by hand from the formats in docs/isa.md, so this catches an encoder
    /// and decoder that are wrong in the same way.
    /// Columns: opcode, rd, rs, rt, imm, expected word.
    /// </summary>
    [Theory]
    [InlineData(Opcode.Halt, 0, 0, 0, 0L, 0x00000000u)]        // halt
    [InlineData(Opcode.Sys, 0, 0, 0, 1L, 0x01000001u)]         // sys 1
    [InlineData(Opcode.Add, 1, 2, 3, 0L, 0x10123000u)]         // add r1, r2, r3
    [InlineData(Opcode.Addi, 1, 0, 0, 5L, 0x20100005u)]        // addi r1, r0, 5
    [InlineData(Opcode.Addi, 1, 1, 0, -1L, 0x2011FFFFu)]       // addi r1, r1, -1
    [InlineData(Opcode.Movz, 1, 1, 0, 65535L, 0x2E11FFFFu)]    // movz r1, 0xFFFF, 16
    [InlineData(Opcode.St64, 3, 15, 0, -8L, 0x3B3FFFF8u)]      // st64 r3, [r15-8]
    [InlineData(Opcode.Beq, 0, 1, 2, -2L, 0x4012FFFEu)]        // beq r1, r2, back 2 instructions
    [InlineData(Opcode.Jmp, 0, 0, 0, -1L, 0x50FFFFFFu)]        // jmp back 1
    [InlineData(Opcode.Call, 0, 0, 0, 8388607L, 0x517FFFFFu)]  // most positive 24-bit offset
    [InlineData(Opcode.Jr, 0, 14, 0, 0L, 0x520E0000u)]         // jr r14   (ret)
    public void Encode_ProducesSpecWord(Opcode opcode, int rd, int rs, int rt, long imm, uint expectedWord)
    {
        DecodedInstruction instruction = new DecodedInstruction(opcode, rd, rs, rt, imm);

        Assert.Equal(expectedWord, InstructionEncoder.Encode(instruction));
    }

    /// <summary>
    /// Checks that encoding and then decoding gives back the same instruction, for every
    /// row in the opcode table, using the smallest and largest values each field allows.
    /// A new opcode is covered automatically once it has a row.
    /// </summary>
    [Fact]
    public void Encode_ThenDecode_GivesBackSameInstruction()
    {
        foreach (OpcodeInfo info in OpcodeTable.All)
        {
            foreach (DecodedInstruction original in EdgeCaseInstructions(info))
            {
                uint word = InstructionEncoder.Encode(original);

                Assert.True(InstructionDecoder.TryDecode(word, out DecodedInstruction decoded), $"{info.Mnemonic} encoded to an illegal word");
                Assert.Equal(original, decoded);
            }
        }
    }

    /// <summary>
    /// Checks that a value that doesn't fit its field, or an opcode that isn't in the table,
    /// throws instead of producing a wrong word.
    /// Columns: opcode, rd, rs, rt, imm.
    /// </summary>
    [Theory]
    [InlineData(Opcode.Add, 16, 0, 0, 0L)]         // register above 15
    [InlineData(Opcode.Add, 0, -1, 0, 0L)]         // negative register
    [InlineData(Opcode.Addi, 1, 0, 0, 40000L)]     // immediate too large for signed 16 bits
    [InlineData(Opcode.Addi, 1, 0, 0, -32769L)]    // immediate too small
    [InlineData(Opcode.Movz, 1, 4, 0, 0L)]         // shift above 3
    [InlineData(Opcode.Movz, 1, 0, 0, -1L)]        // movz immediate is unsigned
    [InlineData(Opcode.Sys, 0, 0, 0, 65536L)]      // service number too large
    [InlineData(Opcode.Beq, 0, 1, 2, 32768L)]      // branch offset too large
    [InlineData(Opcode.Jmp, 0, 0, 0, 8388608L)]    // jump offset too large for 24 bits
    [InlineData(Opcode.Jr, 1, 14, 0, 0L)]          // jr with a nonzero unused rd
    [InlineData(Opcode.Halt, 0, 0, 0, 1L)]         // halt with a nonzero unused imm
    [InlineData((Opcode)0x21, 0, 0, 0, 0L)]        // reserved opcode (no subi)
    [InlineData((Opcode)0xFF, 0, 0, 0, 0L)]        // opcode past the last group
    public void Encode_ThrowsWhenFieldDoesNotFit(Opcode opcode, int rd, int rs, int rt, long imm)
    {
        DecodedInstruction instruction = new DecodedInstruction(opcode, rd, rs, rt, imm);

        Assert.Throws<ArgumentOutOfRangeException>(() => InstructionEncoder.Encode(instruction));
    }

    /// <summary>
    /// Builds valid instructions for one table row, with each used field at its smallest
    /// and largest allowed value and each unused field at 0.
    /// </summary>
    private static List<DecodedInstruction> EdgeCaseInstructions(OpcodeInfo info)
    {
        Opcode op = info.Opcode;
        List<DecodedInstruction> list = new List<DecodedInstruction>();

        switch (info.OperandShape)
        {
            case OperandShape.None:
                list.Add(new DecodedInstruction(op, 0, 0, 0, 0));
                break;

            case OperandShape.RdRsRt:
                list.Add(new DecodedInstruction(op, 0, 15, 0, 0));
                list.Add(new DecodedInstruction(op, 15, 0, 15, 0));
                break;

            case OperandShape.RdRsImm:
            case OperandShape.RdMem:
                list.Add(new DecodedInstruction(op, 0, 15, 0, short.MinValue));
                list.Add(new DecodedInstruction(op, 15, 0, 0, short.MaxValue));
                break;

            case OperandShape.RdImmShift:
                list.Add(new DecodedInstruction(op, 0, 0, 0, 0));
                list.Add(new DecodedInstruction(op, 15, 3, 0, 65535));
                break;

            case OperandShape.RsRtLabel:
                list.Add(new DecodedInstruction(op, 0, 0, 15, short.MinValue));
                list.Add(new DecodedInstruction(op, 0, 15, 0, short.MaxValue));
                break;

            case OperandShape.Label:
                list.Add(new DecodedInstruction(op, 0, 0, 0, -8388608));
                list.Add(new DecodedInstruction(op, 0, 0, 0, 8388607));
                break;

            case OperandShape.Rs:
                list.Add(new DecodedInstruction(op, 0, 0, 0, 0));
                list.Add(new DecodedInstruction(op, 0, 15, 0, 0));
                break;

            case OperandShape.Imm:
                list.Add(new DecodedInstruction(op, 0, 0, 0, 0));
                list.Add(new DecodedInstruction(op, 0, 0, 0, 65535));
                break;
        }

        Assert.NotEmpty(list);
        return list;
    }
}
