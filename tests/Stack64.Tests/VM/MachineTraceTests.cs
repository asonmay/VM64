using Stack64.Core.Isa;
using Stack64.VM;
using Stack64.VM.Traps;
using static Stack64.Tests.VM.TestPrograms;

namespace Stack64.Tests.VM;

// SUMMARY:
// Tests for the Machine.BeforeStep trace hook.
public class MachineTraceTests
{
    // SUMMARY:
    // Checks that the hook fires once per step with the pc and word of each instruction,
    // including the jumps back around a loop.
    [Fact]
    public void BeforeStep_FiresOncePerStepWithPcAndWord()
    {
        Machine machine = Load(
            I(Opcode.Addi, 1, 0, 2),
            I(Opcode.Addi, 1, 1, -1),
            B(Opcode.Bne, 1, 0, -1),
            Halt());
        List<ulong> pcs = new List<ulong>();
        List<uint> words = new List<uint>();
        machine.BeforeStep += (pc, word) =>
        {
            pcs.Add(pc);
            words.Add(word);
        };

        RunResult result = machine.Run(StepLimit);

        Assert.Equal(StopReason.Halted, result.Reason);
        Assert.Equal(new ulong[] { 0x1000, 0x1004, 0x1008, 0x1004, 0x1008, 0x100C }, pcs);
        Assert.Equal(result.Steps, pcs.Count);
        Assert.Equal(InstructionEncoder.Encode(I(Opcode.Addi, 1, 0, 2)), words[0]);
        Assert.Equal(0u, words[^1]);
    }

    // SUMMARY:
    // Checks that the hook still fires for an instruction that traps, since it runs before execution.
    [Fact]
    public void BeforeStep_FiresBeforeATrappingInstruction()
    {
        Machine machine = Load(R(Opcode.Div, 1, 1, 0));
        int calls = 0;
        machine.BeforeStep += (pc, word) => calls++;

        Assert.Throws<VmTrapException>(() => machine.Step());
        Assert.Equal(1, calls);
    }
}
