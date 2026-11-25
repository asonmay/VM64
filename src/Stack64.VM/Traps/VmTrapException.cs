using Stack64.Core.Isa;

namespace Stack64.VM.Traps;

// SUMMARY:
// Thrown when an instruction traps (see docs/isa.md §6). Code that doesn't know the Pc
// throws without it, and Machine.Step adds it with WithPc.
public sealed class VmTrapException : Exception
{
    public TrapType Type { get; }
    public ulong? Pc { get; }
    public ulong? Address { get; }

    // SUMMARY:
    // Creates a trap. Pass null for an unknown pc or a missing address.
    public VmTrapException(TrapType type, ulong? pc, ulong? address)
        : base(BuildMessage(type, pc, address))
    {
        Type = type;
        Pc = pc;
        Address = address;
    }

    // SUMMARY:
    // Returns a copy of this trap with the Pc set.
    public VmTrapException WithPc(ulong pc)
    {
        return new VmTrapException(Type, pc, Address);
    }

    // SUMMARY:
    // Builds a message like "MisalignedAccess at pc=0x1008, address=0x2003".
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
