using System;

namespace Stack64.Core.Isa;

public enum OpcodeGroup : byte
{
    System = 0x0,
    AluR = 0x1,
    AluI = 0x2,
    Memory = 0x3,
    Branch = 0x4,
    Jump = 0x5
}
