using System.Globalization;
using System.Text;

using VM64.Core.Isa;
using VM64.Runtime.IO;
using VM64.Runtime.Traps;

namespace VM64.Runtime;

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
    // Read char with no input yet leaves Pc on the sys and sets IsWaitingForInput, so it
    // runs again later. Frame sets HasYielded. Poll char never waits: no input gives -1.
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
                int c = IO.ReadChar();
                if(c == ISystemIO.NoInputYet)
                {
                    IsWaitingForInput = true;
                    nextPc = Pc;
                }
                else
                {
                    SetRegister(1, (ulong)(long)c);
                }
                break;
            case Syscall.PollChar:
                int polled = IO.ReadChar();
                if(polled < 0)
                {
                    polled = ISystemIO.EndOfInput;
                }
                SetRegister(1, (ulong)(long)polled);
                break;
            case Syscall.Frame:
                HasYielded = true;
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