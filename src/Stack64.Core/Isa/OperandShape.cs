using System;

namespace Stack64.Core.Isa;

// SUMMARY:
// How an instruction's operands are written in assembly, for the assembler and disassembler.
//   None:       halt
//   RdRsRt:     add r1, r2, r3
//   RdRsImm:    addi r1, r2, 5
//   RdImmShift: movz r1, 0x1234, 16
//   RdMem:      ld64 r1, [r2+8]
//   RsRtLabel:  beq r1, r2, loop
//   Label:      jmp loop
//   Rs:         jr r14
//   Imm:        sys 1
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
