using System;

namespace Stack64.Core.Isa;

// SUMMARY:
// One instruction split into its fields. The decoder produces it, the encoder packs it
// back into a word, and the VM executes it. It is a struct so decoding allocates nothing.
// Fields the instruction's format doesn't use are 0.
//   Opcode: which instruction it is
//   Rd, Rs, Rt: register numbers, 0 to 15. For movz and movk, Rs is the shift (0 to 3).
//   Imm: the immediate, or the branch or jump offset counted in instructions
public struct DecodedInstruction
{
    public Opcode Opcode { get; }
    public int Rd { get; }
    public int Rs { get; }
    public int Rt { get; }
    public long Imm { get; }

    // SUMMARY:
    // Creates a decoded instruction. Fields the instruction's format doesn't use should be 0.
    public DecodedInstruction(Opcode opcode, int rd, int rs, int rt, long imm)
    {
        Opcode = opcode;
        Rd = rd;
        Rs = rs;
        Rt = rt;
        Imm = imm;
    }
}
