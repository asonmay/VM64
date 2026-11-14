using System;

namespace Stack64.Core.Isa;

public struct DecodedInstruction
{
    public Opcode Opcode { get; }
    public int Rd { get; }
    public int Rs { get; }
    public int Rt { get; }
    public long Imm { get; }

    public DecodedInstruction(Opcode opcode, int rd, int rs, int rt, long imm)
    {
        Opcode = opcode;
        Rd = rd;
        Rs = rs;
        Rt = rt;
        Imm = imm;
    }
}
