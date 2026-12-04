using VM64.Core.Isa;
using VM64.Core;
using VM64.Runtime.Traps;
namespace VM64.Runtime;

public partial class Machine
{
    // SUMMARY:
    // Runs jmp, call, jr, or callr. Opcode bit 1 means the target is in rs instead of
    // Pc + offset * 4, and bit 0 means also save the return address in lr.
    // Traps with MisalignedJump if a register target isn't a multiple of 4.
    private void ExecuteJump(DecodedInstruction instruction, ref ulong nextPc)
    {
        bool savesReturn = ((byte)instruction.Opcode & 1) == 1;
        bool targetInRegister = ((byte)instruction.Opcode & 2) == 2;

        ulong target;
        if (targetInRegister)
        {
            target = GetRegister(instruction.Rs);
            if(target % MachineConstants.InstructionSize != 0)
            {
                throw new VmTrapException(TrapType.MisalignedJump, null, target);
            }
        }
        else
        {
            target = Pc + (ulong)instruction.Imm * MachineConstants.InstructionSize;
        }

        if(savesReturn)
        {
            SetRegister(MachineConstants.LinkRegister, nextPc);
        }
        nextPc = target;
    }
}
