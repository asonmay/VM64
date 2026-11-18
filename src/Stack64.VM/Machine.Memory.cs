using Stack64.Core.Isa;

namespace Stack64.VM;

public partial class Machine
{
    // SUMMARY:
    // Runs a Memory group instruction (0x3_): a load (ld8 to ld64) or a store (st8 to st64).
    // Not written yet, so it throws NotImplementedException.
    private void ExecuteMemory(DecodedInstruction instruction, ref ulong nextPc)
    {
        throw new NotImplementedException();
    }
}
