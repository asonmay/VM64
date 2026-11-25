using Stack64.Core;
using Stack64.Core.Isa;

namespace Stack64.VM;

public partial class Machine
{
    // SUMMARY:
    // Runs a branch: compares rs and rt, and if the test passes, jumps to Pc + offset * 4.
    // Opcode bits 1-2 pick the comparison and bit 0 inverts it (beq becomes bne).
    private void ExecuteBranch(DecodedInstruction instruction, ref ulong nextPc)
    {
        int comparison = ((byte)instruction.Opcode >> 1) & 3;
        bool invert = ((byte)instruction.Opcode & 1) == 1;
        ulong rs = GetRegister(instruction.Rs);
        ulong rt = GetRegister(instruction.Rt);
        
        bool takeBranch;
        switch(comparison)
        {
            case 0:
                takeBranch = (rs == rt) ^ invert;
                break;
            case 1:
                takeBranch = ((long)rs < (long)rt) ^ invert;
                break;
            case 2:
                takeBranch = (rs < rt) ^ invert;
                break;
            default:
                throw new InvalidOperationException("Unhandled branch comparison.");
        }

        if (takeBranch)
        {
            nextPc = Pc + (ulong)instruction.Imm * MachineConstants.InstructionSize;
        }
    }
}
