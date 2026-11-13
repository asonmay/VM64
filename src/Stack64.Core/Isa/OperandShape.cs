using System;

namespace Stack64.Core.Isa;

/// <summary>
/// How an instruction's operands are written in assembly. The assembler uses it to
/// know what to parse, and the disassembler uses it to know what to print.
/// This is separate from <see cref="InstructionFormat"/> because instructions with
/// the same bit layout can be written differently: addi, ld64, movz, and sys are
/// all I-type, but each has a different shape.
/// </summary>
public enum OperandShape
{
    // halt                    no operands
    None,

    // add r1, r2, r3          destination, then two source registers
    RdRsRt,

    // addi r1, r2, 5          destination, source register, immediate
    RdRsImm,

    // movz r1, 0x1234, 16     destination, 16-bit immediate, shift (0, 16, 32, or 48)
    RdImmShift,

    // ld64 r1, [r2+8]         register, then a memory address (base register + offset).
    //                         For stores, the register is the value to store, not a destination.
    RdMem,

    // beq r1, r2, loop        two registers to compare, then the label to branch to
    RsRtLabel,

    // jmp loop                just a label (jmp, call)
    Label,

    // jr r14                  just a register holding the target address (jr, callr)
    Rs,

    // sys 1                   just an immediate (the service number)
    Imm,
}
