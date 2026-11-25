using System;

namespace Stack64.Core.Isa;

// SUMMARY:
// Instruction families, each numbered by the high hex digit of its opcodes.
// The VM uses the group to pick which execute method runs an instruction.
public enum OpcodeGroup : byte
{
    System = 0x0,
    AluR = 0x1,
    AluI = 0x2,
    Memory = 0x3,
    Branch = 0x4,
    Jump = 0x5
}
