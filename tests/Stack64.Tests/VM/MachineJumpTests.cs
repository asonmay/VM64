using Stack64.Core;
using Stack64.Core.Isa;
using Stack64.VM;
using Stack64.VM.Traps;
using static Stack64.Tests.VM.TestPrograms;

namespace Stack64.Tests.VM;

// SUMMARY:
// Tests for running jmp, call, jr, and callr through the machine.
public class MachineJumpTests
{
    private const int Lr = MachineConstants.LinkRegister;
    private const int Sp = MachineConstants.StackPointer;
    private const ulong Far = 0x2000;

    // SUMMARY:
    // Checks that jmp skips instructions.
    [Fact]
    public void Run_Jmp_SkipsInstruction()
    {
        Machine machine = Run(
            I(Opcode.Addi, rd: 1, rs: 0, imm: 1),
            J(Opcode.Jmp, offset: 2),
            I(Opcode.Addi, rd: 1, rs: 0, imm: 99),
            Halt());

        Assert.Equal(1UL, machine.GetRegister(1));
        Assert.Equal(0x100CUL, machine.Pc);
    }

    // SUMMARY:
    // Checks that jmp and call targets are measured from the jump itself.
    [Theory]
    [InlineData(Opcode.Jmp, 2L, 0x100CUL)]
    [InlineData(Opcode.Jmp, 1L, 0x1008UL)]
    [InlineData(Opcode.Jmp, -1L, 0x1000UL)]
    [InlineData(Opcode.Jmp, 100L, 0x1194UL)]
    [InlineData(Opcode.Call, 2L, 0x100CUL)]
    [InlineData(Opcode.Call, 1L, 0x1008UL)]
    [InlineData(Opcode.Call, -1L, 0x1000UL)]
    [InlineData(Opcode.Call, 100L, 0x1194UL)]
    public void JmpAndCall_TargetIsRelativeToTheJumpItself(Opcode opcode, long offset, ulong expectedPc)
    {
        Machine machine = Load(
            I(Opcode.Addi, rd: 0, rs: 0, imm: 0),
            J(opcode, offset));

        machine.Step();
        machine.Step();

        Assert.Equal(expectedPc, machine.Pc);
    }

    // SUMMARY:
    // Checks that jumping to itself loops until the step limit.
    [Fact]
    public void Run_JmpToItself_HitsStepLimit()
    {
        Machine machine = Load(J(Opcode.Jmp, offset: 0));

        RunResult result = machine.Run(100);

        Assert.Equal(StopReason.StepLimit, result.Reason);
        Assert.Equal(100L, result.Steps);
        Assert.Equal(0x1000UL, machine.Pc);
    }

    // SUMMARY:
    // Checks that jmp leaves lr alone.
    [Fact]
    public void Jmp_DoesNotChangeLr()
    {
        Machine machine = Load(J(Opcode.Jmp, offset: 2));
        machine.SetRegister(Lr, 77);

        machine.Step();

        Assert.Equal(77UL, machine.GetRegister(Lr));
    }

    // SUMMARY:
    // Checks that call sets lr to the next instruction.
    [Theory]
    [InlineData(3L)]
    [InlineData(-1L)]
    [InlineData(0L)]
    public void Call_SetsLrToTheNextInstruction(long offset)
    {
        Machine machine = Load(
            I(Opcode.Addi, rd: 0, rs: 0, imm: 0),
            J(Opcode.Call, offset));
        machine.SetRegister(Lr, 77);

        machine.Step();
        machine.Step();

        Assert.Equal(0x1008UL, machine.GetRegister(Lr));
    }

    // SUMMARY:
    // Checks that jr jumps to the address in rs.
    [Fact]
    public void Jr_JumpsToAddressInRegister()
    {
        Machine machine = Load(R(Opcode.Jr, rd: 0, rs: 1, rt: 0));
        machine.SetRegister(1, Far);
        machine.SetRegister(Lr, 77);

        machine.Step();

        Assert.Equal(Far, machine.Pc);
        Assert.Equal(Far, machine.GetRegister(1));
        Assert.Equal(77UL, machine.GetRegister(Lr));
    }

    // SUMMARY:
    // Checks that jr can jump to any aligned address.
    [Theory]
    [InlineData(0x1000UL)]
    [InlineData(0x1004UL)]
    [InlineData(0x3FFCUL)]
    public void Jr_CanJumpToAnyAlignedAddress(ulong target)
    {
        Machine machine = Load(
            I(Opcode.Addi, rd: 0, rs: 0, imm: 0),
            R(Opcode.Jr, rd: 0, rs: 1, rt: 0));
        machine.SetRegister(1, target);

        machine.Step();
        machine.Step();

        Assert.Equal(target, machine.Pc);
    }

