using System;

namespace Stack64.Core.Isa;

public static class InstructionEncoder
{
    /// <summary>
    /// Packs a decoded instruction into its 32-bit word, the reverse of
    /// <see cref="InstructionDecoder.TryDecode"/>. Throws <see cref="ArgumentOutOfRangeException"/>
    /// if a field doesn't fit or the opcode is not in the table.
    /// </summary>
    public static uint Encode(DecodedInstruction inst)
    {
        if (!OpcodeTable.TryGet(inst.Opcode, out OpcodeInfo? info))
        {
            throw new ArgumentOutOfRangeException("Opcode", inst.Opcode, "Opcode is not in the opcode table.");
        }
        InstructionFormat format =  info.Format;
        switch(format)
        {
            case InstructionFormat.R:
                return EncodeR(inst, info);
            case InstructionFormat.I:
                return EncodeI(inst, info);
            case InstructionFormat.J:
                return EncodeJ(inst, info);
            case InstructionFormat.B:
                return EncodeB(inst, info);
            case InstructionFormat.None:
                return EncodeNone(inst, info);
            default:
                throw new ArgumentOutOfRangeException("Format", info.Format, "Instruction format has no encoder.");
        }
    }

    /// <summary>
    /// Encodes halt: [ op:8 ][ unused:24 ]. Every field must be 0.
    /// </summary>
    private static uint EncodeNone(DecodedInstruction inst, OpcodeInfo info)
    {
        CheckRange(inst.Rd, 0, 0, "Rd");
        CheckRange(inst.Rs, 0, 0, "Rs");
        CheckRange(inst.Rt, 0, 0, "Rt");
        CheckRange(inst.Imm, 0, 0, "Imm");

        return (uint)info.Opcode << 24;
    }

    /// <summary>
    /// Encodes an R-type: [ op:8 ][ rd:4 ][ rs:4 ][ rt:4 ][ unused:12 ].
    /// jr and callr only use rs, so their rd and rt must be 0.
    /// </summary>
    private static uint EncodeR(DecodedInstruction inst, OpcodeInfo info)
    {
        CheckRange(inst.Rs, 0, 15, "Rs");
        CheckRange(inst.Imm, 0, 0, "Imm");

        if (info.OperandShape == OperandShape.Rs)
        {
            CheckRange(inst.Rd, 0, 0, "Rd");
            CheckRange(inst.Rt, 0, 0, "Rt");
        }
        else
        {
            CheckRange(inst.Rd, 0, 15, "Rd");
            CheckRange(inst.Rt, 0, 15, "Rt");
        }

        return ((uint)info.Opcode << 24)
            | ((uint)inst.Rd << 20)
            | ((uint)inst.Rs << 16)
            | ((uint)inst.Rt << 12);
    }

    /// <summary>
    /// Encodes an I-type: [ op:8 ][ rd:4 ][ rs:4 ][ imm:16 ].
    /// The immediate is signed (-32768 to 32767), except for movz, movk, and sys,
    /// where it is unsigned (0 to 65535). For movz and movk, rs is the shift (0 to 3).
    /// For sys, rd and rs must be 0.
    /// </summary>
    private static uint EncodeI(DecodedInstruction inst, OpcodeInfo info)
    {
        CheckRange(inst.Rt, 0, 0, "Rt");

        switch(info.OperandShape)
        {
            case OperandShape.RdImmShift:
                CheckRange(inst.Rd, 0, 15, "Rd");
                CheckRange(inst.Rs, 0, 3, "Rs");
                CheckRange(inst.Imm, 0, 65535, "Imm");
                break;

            case OperandShape.Imm:
                CheckRange(inst.Rd, 0, 0, "Rd");
                CheckRange(inst.Rs, 0, 0, "Rs");
                CheckRange(inst.Imm, 0, 65535, "Imm");
                break;

            default:
                CheckRange(inst.Rd, 0, 15, "Rd");
                CheckRange(inst.Rs, 0, 15, "Rs");
                CheckRange(inst.Imm, short.MinValue, short.MaxValue, "Imm");
                break;
        }

        return ((uint)info.Opcode << 24)
            | ((uint)inst.Rd << 20)
            | ((uint)inst.Rs << 16)
            | ((uint)inst.Imm & 0xFFFF);
    }

    /// <summary>
    /// Encodes a B-type: [ op:8 ][ rs:4 ][ rt:4 ][ offset:16 ].
    /// The offset is in Imm, counts instructions, and is signed (-32768 to 32767).
    /// </summary>
    private static uint EncodeB(DecodedInstruction inst, OpcodeInfo info)
    {
        CheckRange(inst.Rd, 0, 0, "Rd");
        CheckRange(inst.Rs, 0, 15, "Rs");
        CheckRange(inst.Rt, 0, 15, "Rt");
        CheckRange(inst.Imm, short.MinValue, short.MaxValue, "Imm");

        return ((uint)info.Opcode << 24)
            | ((uint)inst.Rs << 20)
            | ((uint)inst.Rt << 16)
            | ((uint)inst.Imm & 0xFFFF);
    }

    /// <summary>
    /// Encodes a J-type: [ op:8 ][ offset:24 ].
    /// The offset is in Imm, counts instructions, and is signed (-8388608 to 8388607).
    /// </summary>
    private static uint EncodeJ(DecodedInstruction inst, OpcodeInfo info)
    {
        CheckRange(inst.Rd, 0, 0, "Rd");
        CheckRange(inst.Rs, 0, 0, "Rs");
        CheckRange(inst.Rt, 0, 0, "Rt");
        CheckRange(inst.Imm, -8388608, 8388607, "Imm");

        return ((uint)info.Opcode << 24)
            | ((uint)inst.Imm & 0xFFFFFF);
    }

    /// <summary>
    /// Throws <see cref="ArgumentOutOfRangeException"/> if a field's value is outside min to max.
    /// A range of 0 to 0 means the field is unused and must be 0.
    /// </summary>
    private static void CheckRange(long value, long min, long max, string fieldName)
    {
        if (value < min || value > max)
        {
            throw new ArgumentOutOfRangeException(fieldName, value, $"{fieldName} must be between {min} and {max}.");
        }
    }
}
