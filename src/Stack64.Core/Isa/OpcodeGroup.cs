using System;

namespace Stack64.Core.Isa;

// SUMMARY:
// The family an instruction belongs to. Each value is the high hex digit of the
// opcodes in that group (for example, every 0x3_ opcode is Memory).
// The VM uses the group to pick which execute method handles an instruction.
// The numbers must match the opcode map in docs/isa.md §4, so don't renumber them.
//   System: halt, sys
//   AluR:   math and logic on two registers (add, sub, and, ...)
//   AluI:   math and logic on a register and an immediate (addi, andi, ...), plus movz and movk
//   Memory: loads and stores (ld8 to st64)
//   Branch: compare-and-branch (beq, bne, blt, ...)
//   Jump:   jumps and calls (jmp, call, jr, callr)
public enum OpcodeGroup : byte
{
    System = 0x0,
    AluR = 0x1,
    AluI = 0x2,
    Memory = 0x3,
    Branch = 0x4,
    Jump = 0x5
}