    // SUMMARY:
    // Checks that callr jumps to rs and sets lr.
    [Fact]
    public void Callr_JumpsToRegisterAndSetsLr()
    {
        Machine machine = Load(
            I(Opcode.Addi, rd: 0, rs: 0, imm: 0),
            R(Opcode.Callr, rd: 0, rs: 1, rt: 0));
        machine.SetRegister(1, Far);
        machine.SetRegister(Lr, 77);

        machine.Step();
        machine.Step();

        Assert.Equal(Far, machine.Pc);
        Assert.Equal(0x1008UL, machine.GetRegister(Lr));
        Assert.Equal(Far, machine.GetRegister(1));
    }

    // SUMMARY:
    // Checks that callr lr jumps to the old lr.
    [Fact]
    public void Callr_ThroughLr_JumpsToOldLrThenSetsNewLr()
    {
        Machine machine = Load(R(Opcode.Callr, rd: 0, rs: Lr, rt: 0));
        machine.SetRegister(Lr, Far);

        machine.Step();

        Assert.Equal(Far, machine.Pc);
        Assert.Equal(0x1004UL, machine.GetRegister(Lr));
    }

    // SUMMARY:
    // Checks that jumps change no register except lr.
    [Theory]
    [InlineData(Opcode.Jmp)]
    [InlineData(Opcode.Call)]
    [InlineData(Opcode.Jr)]
    [InlineData(Opcode.Callr)]
    public void Jump_ChangesNoRegisterExceptLr(Opcode opcode)
    {
        bool usesRegister = opcode == Opcode.Jr || opcode == Opcode.Callr;
        Machine machine = usesRegister
            ? Load(R(opcode, rd: 0, rs: 1, rt: 0))
            : Load(J(opcode, offset: 2));
        for (int r = 1; r < Lr; r++)
        {
            machine.SetRegister(r, Far);
        }

        machine.Step();

        for (int r = 1; r < Lr; r++)
        {
            Assert.Equal(Far, machine.GetRegister(r));
        }
        Assert.Equal((ulong)MemorySize, machine.GetRegister(Sp));
    }

    // SUMMARY:
    // Checks that jr or callr to a misaligned address traps.
    [Theory]
    [InlineData(Opcode.Jr, 0x2001UL)]
    [InlineData(Opcode.Jr, 0x2002UL)]
    [InlineData(Opcode.Jr, 0x2003UL)]
    [InlineData(Opcode.Callr, 0x2001UL)]
    [InlineData(Opcode.Callr, 0x2002UL)]
    [InlineData(Opcode.Callr, 0x2003UL)]
    public void JumpToMisalignedAddress_Traps(Opcode opcode, ulong target)
    {
        Machine machine = Load(R(opcode, rd: 0, rs: 1, rt: 0));
        machine.SetRegister(1, target);
        machine.SetRegister(Lr, 77);

        VmTrapException trap = Assert.Throws<VmTrapException>(() => machine.Step());

        Assert.Equal(TrapType.MisalignedJump, trap.Type);
        Assert.Equal(0x1000UL, trap.Pc);
        Assert.Equal(target, trap.Address);
        Assert.Equal(0x1000UL, machine.Pc);
        Assert.Equal(77UL, machine.GetRegister(Lr));
    }

    // SUMMARY:
    // Checks that Run reports a misaligned jump as Trapped.
    [Fact]
    public void Run_MisalignedJr_StopsWithTrap()
    {
        Machine machine = Load(
            I(Opcode.Addi, rd: 1, rs: 0, imm: 0x2002),
            R(Opcode.Jr, rd: 0, rs: 1, rt: 0));

        RunResult result = machine.Run(StepLimit);

        Assert.Equal(StopReason.Trapped, result.Reason);
        Assert.Equal(1L, result.Steps);
        Assert.NotNull(result.Trap);
        Assert.Equal(TrapType.MisalignedJump, result.Trap.Type);
        Assert.Equal(0x1004UL, result.Trap.Pc);
    }

    // SUMMARY:
    // Checks that jr lr at the top level traps on the next fetch.
    [Fact]
    public void JrLr_AtTopLevel_TrapsOnTheNextFetch()
    {
        Machine machine = Load(R(Opcode.Jr, rd: 0, rs: Lr, rt: 0));

        machine.Step();
        Assert.Equal(0UL, machine.Pc);

        VmTrapException trap = Assert.Throws<VmTrapException>(() => machine.Step());

        Assert.Equal(TrapType.NullFetch, trap.Type);
        Assert.Equal(0UL, trap.Pc);
    }

