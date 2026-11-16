using Stack64.Core.Isa;

namespace Stack64.VM.Traps;

/// <summary>
/// Thrown when the machine can't finish an instruction (see docs/isa.md §6).
/// It is the only exception the VM throws on purpose, so the run loop catches this type
/// and nothing broader. The facts are kept as separate properties so a later OS trap
/// handler can read them.
/// The code that detects a trap often doesn't know which instruction is running (Memory
/// only sees an address), so it throws with no Pc, and Machine.Step catches the trap and
/// rethrows it with <see cref="WithPc"/>.
/// </summary>
public sealed class VmTrapException : Exception
{
    /// <summary>Which kind of trap happened.</summary>
    public TrapType Type { get; }

    /// <summary>The address of the instruction that trapped, or null if it isn't known yet.</summary>
    public ulong? Pc { get; }

    /// <summary>The memory address involved, or null if the trap has none (like a divide by zero).</summary>
    public ulong? Address { get; }

    /// <summary>
    /// Creates a trap. Pass null for <paramref name="pc"/> or <paramref name="address"/> when it
    /// isn't known or doesn't apply.
    /// </summary>
    public VmTrapException(TrapType type, ulong? pc, ulong? address)
        : base(BuildMessage(type, pc, address))
    {
        Type = type;
        Pc = pc;
        Address = address;
    }

    /// <summary>
    /// Returns a copy of this trap with the Pc filled in. The type and address stay the same.
    /// </summary>
    public VmTrapException WithPc(ulong pc)
    {
        return new VmTrapException(Type, pc, Address);
    }

    /// <summary>
    /// Builds the message, with addresses in hex and unknown parts left out,
    /// for example "MisalignedAccess at pc=0x1008, address=0x2003".
    /// </summary>
    private static string BuildMessage(TrapType type, ulong? pc, ulong? address)
    {
        string message = type.ToString();

        if (pc != null)
        {
            message += $" at pc=0x{pc:X}";
        }

        if (address != null)
        {
            message += $", address=0x{address:X}";
        }

        return message;
    }
}
