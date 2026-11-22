using Stack64.Core.Isa;
using Stack64.Core;
using Stack64.VM.Traps;
namespace Stack64.VM;

public partial class Machine
{
    // SUMMARY:
    // Runs a Jump group instruction (0x5_): jmp, call, jr, or callr. Changes nextPc to the
    // target, and the call forms also save the return address in the link register.
    // The opcode's low bits pick the instruction (see docs/isa.md §4):
    //   bit 1: where the target comes from. 0 = Pc + offset * 4 (jmp, call), with the offset
    //          in Imm, counted in instructions from the jump's own address. 1 = the address
    //          in register rs, used as it is (jr, callr).
    //   bit 0: 1 = also set lr (r14) to the address of the next instruction, so the code
    //          jumped to can come back with jr lr (call, callr).
    // For callr, rs is read before lr is written, so callr lr still jumps to the old lr.
    // Throws VmTrapException (MisalignedJump, with no Pc) if jr or callr has a target that
    // isn't a multiple of 4. This is checked first, so a trapped callr leaves lr alone.
    private void ExecuteJump(DecodedInstruction instruction, ref ulong nextPc)
    {
        bool bit0 = ((byte)instruction.Opcode & 1) == 1;
        bool bit1 = ((byte)instruction.Opcode & 2) == 2;
        if (!bit1)
        {
            if(bit0)
            {
                // call
                SetRegister(MachineConstants.LinkRegister, nextPc);
                nextPc = Pc + (ulong)instruction.Imm * 4;
            }
            else
            {
                // jmp
                nextPc = Pc + (ulong)instruction.Imm * 4;
            }
        }
        else
        {
            ulong address = GetRegister(instruction.Rs);
            if(address % 4 != 0)
            {
                throw new VmTrapException(TrapType.MisalignedJump, null, address);
            }
            if(bit0)
            {
                // callr
                SetRegister(MachineConstants.LinkRegister, nextPc);
                nextPc = address;
            }
            else
            {
                // jr
                nextPc = address;
            }
        }
    }
}
