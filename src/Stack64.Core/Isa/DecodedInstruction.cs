using System;

namespace Stack64.Core.Isa;

// SUMMARY:
// One instruction split into its fields. Fields its format doesn't use are 0.
// For movz/movk, Rs holds the shift. For branches and jumps, Imm is the offset in instructions.
public readonly struct DecodedInstruction
{
    public Opcode Opcode { get; }
    public int Rd { get; }
    public int Rs { get; }
    public int Rt { get; }
    public long Imm { get; }

    // SUMMARY:
    // Creates an instruction from its fields.
    public DecodedInstruction(Opcode opcode, int rd, int rs, int rt, long imm)
    {
        Opcode = opcode;
        Rd = rd;
        Rs = rs;
        Rt = rt;
        Imm = imm;
    }
}
