using System.Buffers.Binary;
using Stack64.Core.Isa;
using Stack64.VM;
using Stack64.VM.Traps;

namespace Stack64.Tests.VM;

// SUMMARY:
// Tests for Machine.Step and Machine.Run: halting, the illegal-instruction trap,
// the step limit, and stepping a machine that has already halted.
public class MachineRunTests
{
    private const int TestSize = 0x4000;
    private const uint IllegalWord = 0x21000000;

    // SUMMARY:
    // Checks that an empty program (memory is all zeros, and 0x00 is halt) halts after
    // one step, with pc still on the halt at 0x1000.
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
    // Checks that a program which halts on its last allowed step is reported as Halted,
    // not StepLimit.
    [Fact]
    public void Run_HaltOnLastAllowedStep_IsHalted()
    {
        Machine machine = new Machine(TestSize);

        RunResult result = machine.Run(1);

        Assert.Equal(StopReason.Halted, result.Reason);
    }

    // SUMMARY:
    // Checks that a reserved opcode (0x21) stops the run with an IllegalInstruction trap
    // that carries the pc, that the trapped instruction isn't counted as a step, and that
    // pc still points at it.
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
    // Checks that a run with no steps allowed stops with StepLimit before running anything.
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
    // Checks that Step throws the trap itself (Run is what turns it into a result),
    // with the pc filled in.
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
    // Checks that stepping a machine that has already halted throws
    // InvalidOperationException and leaves pc where it was.
    [Fact]
    public void Step_AfterHalt_Throws()
    {
        Machine machine = new Machine(TestSize);
        machine.Step();

        Assert.Throws<InvalidOperationException>(() => machine.Step());
        Assert.Equal(0x1000UL, machine.Pc);
    }
}
