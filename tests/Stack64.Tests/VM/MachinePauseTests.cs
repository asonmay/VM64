using Stack64.Core.Isa;
using Stack64.VM;
using Stack64.VM.IO;
using static Stack64.Tests.VM.TestPrograms;

namespace Stack64.Tests.VM;

// SUMMARY:
// Tests for running in slices: the frame syscall, read char waiting for input, and poll char.
public class MachinePauseTests
{
    // SUMMARY:
    // Checks that each frame syscall ends a Run, and the next Run continues after it.
    [Fact]
    public void Frame_EndsEachRunAndContinues()
    {
        Machine machine = Load(
            I(Opcode.Addi, rd: 1, rs: 1, imm: 1),
            Sys(Syscall.Frame),
            I(Opcode.Addi, rd: 1, rs: 1, imm: 1),
            Sys(Syscall.Frame),
            Halt());

        RunResult first = machine.Run(StepLimit);
        Assert.Equal(StopReason.Yielded, first.Reason);
        Assert.Equal(2L, first.Steps);
        Assert.Equal(0x1008UL, machine.Pc);
        Assert.Equal(1UL, machine.GetRegister(1));

        RunResult second = machine.Run(StepLimit);
        Assert.Equal(StopReason.Yielded, second.Reason);
        Assert.Equal(2L, second.Steps);
        Assert.Equal(2UL, machine.GetRegister(1));

        RunResult last = machine.Run(StepLimit);
        Assert.Equal(StopReason.Halted, last.Reason);
        Assert.Equal(1L, last.Steps);
    }

    // SUMMARY:
    // Checks that HasYielded is set by a frame step and cleared by the next step.
    [Fact]
    public void HasYielded_OnlyAfterTheFrameStep()
    {
        Machine machine = Load(Sys(Syscall.Frame), Halt());

        machine.Step();
        Assert.True(machine.HasYielded);

        machine.Step();
        Assert.False(machine.HasYielded);
    }

    // SUMMARY:
    // Checks that read char with no input yet pauses on the sys, and gets the character
    // once it's added.
    [Fact]
    public void ReadChar_NoInputYet_WaitsOnTheSys()
    {
        QueuedSystemIO io = new QueuedSystemIO();
        Machine machine = Load(io, [],
            I(Opcode.Addi, rd: 1, rs: 0, imm: 7),
            Sys(Syscall.ReadChar),
            Halt());

        RunResult waiting = machine.Run(StepLimit);
        Assert.Equal(StopReason.WaitingForInput, waiting.Reason);
        Assert.Equal(1L, waiting.Steps);
        Assert.Equal(0x1004UL, machine.Pc);
        Assert.True(machine.IsWaitingForInput);
        Assert.Equal(7UL, machine.GetRegister(1));

        RunResult stillWaiting = machine.Run(StepLimit);
        Assert.Equal(StopReason.WaitingForInput, stillWaiting.Reason);
        Assert.Equal(0L, stillWaiting.Steps);

        io.AddInput("x");
        RunResult done = machine.Run(StepLimit);
        Assert.Equal(StopReason.Halted, done.Reason);
        Assert.Equal(2L, done.Steps);
        Assert.Equal((ulong)'x', machine.GetRegister(1));
        Assert.False(machine.IsWaitingForInput);
    }

    // SUMMARY:
    // Checks that read char returns -1 once the input is closed instead of waiting.
    [Fact]
    public void ReadChar_InputClosed_ReturnsMinusOne()
    {
        QueuedSystemIO io = new QueuedSystemIO();
        io.CloseInput();

        Machine machine = Run(io, [], Sys(Syscall.ReadChar), Halt());

        Assert.Equal(ulong.MaxValue, machine.GetRegister(1));
    }

    // SUMMARY:
    // Checks that poll char returns -1 right away with no input, then the typed character.
    [Fact]
    public void PollChar_NeverWaits()
    {
        QueuedSystemIO io = new QueuedSystemIO();
        Machine machine = Load(io, [],
            Sys(Syscall.PollChar),
            I(Opcode.Addi, rd: 3, rs: 1, imm: 0),
            Sys(Syscall.Frame),
            Sys(Syscall.PollChar),
            Halt());

        Assert.Equal(StopReason.Yielded, machine.Run(StepLimit).Reason);
        io.AddInput("k");
        Assert.Equal(StopReason.Halted, machine.Run(StepLimit).Reason);

        Assert.Equal(ulong.MaxValue, machine.GetRegister(3));
        Assert.Equal((ulong)'k', machine.GetRegister(1));
    }

    // SUMMARY:
    // Checks a game-style loop: poll until a key arrives, yielding a frame each time.
    //   0x1000  loop: sys 17
    //   0x1004  bge r1, r0, got
    //   0x1008  sys 16
    //   0x100C  jmp loop
    //   0x1010  got: halt
    [Fact]
    public void PollLoop_YieldsFramesUntilAKeyArrives()
    {
        QueuedSystemIO io = new QueuedSystemIO();
        Machine machine = Load(io, [],
            Sys(Syscall.PollChar),
            B(Opcode.Bge, rs: 1, rt: 0, offset: 3),
            Sys(Syscall.Frame),
            J(Opcode.Jmp, offset: -3),
            Halt());

        for (int frame = 0; frame < 5; frame++)
        {
            Assert.Equal(StopReason.Yielded, machine.Run(StepLimit).Reason);
        }
        io.AddInput("q");

        Assert.Equal(StopReason.Halted, machine.Run(StepLimit).Reason);
        Assert.Equal((ulong)'q', machine.GetRegister(1));
    }
}
