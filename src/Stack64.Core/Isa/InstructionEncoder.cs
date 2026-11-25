using System;

namespace Stack64.Core.Isa;

// SUMMARY:
// Turns a DecodedInstruction into its 32-bit word. The reverse of InstructionDecoder.
public static class InstructionEncoder
{
    // SUMMARY:
    // Encodes an instruction. Throws ArgumentOutOfRangeException if the opcode is unknown
    // or a field doesn't fit.
    public static uint Encode(DecodedInstruction instruction)
    {
        if (!OpcodeTable.TryGet(instruction.Opcode, out OpcodeInfo? info))
        {
            throw new ArgumentOutOfRangeException("Opcode", instruction.Opcode, "Opcode is not in the opcode table.");
        }
        switch(info.Format)
        {
            case InstructionFormat.R:
                return EncodeR(instruction, info);
            case InstructionFormat.I:
                return EncodeI(instruction, info);
            case InstructionFormat.J:
                return EncodeJ(instruction, info);
            case InstructionFormat.B:
                return EncodeB(instruction, info);
            case InstructionFormat.None:
                return EncodeNone(instruction, info);
            default:
                throw new ArgumentOutOfRangeException("Format", info.Format, "Instruction format has no encoder.");
        }
    }

    // SUMMARY:
    // Encodes halt. Every field must be 0.
    private static uint EncodeNone(DecodedInstruction instruction, OpcodeInfo info)
    {
        CheckRange(instruction.Rd, 0, 0, "Rd");
        CheckRange(instruction.Rs, 0, 0, "Rs");
        CheckRange(instruction.Rt, 0, 0, "Rt");
        CheckRange(instruction.Imm, 0, 0, "Imm");

        return (uint)info.Opcode << 24;
    }

    // SUMMARY:
    // Encodes an R-type. jr and callr may only use rs.
    private static uint EncodeR(DecodedInstruction instruction, OpcodeInfo info)
    {
        CheckRange(instruction.Rs, 0, 15, "Rs");
        CheckRange(instruction.Imm, 0, 0, "Imm");

        if (info.OperandShape == OperandShape.Rs)
        {
            CheckRange(instruction.Rd, 0, 0, "Rd");
            CheckRange(instruction.Rt, 0, 0, "Rt");
        }
        else
        {
            CheckRange(instruction.Rd, 0, 15, "Rd");
            CheckRange(instruction.Rt, 0, 15, "Rt");
        }

        return ((uint)info.Opcode << 24)
            | ((uint)instruction.Rd << 20)
            | ((uint)instruction.Rs << 16)
            | ((uint)instruction.Rt << 12);
    }

    // SUMMARY:
    // Encodes an I-type. The immediate is signed, except for movz, movk, and sys, where it
    // is unsigned. For movz/movk, rs is the shift (0 to 3).
    private static uint EncodeI(DecodedInstruction instruction, OpcodeInfo info)
    {
        CheckRange(instruction.Rt, 0, 0, "Rt");

        switch(info.OperandShape)
        {
            case OperandShape.RdImmShift:
                CheckRange(instruction.Rd, 0, 15, "Rd");
                CheckRange(instruction.Rs, 0, 3, "Rs");
                CheckRange(instruction.Imm, 0, 65535, "Imm");
                break;

            case OperandShape.Imm:
                CheckRange(instruction.Rd, 0, 0, "Rd");
                CheckRange(instruction.Rs, 0, 0, "Rs");
                CheckRange(instruction.Imm, 0, 65535, "Imm");
                break;

            default:
                CheckRange(instruction.Rd, 0, 15, "Rd");
                CheckRange(instruction.Rs, 0, 15, "Rs");
                CheckRange(instruction.Imm, short.MinValue, short.MaxValue, "Imm");
                break;
        }

        return ((uint)info.Opcode << 24)
            | ((uint)instruction.Rd << 20)
            | ((uint)instruction.Rs << 16)
            | ((uint)instruction.Imm & 0xFFFF);
    }

    // SUMMARY:
    // Encodes a B-type with a signed 16-bit offset.
    private static uint EncodeB(DecodedInstruction instruction, OpcodeInfo info)
    {
        CheckRange(instruction.Rd, 0, 0, "Rd");
        CheckRange(instruction.Rs, 0, 15, "Rs");
        CheckRange(instruction.Rt, 0, 15, "Rt");
        CheckRange(instruction.Imm, short.MinValue, short.MaxValue, "Imm");

        return ((uint)info.Opcode << 24)
            | ((uint)instruction.Rs << 20)
            | ((uint)instruction.Rt << 16)
            | ((uint)instruction.Imm & 0xFFFF);
    }

    // SUMMARY:
    // Encodes a J-type with a signed 24-bit offset.
    private static uint EncodeJ(DecodedInstruction instruction, OpcodeInfo info)
    {
        CheckRange(instruction.Rd, 0, 0, "Rd");
        CheckRange(instruction.Rs, 0, 0, "Rs");
        CheckRange(instruction.Rt, 0, 0, "Rt");
        CheckRange(instruction.Imm, -8388608, 8388607, "Imm");

        return ((uint)info.Opcode << 24)
            | ((uint)instruction.Imm & 0xFFFFFF);
    }

    // SUMMARY:
    // Throws if a field is outside min to max. A range of 0 to 0 means the field is unused.
    private static void CheckRange(long value, long min, long max, string fieldName)
    {
        if (value < min || value > max)
        {
            throw new ArgumentOutOfRangeException(fieldName, value, $"{fieldName} must be between {min} and {max}.");
        }
    }
}
