using Stack64.Core.Isa;

namespace Stack64.VM;

public partial class Machine
{
    // SUMMARY:
    // Runs a System group instruction (0x0_): halt or sys.
    // halt stops the machine by setting IsHalted, and keeps Pc on the halt instruction so
    // a debugger shows where the program stopped. sys is not written yet, so it throws
    // NotImplementedException.
    private void ExecuteSystem(DecodedInstruction instruction, ref ulong nextPc)
    {
        switch(instruction.Opcode)
        {
            case Opcode.Halt:
                IsHalted = true;
                nextPc = Pc;
                break;
            case Opcode.Sys:
                throw new NotImplementedException("Syscall instruction not implemented yet.");
            default:
                throw new InvalidOperationException("Unhandled System opcode.");
        }
    }
}
