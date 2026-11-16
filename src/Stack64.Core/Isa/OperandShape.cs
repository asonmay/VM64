using System;

namespace Stack64.Core.Isa;

// SUMMARY:
// How an instruction's operands are written in assembly. The assembler uses it to
// know what to parse, and the disassembler uses it to know what to print.
// This is separate from InstructionFormat because instructions with
// the same bit layout can be written differently: addi, ld64, movz, and sys are
// all I-type, but each has a different shape.
//   None:       halt                  no operands
//   RdRsRt:     add r1, r2, r3        destination, then two source registers
//   RdRsImm:    addi r1, r2, 5        destination, source register, immediate
//   RdImmShift: movz r1, 0x1234, 16   destination, 16-bit immediate, shift (0, 16, 32, or 48)
//   RdMem:      ld64 r1, [r2+8]       register, then base register + offset (for stores,
//                                     the register is the value to store)
//   RsRtLabel:  beq r1, r2, loop      two registers to compare, then the label to branch to
//   Label:      jmp loop              just a label (jmp, call)
//   Rs:         jr r14                just a register holding the target address (jr, callr)
//   Imm:        sys 1                 just an immediate (the service number)
public enum OperandShape
{
    None,
    RdRsRt,
    RdRsImm,
    RdImmShift,
    RdMem,
    RsRtLabel,
    Label,
    Rs,
    Imm,
}