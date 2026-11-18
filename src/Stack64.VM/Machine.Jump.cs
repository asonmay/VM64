using Stack64.Core.Isa;

namespace Stack64.VM;

public partial class Machine
{
    // SUMMARY:
    // Runs a Jump group instruction (0x5_): jmp, call, jr, or callr. Changes nextPc to the
    // target, and the call forms also save the return address in the link register.
    // Not written yet, so it throws NotImplementedException.
    private void ExecuteJump(DecodedInstruction instruction, ref ulong nextPc)
    {
        throw new NotImplementedException();
    }
}
