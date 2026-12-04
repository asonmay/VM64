using System;
using VM64.Core;
using VM64.Runtime.Devices;
using VM64.Runtime.IO;

namespace VM64.Runtime;

// SUMMARY:
// The CPU state: registers, Pc, memory, IO, the screen, and whether it has halted or
// paused. It's a partial class, so each instruction group's execute code lives in its own
// Machine.*.cs file.
// - IsWaitingForInput: the last step was a read char with no input yet, so Pc stayed on it.
// - HasYielded: the last step was a frame syscall.
// Both reset at the start of every step.
// - BeforeStep: event raised with (pc, word) before each instruction runs, for tracing
//   and debuggers. The VM doesn't know who listens, so it never depends on the disassembler.
public partial class Machine
{
    public event Action<ulong, uint>? BeforeStep;
    private readonly ulong[] Registers;
    public Memory Memory { get; }
    public ISystemIO IO { get; }
    public Screen Screen { get; }
    public bool IsWaitingForInput { get; private set; }
    public bool HasYielded { get; private set; }
    public ulong Pc { get; private set;}
    public bool IsHalted { get; private set;}
    public long ExitCode { get; private set;}

    public Machine(int memorySize = MachineConstants.DefaultMemorySize, ISystemIO? io = null, Screen? screen = null)
    {
        if(memorySize % MachineConstants.NullPageSize != 0 || memorySize <= MachineConstants.NullPageSize)
        {
            throw new ArgumentException("Memory size must be a multiple of 4 KB and larger than the null page.");
        }
        Registers = new ulong[MachineConstants.RegisterCount];
        Memory = new Memory(memorySize);
        IO = io ?? new BufferedSystemIO();
        Screen = screen ?? new Screen();
        Memory.AddDevice(Screen);
        Pc = MachineConstants.LoadAddress;
        Registers[MachineConstants.StackPointer] = (ulong)memorySize;
    }
    
    // SUMMARY:
    // Returns the value of register r.
    public ulong GetRegister(int r)
    {
        return Registers[r];
    }

    // SUMMARY:
    // Sets register r. Writes to r0 are ignored, which is what keeps it 0.
    public void SetRegister(int r, ulong value)
    {
        if (r != 0)
        {
            Registers[r] = value;
        }
    }
    
    // SUMMARY:
    // Copies a program to the load address. Throws ArgumentException if it doesn't fit.
    public void LoadProgram(ReadOnlySpan<byte> program)
    {
        if(program.Length > Memory.Size - (int)MachineConstants.LoadAddress)
        {
            throw new ArgumentException("Program is too large for memory");
        }
        Memory.Load(program, MachineConstants.LoadAddress);
    }
}