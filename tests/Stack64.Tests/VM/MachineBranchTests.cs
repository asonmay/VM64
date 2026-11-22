using Stack64.Core.Isa;
using Stack64.VM;
using Stack64.VM.Traps;
using static Stack64.Tests.VM.TestPrograms;

namespace Stack64.Tests.VM;

// SUMMARY:
// Tests for running branch instructions (0x4_) through the machine: each of the six
// conditions taken and not taken, signed against unsigned, where the target lands
// (forward, backward, and on the branch itself), and what happens when a branch goes
// somewhere no instruction can be fetched from.
public class MachineBranchTests
{
    // SUMMARY:
    // Checks whether each branch is taken for a pair of values. The branch sits at 0x1000
    // with an offset of 3, so pc ends at 0x100C if it is taken and 0x1004 if it is not.
    // The rows cover equal values, both orders, -1 against 1 (where signed and unsigned
    // disagree), the signed extremes, and values that differ only above bit 31 (to catch
    // comparing just the low 32 bits).
    [Theory]
    [InlineData(Opcode.Beq, 5UL, 5UL, true)]
    [InlineData(Opcode.Beq, 5UL, 6UL, false)]
    [InlineData(Opcode.Beq, 0x100000000UL, 0UL, false)]
    [InlineData(Opcode.Bne, 5UL, 6UL, true)]
    [InlineData(Opcode.Bne, 5UL, 5UL, false)]
    [InlineData(Opcode.Bne, 0x100000000UL, 0UL, true)]
    [InlineData(Opcode.Blt, 3UL, 5UL, true)]
    [InlineData(Opcode.Blt, 5UL, 3UL, false)]
    [InlineData(Opcode.Blt, 5UL, 5UL, false)]
    [InlineData(Opcode.Blt, 0xFFFFFFFFFFFFFFFFUL, 1UL, true)]
    [InlineData(Opcode.Blt, 1UL, 0xFFFFFFFFFFFFFFFFUL, false)]
    [InlineData(Opcode.Blt, 0x8000000000000000UL, 0x7FFFFFFFFFFFFFFFUL, true)]
    [InlineData(Opcode.Blt, 0UL, 0x100000000UL, true)]
    [InlineData(Opcode.Bge, 5UL, 3UL, true)]
    [InlineData(Opcode.Bge, 5UL, 5UL, true)]
    [InlineData(Opcode.Bge, 3UL, 5UL, false)]
    [InlineData(Opcode.Bge, 1UL, 0xFFFFFFFFFFFFFFFFUL, true)]
    [InlineData(Opcode.Bge, 0xFFFFFFFFFFFFFFFFUL, 1UL, false)]
    [InlineData(Opcode.Bge, 0x7FFFFFFFFFFFFFFFUL, 0x8000000000000000UL, true)]
    [InlineData(Opcode.Bltu, 3UL, 5UL, true)]
    [InlineData(Opcode.Bltu, 5UL, 3UL, false)]
    [InlineData(Opcode.Bltu, 5UL, 5UL, false)]
    [InlineData(Opcode.Bltu, 1UL, 0xFFFFFFFFFFFFFFFFUL, true)]
    [InlineData(Opcode.Bltu, 0xFFFFFFFFFFFFFFFFUL, 1UL, false)]
    [InlineData(Opcode.Bltu, 0x7FFFFFFFFFFFFFFFUL, 0x8000000000000000UL, true)]
    [InlineData(Opcode.Bgeu, 5UL, 3UL, true)]
    [InlineData(Opcode.Bgeu, 5UL, 5UL, true)]
    [InlineData(Opcode.Bgeu, 3UL, 5UL, false)]
    [InlineData(Opcode.Bgeu, 0xFFFFFFFFFFFFFFFFUL, 1UL, true)]
    [InlineData(Opcode.Bgeu, 1UL, 0xFFFFFFFFFFFFFFFFUL, false)]
    [InlineData(Opcode.Bgeu, 0x8000000000000000UL, 0x7FFFFFFFFFFFFFFFUL, true)]
    public void Branch_IsTakenOnlyWhenConditionHolds(Opcode opcode, ulong a, ulong b, bool taken)
    {
        Machine machine = Load(B(opcode, rs: 1, rt: 2, offset: 3));
        machine.SetRegister(1, a);
        machine.SetRegister(2, b);

        machine.Step();

        ulong expectedPc = taken ? 0x100CUL : 0x1004UL;
        Assert.Equal(expectedPc, machine.Pc);
    }

