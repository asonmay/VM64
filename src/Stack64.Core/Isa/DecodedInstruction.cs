using System;

namespace Stack64.Core.Isa;

public struct DecodedInstruction
{
    public Opcode Opcode { get; }
    public int Rd { get; }
    public int Rs { get; }
    public int Rt { get; }
    public long Imm { get; }

    /// <summary>
    /// Creates a decoded instruction. Fields the instruction's format doesn't use should be 0.
    /// </summary>
    public DecodedInstruction(Opcode opcode, int rd, int rs, int rt, long imm)
    {
        Opcode = opcode;
        Rd = rd;
        Rs = rs;
        Rt = rt;
        Imm = imm;
    }
}