    // SUMMARY:
    // Checks that a jump past the end of memory traps on the next fetch.
    [Fact]
    public void JrPastEndOfMemory_TrapsOnTheNextFetch()
    {
        Machine machine = Load(R(Opcode.Jr, rd: 0, rs: 1, rt: 0));
        machine.SetRegister(1, (ulong)MemorySize);

        machine.Step();
        Assert.Equal((ulong)MemorySize, machine.Pc);

        VmTrapException trap = Assert.Throws<VmTrapException>(() => machine.Step());

        Assert.Equal(TrapType.OutOfBounds, trap.Type);
        Assert.Equal((ulong)MemorySize, trap.Pc);
    }

    // SUMMARY:
    // Checks a function called from two places.
    //   0x1000  addi r1, r0, 5
    //   0x1004  call double
    //   0x1008  addi r3, r1, 0
    //   0x100C  call double
    //   0x1010  halt
    //   0x1014  double: add r1, r1, r1
    //   0x1018  jr lr
    [Fact]
    public void Run_FunctionCalledTwice_ReturnsToEachCaller()
    {
        Machine machine = Run(
            I(Opcode.Addi, rd: 1, rs: 0, imm: 5),
            J(Opcode.Call, offset: 4),
            I(Opcode.Addi, rd: 3, rs: 1, imm: 0),
            J(Opcode.Call, offset: 2),
            Halt(),
            R(Opcode.Add, rd: 1, rs: 1, rt: 1),
            R(Opcode.Jr, rd: 0, rs: Lr, rt: 0));

        Assert.Equal(10UL, machine.GetRegister(3));
        Assert.Equal(20UL, machine.GetRegister(1));
        Assert.Equal(0x1010UL, machine.GetRegister(Lr));
        Assert.Equal(0x1010UL, machine.Pc);
    }

    // SUMMARY:
    // Checks calling through a register with callr.
    //   0x1000  addi r2, r0, 0x100C
    //   0x1004  callr r2
    //   0x1008  halt
    //   0x100C  addi r1, r0, 42
    //   0x1010  jr lr
    [Fact]
    public void Run_CallrThenReturn_Works()
    {
        Machine machine = Run(
            I(Opcode.Addi, rd: 2, rs: 0, imm: 0x100C),
            R(Opcode.Callr, rd: 0, rs: 2, rt: 0),
            Halt(),
            I(Opcode.Addi, rd: 1, rs: 0, imm: 42),
            R(Opcode.Jr, rd: 0, rs: Lr, rt: 0));

        Assert.Equal(42UL, machine.GetRegister(1));
        Assert.Equal(0x1008UL, machine.Pc);
    }

    // SUMMARY:
    // Checks nested calls, where the outer function saves lr on the stack.
    //   0x1000  call outer
    //   0x1004  halt
    //   0x1008  outer: addi sp, sp, -16
    //   0x100C  st64 lr, [sp+0]
    //   0x1010  call inner
    //   0x1014  ld64 lr, [sp+0]
    //   0x1018  addi sp, sp, 16
    //   0x101C  jr lr
    //   0x1020  inner: addi r1, r0, 42
    //   0x1024  jr lr
    [Fact]
    public void Run_NestedCalls_WithLrSavedOnStack_ReturnCorrectly()
    {
        Machine machine = Run(
            J(Opcode.Call, offset: 2),
            Halt(),
            I(Opcode.Addi, rd: Sp, rs: Sp, imm: -16),
            I(Opcode.St64, rd: Lr, rs: Sp, imm: 0),
            J(Opcode.Call, offset: 4),
            I(Opcode.Ld64, rd: Lr, rs: Sp, imm: 0),
            I(Opcode.Addi, rd: Sp, rs: Sp, imm: 16),
            R(Opcode.Jr, rd: 0, rs: Lr, rt: 0),
            I(Opcode.Addi, rd: 1, rs: 0, imm: 42),
            R(Opcode.Jr, rd: 0, rs: Lr, rt: 0));

        Assert.Equal(42UL, machine.GetRegister(1));
        Assert.Equal(0x1004UL, machine.Pc);
        Assert.Equal(0x1004UL, machine.GetRegister(Lr));
        Assert.Equal((ulong)MemorySize, machine.GetRegister(Sp));
        Assert.Equal(0x1004UL, machine.Memory.ReadUInt64((ulong)MemorySize - 16));
    }
}
