using System.Globalization;
using System.Text;

using Stack64.Core.Isa;
using Stack64.VM.Traps;

namespace Stack64.VM;

public partial class Machine
{
    // SUMMARY:
    // Runs halt or sys. halt stops the machine and leaves Pc on the halt.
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
    // Runs the service that imm selects, using IO for input and output.
    // Traps with UnknownSyscall if the service number isn't assigned.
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
    // Reads length bytes at address as ASCII text. It reads the whole string before
    // printing, so a bad pointer traps without printing part of it.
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