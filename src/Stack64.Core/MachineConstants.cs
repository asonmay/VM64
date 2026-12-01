using System;

namespace Stack64.Core;

// SUMMARY:
// The machine's fixed numbers: sizes, memory layout, devices, and special register numbers.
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
    public const ulong DeviceBase = 0xF000_0000;
    public const ulong ScreenAddress = DeviceBase;
    public const int DefaultScreenWidth = 128;
    public const int DefaultScreenHeight = 128;
    public const int MaxScreenSide = 1024;
}
