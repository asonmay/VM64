using Stack64.Core.Isa;

namespace Stack64.VM;

public partial class Machine
{
    // SUMMARY:
    // Runs an AluR group instruction (0x1_): math or logic on two registers, like add or sub.
    // Not written yet, so it throws NotImplementedException.
    private void ExecuteAluR(DecodedInstruction instruction, ref ulong nextPc)
    {
        throw new NotImplementedException();
    }

    // SUMMARY:
    // Runs an AluI group instruction (0x2_): math or logic on a register and an immediate,
    // like addi, plus movz and movk.
    // Not written yet, so it throws NotImplementedException.
    private void ExecuteAluI(DecodedInstruction instruction, ref ulong nextPc)
    {
        throw new NotImplementedException();
    }
}
