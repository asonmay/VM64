using System;

namespace Stack64.Core.Isa;

// SUMMARY:
// How an instruction's fields are packed into its 32-bit word (see docs/isa.md §3).
// None is halt, where only the opcode is used. How it's written in assembly is OperandShape.
public enum InstructionFormat
{
    None,
    R,
    I,
    B,
    J
}
