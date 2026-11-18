using Stack64.Core.Isa;

namespace Stack64.VM;

public partial class Machine
{
    // SUMMARY:
    // Runs a Branch group instruction (0x4_): compares two registers and, if the condition
    // holds, changes nextPc to the branch target.
    // Not written yet, so it throws NotImplementedException.
    private void ExecuteBranch(DecodedInstruction instruction, ref ulong nextPc)
    {
        throw new NotImplementedException();
    }
}
