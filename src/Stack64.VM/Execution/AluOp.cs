using System;

namespace Stack64.VM.Execution;

// SUMMARY:
// The operations the ALU can do. Each value is the low hex digit of the opcode, which is
// the same for the register form and the immediate form (add is 0x10, addi is 0x20, and
// both are Add = 0x0). The numbers must match the opcode map in docs/isa.md §4, so don't
// renumber them.
//   Add, Sub, Mul:  arithmetic that wraps on overflow
//   And, Or, Xor:   bitwise logic
//   Sll, Srl, Sra:  shift left, shift right filling with 0s, shift right copying the sign bit
//   Slt, Sltu:      1 if a is less than b, else 0 (signed, unsigned)
//   Div, Divu:      division (signed, unsigned)
//   Rem, Remu:      remainder (signed, unsigned)
public enum AluOp : byte
{
    Add = 0x0,
    Sub = 0x1,
    And = 0x2,
    Or = 0x3,
    Xor = 0x4,
    Sll = 0x5,
    Srl = 0x6,
    Sra = 0x7,
    Slt = 0x8,
    Sltu = 0x9,
    Mul = 0xA,
    Div = 0xB,
    Divu = 0xC,
    Rem = 0xD,
    Remu = 0xE
}
