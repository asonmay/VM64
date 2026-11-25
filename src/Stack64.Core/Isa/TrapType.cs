using System;

namespace Stack64.Core.Isa;

// SUMMARY:
// The reasons an instruction can trap (see docs/isa.md §6).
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
