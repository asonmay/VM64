namespace Stack64.Core.Isa;

// SUMMARY:
// Every Stack64 v0.1 instruction, valued by its 8-bit opcode (see docs/isa.md §4).
// The high hex digit is the group; the low hex digit is the instruction within it.
// Values are explicit on purpose: the numbers are the spec.
//   0x0_ System
//   0x1_ ALU, register-register (R-type)
//   0x2_ ALU, register-immediate (I-type), plus movz and movk. Each immediate opcode
//        is its register opcode + 0x10.
//   0x3_ Memory. Bit 3 = store. For loads, bit 0 = unsigned and bits 1-2 = size.
//   0x4_ Branches (B-type). Bit 0 flips the condition.
//   0x5_ Jumps and calls. Bit 0 = also set lr, bit 1 = target from a register.
// Gaps in the numbering are reserved: 0x21 (no subi), 0x2A-0x2D, and 0x37.
public enum Opcode : byte
{
    Halt = 0x00,
    Sys  = 0x01,

    Add  = 0x10,
    Sub  = 0x11,
    And  = 0x12,
    Or   = 0x13,
    Xor  = 0x14,
    Sll  = 0x15,
    Srl  = 0x16,
    Sra  = 0x17,
    Slt  = 0x18,
    Sltu = 0x19,
    Mul  = 0x1A,
    Div  = 0x1B,
    Divu = 0x1C,
    Rem  = 0x1D,
    Remu = 0x1E,

    Addi  = 0x20,
    Andi  = 0x22,
    Ori   = 0x23,
    Xori  = 0x24,
    Slli  = 0x25,
    Srli  = 0x26,
    Srai  = 0x27,
    Slti  = 0x28,
    Sltiu = 0x29,
    Movz  = 0x2E,
    Movk  = 0x2F,

    Ld8   = 0x30,
    Ld8U  = 0x31,
    Ld16  = 0x32,
    Ld16U = 0x33,
    Ld32  = 0x34,
    Ld32U = 0x35,
    Ld64  = 0x36,
    St8   = 0x38,
    St16  = 0x39,
    St32  = 0x3A,
    St64  = 0x3B,

    Beq  = 0x40,
    Bne  = 0x41,
    Blt  = 0x42,
    Bge  = 0x43,
    Bltu = 0x44,
    Bgeu = 0x45,

    Jmp   = 0x50,
    Call  = 0x51,
    Jr    = 0x52,
    Callr = 0x53,
}
