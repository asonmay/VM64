using System;

namespace VM64.Runtime.Execution;

// SUMMARY:
// The ALU operations, numbered by the low hex digit of their opcode, so add (0x10) and
// addi (0x20) are both Add.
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
