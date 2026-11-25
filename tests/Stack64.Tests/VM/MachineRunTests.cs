using System.Buffers.Binary;
using Stack64.Core.Isa;
using Stack64.VM;
using Stack64.VM.Traps;

namespace Stack64.Tests.VM;

// SUMMARY:
// Tests for Machine.Step and Machine.Run.
public class MachineRunTests
{
    private const int TestSize = 0x4000;
    private const uint IllegalWord = 0x21000000;

    // SUMMARY:
    // Checks that an empty program halts after one step.
    [Fact]
    public void Run_EmptyProgram_HaltsAfterOneStep()
    {
        Machine machine = new Machine(TestSize);

        RunResult result = machine.Run(100);

        Assert.Equal(StopReason.Halted, result.Reason);
        Assert.Equal(1L, result.Steps);
        Assert.Null(result.Trap);
        Assert.True(machine.IsHalted);
        Assert.Equal(0x1000UL, machine.Pc);
    }

    // SUMMARY:
    // Checks that halting on the last allowed step counts as Halted.
    [Fact]
    public void Run_HaltOnLastAllowedStep_IsHalted()
    {
        Machine machine = new Machine(TestSize);

        RunResult result = machine.Run(1);

        Assert.Equal(StopReason.Halted, result.Reason);
    }

    // SUMMARY:
    // Checks that an illegal instruction stops the run as Trapped.
    [Fact]
    public void Run_IllegalInstruction_Traps()
    {
        Machine machine = new Machine(TestSize);
        byte[] program = new byte[4];
        BinaryPrimitives.WriteUInt32LittleEndian(program, IllegalWord);
        machine.LoadProgram(program);

        RunResult result = machine.Run(100);

        Assert.Equal(StopReason.Trapped, result.Reason);
        Assert.NotNull(result.Trap);
        Assert.Equal(TrapType.IllegalInstruction, result.Trap.Type);
        Assert.Equal(0x1000UL, result.Trap.Pc);
        Assert.Equal(0L, result.Steps);
        Assert.Equal(0x1000UL, machine.Pc);
        Assert.False(machine.IsHalted);
    }

    // SUMMARY:
    // Checks that a run with 0 steps allowed stops at the step limit.
    [Fact]
    public void Run_ZeroMaxSteps_IsStepLimit()
    {
        Machine machine = new Machine(TestSize);

        RunResult result = machine.Run(0);

        Assert.Equal(StopReason.StepLimit, result.Reason);
        Assert.Equal(0L, result.Steps);
        Assert.False(machine.IsHalted);
    }

    // SUMMARY:
    // Checks that Step throws the trap with pc set.
    [Fact]
    public void Step_IllegalInstruction_ThrowsTrapWithPc()
    {
        Machine machine = new Machine(TestSize);
        byte[] program = new byte[4];
        BinaryPrimitives.WriteUInt32LittleEndian(program, IllegalWord);
        machine.LoadProgram(program);

        VmTrapException trap = Assert.Throws<VmTrapException>(() => machine.Step());

        Assert.Equal(TrapType.IllegalInstruction, trap.Type);
        Assert.Equal(0x1000UL, trap.Pc);
    }

    // SUMMARY:
    // Checks that stepping a halted machine throws.
    [Fact]
    public void Step_AfterHalt_Throws()
    {
        Machine machine = new Machine(TestSize);
        machine.Step();

        Assert.Throws<InvalidOperationException>(() => machine.Step());
        Assert.Equal(0x1000UL, machine.Pc);
    }
}