    // SUMMARY:
    // Checks that a branch changes no register, whether it is taken or not.
    [Theory]
    [InlineData(Opcode.Beq)]
    [InlineData(Opcode.Bne)]
    public void Branch_ChangesNoRegisters(Opcode opcode)
    {
        Machine machine = Load(B(opcode, rs: 1, rt: 2, offset: 3));
        for (int r = 1; r < 15; r++)
        {
            machine.SetRegister(r, 7);
        }

        machine.Step();

        for (int r = 1; r < 15; r++)
        {
            Assert.Equal(7UL, machine.GetRegister(r));
        }
        Assert.Equal((ulong)MemorySize, machine.GetRegister(15));
    }

    // SUMMARY:
    // Checks that comparing against r0 works, which is how beqz and bnez are built:
    // beq rs, r0 is taken when rs is 0, and bne rs, r0 is taken when it is not.
    [Theory]
    [InlineData(Opcode.Beq, 0UL, true)]
    [InlineData(Opcode.Beq, 9UL, false)]
    [InlineData(Opcode.Bne, 9UL, true)]
    [InlineData(Opcode.Bne, 0UL, false)]
    public void Branch_AgainstR0_TestsForZero(Opcode opcode, ulong value, bool taken)
    {
        Machine machine = Load(B(opcode, rs: 1, rt: 0, offset: 3));
        machine.SetRegister(1, value);

        machine.Step();

        ulong expectedPc = taken ? 0x100CUL : 0x1004UL;
        Assert.Equal(expectedPc, machine.Pc);
    }

    // SUMMARY:
    // Checks that a taken forward branch skips the instructions between it and its target:
    // the addi that would put 99 in r1 never runs.
    [Fact]
    public void Run_TakenForwardBranch_SkipsInstruction()
    {
        Machine machine = Run(
            I(Opcode.Addi, rd: 1, rs: 0, imm: 1),
            B(Opcode.Beq, rs: 0, rt: 0, offset: 2),
            I(Opcode.Addi, rd: 1, rs: 0, imm: 99),
            Halt());

        Assert.Equal(1UL, machine.GetRegister(1));
        Assert.Equal(0x100CUL, machine.Pc);
    }

    // SUMMARY:
    // Checks that a branch which is not taken falls through to the next instruction:
    // the addi after it runs.
    [Fact]
    public void Run_NotTakenBranch_FallsThrough()
    {
        Machine machine = Run(
            I(Opcode.Addi, rd: 1, rs: 0, imm: 1),
            B(Opcode.Bne, rs: 0, rt: 0, offset: 2),
            I(Opcode.Addi, rd: 1, rs: 0, imm: 99),
            Halt());

        Assert.Equal(99UL, machine.GetRegister(1));
    }

    // SUMMARY:
    // Checks a backward branch with a loop that adds 5 + 4 + 3 + 2 + 1. The bne at the
    // bottom goes back two instructions until the counter reaches 0.
    [Fact]
    public void Run_BackwardBranchLoop_SumsToFifteen()
    {
        Machine machine = Load(
            I(Opcode.Addi, rd: 1, rs: 0, imm: 5),
            I(Opcode.Addi, rd: 2, rs: 0, imm: 0),
            R(Opcode.Add, rd: 2, rs: 2, rt: 1),
            I(Opcode.Addi, rd: 1, rs: 1, imm: -1),
            B(Opcode.Bne, rs: 1, rt: 0, offset: -2),
            Halt());

        RunResult result = machine.Run(StepLimit);

        Assert.Equal(StopReason.Halted, result.Reason);
        Assert.Equal(15UL, machine.GetRegister(2));
        Assert.Equal(0UL, machine.GetRegister(1));
        Assert.Equal(18L, result.Steps);
    }

