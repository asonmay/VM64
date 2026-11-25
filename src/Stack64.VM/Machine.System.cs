using System.Globalization;
using System.Text;

using Stack64.Core.Isa;
using Stack64.VM.Traps;

namespace Stack64.VM;

public partial class Machine
{
    // SUMMARY:
    // Runs a System group instruction (0x0_): halt or sys.
    // halt stops the machine by setting IsHalted, and keeps Pc on the halt instruction so
    // a debugger shows where the program stopped. sys runs the service its imm selects.
    private void ExecuteSystem(DecodedInstruction instruction, ref ulong nextPc)
    {
        switch(instruction.Opcode)
        {
            case Opcode.Halt:
                IsHalted = true;
                nextPc = Pc;
                break;
            case Opcode.Sys:
                ExecuteSyscall(instruction, ref nextPc);
                break;
            default:
                throw new InvalidOperationException("Unhandled System opcode.");
        }
    }

    // SUMMARY:
    // Runs the system call whose service number is the instruction's imm (see docs/isa.md §7).
    // All printing and reading goes through IO, so the machine never touches the console.
    // Exit stops the machine like halt does, with Pc left on the sys instruction.
    // Throws VmTrapException (UnknownSyscall, with no address) if the number isn't assigned.
    private void ExecuteSyscall(DecodedInstruction instruction, ref ulong nextPc)
    {
        switch((Syscall)instruction.Imm)
        {
            case Syscall.Exit:
                ExitCode = (long)GetRegister(1);
                IsHalted = true;
                nextPc = Pc;
                break;
            case Syscall.PrintChar:
                IO.Write(((char)(byte)GetRegister(1)).ToString());
                break;
            case Syscall.PrintInt:
                IO.Write(((long)GetRegister(1)).ToString(CultureInfo.InvariantCulture));
                break;
            case Syscall.ReadChar:
                SetRegister(1, (ulong)(long)IO.ReadChar());
                break;
            case Syscall.PrintString:
                IO.Write(ReadString(GetRegister(1), GetRegister(2)));
                break;
            default:
                throw new VmTrapException(TrapType.UnknownSyscall, null, null);
        }
    }

    // SUMMARY:
    // Reads length bytes starting at address and returns them as text, one ASCII character
    // per byte. Every byte is read through Memory, so a bad pointer traps like any load.
    // The whole string is read before anything is printed, so a string that runs into bad
    // memory traps without printing part of itself.
    private string ReadString(ulong address, ulong length)
    {
        StringBuilder text = new StringBuilder();
        for(ulong i = 0; i < length; i++)
        {
            text.Append((char)Memory.ReadUInt8(address + i));
        }
        return text.ToString();
    }
}