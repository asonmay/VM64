using System;

namespace Stack64.Core.Isa;

/// <summary>
/// Turns a 32-bit instruction word into a <see cref="DecodedInstruction"/>
/// (see "Formats" in docs/isa.md). It has no state: the same word always
/// decodes the same way.
/// </summary>
public static class InstructionDecoder
{
    /// <summary>
    /// Decodes one instruction word. Returns false if the word is illegal:
    /// a reserved opcode, a nonzero unused field, or a movz/movk shift above 3.
    /// </summary>
    public static bool TryDecode(uint word, out DecodedInstruction instruction)
    {
        // The opcode is always the top 8 bits, whatever the format is.
        byte opcodeByte = (byte)((word >> 24) & 0xFF);
        Opcode opcode = (Opcode)opcodeByte;

        // No row in the table means the opcode is reserved.
        if (!OpcodeTable.TryGet(opcode, out OpcodeInfo? info))
        {
            instruction = default;
            return false;
        }

        // The format says which bits hold which field, so each one has its own helper.
        switch(info.Format)
        {
            case InstructionFormat.R:
                return DecodeR(word, info, out instruction);
            case InstructionFormat.I:
                return DecodeI(word, info, out instruction);
            case InstructionFormat.J:
                return DecodeJ(word, info, out instruction);
            case InstructionFormat.B:
                return DecodeB(word, info, out instruction);
            case InstructionFormat.None:
                return DecodeNone(word, info, out instruction);
            default:
                instruction = default;
                return false;
        }
    }

    // [ op:8 ][ unused:24 ]   Just halt.
    private static bool DecodeNone(uint word, OpcodeInfo info, out DecodedInstruction instruction)
    {
        // Everything below the opcode is unused, so it must be 0.
        if ((word & 0xFFFFFF) != 0)
        {
            instruction = default;
            return false;
        }

        instruction = new DecodedInstruction(info.Opcode, 0, 0, 0, 0);
        return true;
    }

    // [ op:8 ][ rd:4 ][ rs:4 ][ rt:4 ][ unused:12 ]
    private static bool DecodeR(uint word, OpcodeInfo info, out DecodedInstruction instruction)
    {
        int rd = (int)((word >> 20) & 0xF);
        int rs = (int)((word >> 16) & 0xF);
        int rt = (int)((word >> 12) & 0xF);

        // The low 12 bits are unused in every R-type.
        if ((word & 0xFFF) != 0)
        {
            instruction = default;
            return false;
        }

        // jr and callr only use rs, so rd and rt are unused too.
        if (info.OperandShape == OperandShape.Rs && (rd != 0 || rt != 0))
        {
            instruction = default;
            return false;
        }

        instruction = new DecodedInstruction(info.Opcode, rd, rs, rt, 0);
        return true;
    }

    // [ op:8 ][ rd:4 ][ rs:4 ][ imm:16 ]
    private static bool DecodeI(uint word, OpcodeInfo info, out DecodedInstruction instruction)
    {
        int rd = (int)((word >> 20) & 0xF);
        int rs = (int)((word >> 16) & 0xF);
        uint rawImm = word & 0xFFFF;
        long imm;

        switch(info.OperandShape)
        {
            // movz and movk: imm is unsigned, and the rs field holds the shift
            // (0-3, meaning shift by 0, 16, 32, or 48 bits).
            case OperandShape.RdImmShift:
                if (rs > 3)
                {
                    instruction = default;
                    return false;
                }
                imm = rawImm;
                break;

            // sys: imm is the unsigned service number, and rd and rs are unused.
            case OperandShape.Imm:
                if (rd != 0 || rs != 0)
                {
                    instruction = default;
                    return false;
                }
                imm = rawImm;
                break;

            // Everything else (addi, loads, stores, ...): sign-extend the 16 bits.
            // Casting to short reads the bits as signed, so 0xFFFF becomes -1,
            // and widening to long keeps that value.
            default:
                imm = (short)rawImm;
                break;
        }

        instruction = new DecodedInstruction(info.Opcode, rd, rs, 0, imm);
        return true;
    }

    // [ op:8 ][ rs:4 ][ rt:4 ][ offset:16 ]
    // The two registers sit where rd and rs are in the other formats.
    private static bool DecodeB(uint word, OpcodeInfo info, out DecodedInstruction instruction)
    {
        int rs = (int)((word >> 20) & 0xF);
        int rt = (int)((word >> 16) & 0xF);

        // The offset is signed (branches can go backward) and counts instructions, not bytes.
        long offset = (short)(word & 0xFFFF);

        instruction = new DecodedInstruction(info.Opcode, 0, rs, rt, offset);
        return true;
    }

    // [ op:8 ][ offset:24 ]
    private static bool DecodeJ(uint word, OpcodeInfo info, out DecodedInstruction instruction)
    {
        // There is no 24-bit type to cast to, so sign-extend with shifts instead:
        // shift left by 8 to push the opcode out and put the offset's sign bit at
        // the top of an int, then shift right by 8. On an int, >> copies the sign bit.
        long offset = ((int)(word << 8)) >> 8;

        instruction = new DecodedInstruction(info.Opcode, 0, 0, 0, offset);
        return true;
    }
}