    // SUMMARY:
    // Checks a loop that counts up with a signed compare: it runs while r1 < 3, starting
    // from -2, so the body runs 5 times. An unsigned compare would stop at once, because
    // -2 is a huge unsigned number.
    [Fact]
    public void Run_LoopWithSignedCompare_CountsFromNegative()
    {
        Machine machine = Run(
            I(Opcode.Addi, rd: 1, rs: 0, imm: -2),
            I(Opcode.Addi, rd: 2, rs: 0, imm: 3),
            I(Opcode.Addi, rd: 3, rs: 3, imm: 1),
            I(Opcode.Addi, rd: 1, rs: 1, imm: 1),
            B(Opcode.Blt, rs: 1, rt: 2, offset: -2),
            Halt());

        Assert.Equal(5UL, machine.GetRegister(3));
        Assert.Equal(3UL, machine.GetRegister(1));
    }

    // SUMMARY:
    // Checks that the offset is measured from the branch's own address, not from the
    // instruction after it. The branch is at 0x1004 with an offset of 2, so it lands on
    // 0x100C. Measuring from the next instruction would give 0x1010.
    [Fact]
    public void TakenBranch_TargetIsRelativeToTheBranchItself()
    {
        Machine machine = Load(
            I(Opcode.Addi, rd: 0, rs: 0, imm: 0),
            B(Opcode.Beq, rs: 0, rt: 0, offset: 2));

        machine.Step();
        machine.Step();

        Assert.Equal(0x100CUL, machine.Pc);
    }

    // SUMMARY:
    // Checks that an offset of -1 goes to the instruction just before the branch.
    [Fact]
    public void TakenBranch_WithOffsetMinusOne_GoesToPreviousInstruction()
    {
        Machine machine = Load(
            I(Opcode.Addi, rd: 0, rs: 0, imm: 0),
            B(Opcode.Beq, rs: 0, rt: 0, offset: -1));

        machine.Step();
        machine.Step();

        Assert.Equal(0x1000UL, machine.Pc);
    }

    // SUMMARY:
    // Checks that an offset of 0 branches to the branch itself, so the program loops
    // forever and Run stops at the step limit with pc still on the branch.
    [Fact]
    public void Run_BranchToItself_HitsStepLimit()
    {
        Machine machine = Load(B(Opcode.Beq, rs: 0, rt: 0, offset: 0));

        RunResult result = machine.Run(100);

        Assert.Equal(StopReason.StepLimit, result.Reason);
        Assert.Equal(100L, result.Steps);
        Assert.Equal(0x1000UL, machine.Pc);
        Assert.False(machine.IsHalted);
    }

    // SUMMARY:
    // Checks that a not-taken branch ignores its offset, even one that would leave memory.
    [Fact]
    public void NotTakenBranch_IgnoresItsOffset()
    {
        Machine machine = Load(B(Opcode.Bne, rs: 0, rt: 0, offset: 32767));

        machine.Step();

        Assert.Equal(0x1004UL, machine.Pc);
    }

    // SUMMARY:
    // Checks a branch into the null page. The branch itself succeeds and moves pc to
    // address 0. The trap comes on the next step, when the fetch fails, and it is a
    // NullFetch whose pc is the bad target.
    [Fact]
    public void BranchIntoNullPage_TrapsOnTheNextFetch()
    {
        Machine machine = Load(B(Opcode.Beq, rs: 0, rt: 0, offset: -0x400));

        machine.Step();
        Assert.Equal(0UL, machine.Pc);

        VmTrapException trap = Assert.Throws<VmTrapException>(() => machine.Step());

        Assert.Equal(TrapType.NullFetch, trap.Type);
        Assert.Equal(0UL, trap.Pc);
    }

    // SUMMARY:
    // Checks a branch past the end of memory. Like the null page case, the branch
    // succeeds and the next fetch traps, this time with OutOfBounds.
    [Fact]
    public void BranchPastEndOfMemory_TrapsOnTheNextFetch()
    {
        Machine machine = Load(B(Opcode.Beq, rs: 0, rt: 0, offset: 0xC00));

        machine.Step();
        Assert.Equal((ulong)MemorySize, machine.Pc);

        VmTrapException trap = Assert.Throws<VmTrapException>(() => machine.Step());

        Assert.Equal(TrapType.OutOfBounds, trap.Type);
        Assert.Equal((ulong)MemorySize, trap.Pc);
    }
}
