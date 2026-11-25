using System;

namespace Stack64.Core.Isa;

// SUMMARY:
// Turns a 32-bit instruction word into a DecodedInstruction.
public static class InstructionDecoder
{
    // SUMMARY:
    // Decodes a word. Returns false if it's illegal: a reserved opcode, a bad field value,
    // or nonzero unused bits.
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

    // SUMMARY:
    // Decodes halt. Every bit besides the opcode must be 0.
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

    // SUMMARY:
    // Decodes an R-type. The low 12 bits must be 0, and jr/callr may only use rs.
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

    // SUMMARY:
    // Decodes an I-type. The immediate is sign-extended, except for movz, movk, and sys.
    // A movz/movk shift above 3, or sys with a nonzero rd or rs, is illegal.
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

    // SUMMARY:
    // Decodes a B-type with a sign-extended 16-bit offset.
    private static bool DecodeB(uint word, OpcodeInfo info, out DecodedInstruction instruction)
    {
        int rs = (int)((word >> 20) & 0xF);
        int rt = (int)((word >> 16) & 0xF);
        long offset = (short)(word & 0xFFFF);

        instruction = new DecodedInstruction(info.Opcode, 0, rs, rt, offset);
        return true;
    }

    // SUMMARY:
    // Decodes a J-type with a sign-extended 24-bit offset.
    private static bool DecodeJ(uint word, OpcodeInfo info, out DecodedInstruction instruction)
    {
        long offset = ((int)(word << 8)) >> 8;

        instruction = new DecodedInstruction(info.Opcode, 0, 0, 0, offset);
        return true;
    }
}
