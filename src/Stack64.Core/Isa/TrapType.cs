using System;

namespace Stack64.Core.Isa;

/// <summary>
/// The reasons the machine can refuse to finish an instruction (see docs/isa.md §6).
/// </summary>
public enum TrapType
{
    /// <summary>A reserved opcode, an illegal field value (like a movz shift above 3), or a nonzero unused field.</summary>
    IllegalInstruction,

    /// <summary>div, divu, rem, or remu with a divisor of 0.</summary>
    DivideByZero,

    /// <summary>A load or store in the null page (0x0000 to 0x0FFF).</summary>
    NullAccess,

    /// <summary>An instruction fetch from the null page, for example ret at the top level.</summary>
    NullFetch,

    /// <summary>A load, store, or instruction fetch outside memory.</summary>
    OutOfBounds,

    /// <summary>A load or store at an address that isn't a multiple of its size.</summary>
    MisalignedAccess,

    /// <summary>jr or callr to an address that isn't a multiple of 4.</summary>
    MisalignedJump,

    /// <summary>sys with a service number that isn't assigned.</summary>
    UnknownSyscall
}
