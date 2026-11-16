using System;

namespace Stack64.Core.Isa;

// SUMMARY:
// The reasons the machine can refuse to finish an instruction (see docs/isa.md §6).
//   IllegalInstruction: a reserved opcode, an illegal field value (like a movz shift
//                       above 3), or a nonzero unused field
//   DivideByZero:       div, divu, rem, or remu with a divisor of 0
//   NullAccess:         a load or store in the null page (0x0000 to 0x0FFF)
//   NullFetch:          an instruction fetch from the null page (like ret at the top level)
//   OutOfBounds:        a load, store, or instruction fetch outside memory
//   MisalignedAccess:   a load or store at an address that isn't a multiple of its size
//   MisalignedJump:     jr or callr to an address that isn't a multiple of 4
//   UnknownSyscall:     sys with a service number that isn't assigned
public enum TrapType
{
    IllegalInstruction,
    DivideByZero,
    NullAccess,
    NullFetch,
    OutOfBounds,
    MisalignedAccess,
    MisalignedJump,
    UnknownSyscall
}