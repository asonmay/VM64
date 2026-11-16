using System;

namespace Stack64.Core;

// SUMMARY:
// The fixed numbers of the Stack64 machine, from docs/isa.md and docs/calling-convention.md:
// instruction size in bytes, register count, memory layout (null page, load address,
// default size), stack alignment, and which registers are the link register and stack pointer.
public static class MachineConstants
{
    public const int InstructionSize = 4;
    public const int RegisterCount = 16;
    public const int NullPageSize = 0x1000;
    public const ulong LoadAddress = NullPageSize;
    public const int StackAlignment = 16;
    public const int LinkRegister = 14;
    public const int StackPointer = 15;
    public const int DefaultMemorySize = 1024 * 1024;
}
