using System;

namespace Stack64.Core.Isa;

/// <summary>
/// The family an instruction belongs to. Each value is the high hex digit of the
/// opcodes in that group (for example, every 0x3_ opcode is Memory).
/// The VM uses the group to pick which execute method handles an instruction.
/// The numbers must match the opcode map in docs/isa.md §4, so don't renumber them.
/// </summary>
public enum OpcodeGroup : byte
{
    // 0x0_ halt, sys
    System = 0x0,

    // 0x1_ math and logic on two registers (add, sub, and, ...)
    AluR = 0x1,

    // 0x2_ math and logic on a register and an immediate (addi, andi, ...), plus movz/movk
    AluI = 0x2,

    // 0x3_ loads and stores (ld8 ... st64)
    Memory = 0x3,

    // 0x4_ compare-and-branch (beq, bne, blt, ...)
    Branch = 0x4,

    // 0x5_ jumps and calls (jmp, call, jr, callr)
    Jump = 0x5
}
