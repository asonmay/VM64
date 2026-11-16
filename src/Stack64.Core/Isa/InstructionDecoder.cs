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
        byte opcodeByte = (byte)((word >> 24) & 0xFF);
        Opcode opcode = (Opcode)opcodeByte;

        if (!OpcodeTable.TryGet(opcode, out OpcodeInfo? info))
        {
            instruction = default;
            return false;
        }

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

    /// <summary>
    /// Decodes halt: [ op:8 ][ unused:24 ]. Illegal if any unused bit is set.
    /// </summary>
    private static bool DecodeNone(uint word, OpcodeInfo info, out DecodedInstruction instruction)
    {
        if ((word & 0xFFFFFF) != 0)
        {
            instruction = default;
            return false;
        }

        instruction = new DecodedInstruction(info.Opcode, 0, 0, 0, 0);
        return true;
    }

    /// <summary>
    /// Decodes an R-type: [ op:8 ][ rd:4 ][ rs:4 ][ rt:4 ][ unused:12 ].
    /// Illegal if the low 12 bits are set, or if jr or callr has a nonzero rd or rt.
    /// </summary>
    private static bool DecodeR(uint word, OpcodeInfo info, out DecodedInstruction instruction)
    {
        int rd = (int)((word >> 20) & 0xF);
        int rs = (int)((word >> 16) & 0xF);
        int rt = (int)((word >> 12) & 0xF);

        if ((word & 0xFFF) != 0)
        {
            instruction = default;
            return false;
        }

        if (info.OperandShape == OperandShape.Rs && (rd != 0 || rt != 0))
        {
            instruction = default;
            return false;
        }

        instruction = new DecodedInstruction(info.Opcode, rd, rs, rt, 0);
        return true;
    }

    /// <summary>
    /// Decodes an I-type: [ op:8 ][ rd:4 ][ rs:4 ][ imm:16 ].
    /// The immediate is sign-extended, except for movz, movk, and sys, where it is unsigned.
    /// Illegal if movz or movk has a shift (rs) above 3, or if sys has a nonzero rd or rs.
    /// </summary>
    private static bool DecodeI(uint word, OpcodeInfo info, out DecodedInstruction instruction)
    {
        int rd = (int)((word >> 20) & 0xF);
        int rs = (int)((word >> 16) & 0xF);
        uint rawImm = word & 0xFFFF;
        long imm;

        switch(info.OperandShape)
        {
            case OperandShape.RdImmShift:
                if (rs > 3)
                {
                    instruction = default;
                    return false;
                }
                imm = rawImm;
                break;

            case OperandShape.Imm:
                if (rd != 0 || rs != 0)
                {
                    instruction = default;
                    return false;
                }
                imm = rawImm;
                break;

            default:
                imm = (short)rawImm;
                break;
        }

        instruction = new DecodedInstruction(info.Opcode, rd, rs, 0, imm);
        return true;
    }

    /// <summary>
    /// Decodes a B-type: [ op:8 ][ rs:4 ][ rt:4 ][ offset:16 ].
    /// The offset goes in Imm, is sign-extended, and counts instructions, not bytes.
    /// </summary>
    private static bool DecodeB(uint word, OpcodeInfo info, out DecodedInstruction instruction)
    {
        int rs = (int)((word >> 20) & 0xF);
        int rt = (int)((word >> 16) & 0xF);
        long offset = (short)(word & 0xFFFF);

        instruction = new DecodedInstruction(info.Opcode, 0, rs, rt, offset);
        return true;
    }

    /// <summary>
    /// Decodes a J-type: [ op:8 ][ offset:24 ].
    /// The offset goes in Imm, is sign-extended from 24 bits, and counts instructions, not bytes.
    /// </summary>
    private static bool DecodeJ(uint word, OpcodeInfo info, out DecodedInstruction instruction)
    {
        long offset = ((int)(word << 8)) >> 8;

        instruction = new DecodedInstruction(info.Opcode, 0, 0, 0, offset);
        return true;
    }
}
