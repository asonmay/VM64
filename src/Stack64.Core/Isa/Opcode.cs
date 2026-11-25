namespace Stack64.Core.Isa;

// SUMMARY:
// Every instruction, valued by its opcode byte (see docs/isa.md §4). The high hex digit
// is the group and the low digit is the instruction. Missing values are reserved.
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
