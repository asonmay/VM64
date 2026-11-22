using Stack64.Core.Isa;

namespace Stack64.VM;

public partial class Machine
{
    // SUMMARY:
    // Runs a Branch group instruction (0x4_): compares rs and rt and, if the condition
    // holds, changes nextPc to the branch target. If it doesn't hold, nextPc is left alone,
    // so the next instruction runs. No register or memory changes.
    // The opcode's low bits pick the test (see docs/isa.md §4):
    //   bits 1-2: which comparison (0 = equal, 1 = less than signed, 2 = less than unsigned)
    //   bit 0:    1 flips the answer, which turns beq into bne, blt into bge, and bltu into bgeu
    // The target is Pc + offset * 4. The offset is in Imm, counts instructions, and is
    // relative to the branch's own address (Pc), not to nextPc. The add wraps, so a negative
    // offset branches backward.
    private void ExecuteBranch(DecodedInstruction instruction, ref ulong nextPc)
    {
        int condition = ((byte)instruction.Opcode >> 1) & 3;
        bool bit0 = ((byte)instruction.Opcode & 1) == 1;
        ulong rs = GetRegister(instruction.Rs);
        ulong rt = GetRegister(instruction.Rt);
        
        bool takeBranch;
        switch(condition)
        {
            case 0: // beq, bne
                takeBranch = (rs == rt) ^ bit0;
                break;
            case 1: // blt, bge
                takeBranch = ((long)rs < (long)rt) ^ bit0;
                break;
            case 2: // bltu, bgeu
                takeBranch = (rs < rt) ^ bit0;
                break;
            default:
                throw new InvalidOperationException("Unhandled branch condition.");
        }

        if (takeBranch)
        {
            nextPc = Pc + (ulong)instruction.Imm * 4;
        }
    }
}
