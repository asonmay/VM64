using System;
using Stack64.Core;
using Stack64.VM.IO;

namespace Stack64.VM;

// SUMMARY:
// The state of the Stack64 CPU: 16 registers, the program counter, memory, and whether
// it has halted (see docs/isa.md §8). Two machines with the same state do exactly the
// same thing next. It is a partial class so the code that runs instructions can live in
// other files and still reach this state.
//   Memory:   the machine's memory
//   Pc:       the address of the next instruction to run
//   IsHalted: true once the program has stopped
//   ExitCode: the value the program exited with
//   IO:       where system calls send output and read input from
public partial class Machine
{
    private ulong[] Registers;
    public Memory Memory { get; }
    public ISystemIO IO { get; }
    public ulong Pc { get; private set;}
    public bool IsHalted { get; private set;}
    public long ExitCode { get; private set;}

    // SUMMARY:
    // Creates a machine in its startup state: memory all zeros, pc at the load address
    // (0x1000), the stack pointer (r15) at the top of memory, and every other register 0.
    // Throws ArgumentException if memorySize isn't a multiple of 4 KB, or isn't larger than
    // the null page (which would leave no room for a program).
    // io is where system calls print and read. With no io given, the machine uses an empty
    // BufferedSystemIO, so programs that don't use system calls never need one.
    public Machine(int memorySize = MachineConstants.DefaultMemorySize, ISystemIO? io = null)
    {
        if(memorySize % MachineConstants.NullPageSize != 0 || memorySize <= MachineConstants.NullPageSize)
        {
            throw new ArgumentException("Memory size must be a multiple of 4");
        }
        Registers = new ulong[MachineConstants.RegisterCount];
        Memory = new Memory(memorySize);
        IO = io ?? new BufferedSystemIO();
        Pc = MachineConstants.LoadAddress;
        Registers[MachineConstants.StackPointer] = (ulong)memorySize;
    }
    
    // SUMMARY:
    // Returns the value of register r (0 to 15). Register 0 always reads as 0.
    // Throws if r is not a valid register number.
    public ulong GetRegister(int r)
    {
        return Registers[r];
    }

    // SUMMARY:
    // Sets register r (0 to 15) to the value. A write to register 0 is ignored, which is
    // how r0 stays 0: every register write goes through here.
    // Throws if r is not a valid register number.
    public void SetRegister(int r, ulong value)
    {
        if (r != 0)
        {
            Registers[r] = value;
        }
    }
    
    // SUMMARY:
    // Copies a program into memory at the load address (0x1000), where pc starts.
    // Throws ArgumentException if the program doesn't fit between the load address and the
    // end of memory. That is a load error, not a trap, because no instruction is running yet.
    public void LoadProgram(ReadOnlySpan<byte> program)
    {
        if(program.Length > Memory.Size - (int)MachineConstants.LoadAddress)
        {
            throw new ArgumentException("Program is too large for memory");
        }
        Memory.Load(program, MachineConstants.LoadAddress);
    }
}