using Stack64.Core;
using Stack64.VM;

namespace Stack64.Tests.VM;

// SUMMARY:
// Tests for Machine: the startup state, the register rules (r0 is always 0),
// program loading, and which memory sizes are accepted.
public class MachineTests
{
    private const int TestSize = 0x4000;

    // SUMMARY:
    // Checks the startup state from docs/isa.md §8: pc at 0x1000, the stack pointer (r15)
    // at the top of memory, every other register 0, and not halted.
    [Fact]
    public void NewMachine_HasStartupState()
    {
        Machine machine = new Machine(TestSize);

        Assert.Equal(0x1000UL, machine.Pc);
        Assert.Equal((ulong)TestSize, machine.GetRegister(MachineConstants.StackPointer));
        for (int r = 0; r < MachineConstants.StackPointer; r++)
        {
            Assert.Equal(0UL, machine.GetRegister(r));
        }
        Assert.Equal(TestSize, machine.Memory.Size);
        Assert.False(machine.IsHalted);
        Assert.Equal(0L, machine.ExitCode);
    }

    // SUMMARY:
    // Checks that a machine made with no arguments gets the default memory size (1 MiB),
    // with the stack pointer at the top of it.
    [Fact]
    public void NewMachine_UsesDefaultMemorySize()
    {
        Machine machine = new Machine();

        Assert.Equal(MachineConstants.DefaultMemorySize, machine.Memory.Size);
        Assert.Equal((ulong)MachineConstants.DefaultMemorySize, machine.GetRegister(MachineConstants.StackPointer));
    }

    // SUMMARY:
    // Checks that a value written to registers 1 to 15 reads back unchanged, and that
    // writing one register doesn't change another.
    [Fact]
    public void SetRegister_ThenGetRegister_GivesBackSameValue()
    {
        Machine machine = new Machine(TestSize);

        for (int r = 1; r < MachineConstants.RegisterCount; r++)
        {
            machine.SetRegister(r, 0x1111111111111111UL * (ulong)r);
        }

        for (int r = 1; r < MachineConstants.RegisterCount; r++)
        {
            Assert.Equal(0x1111111111111111UL * (ulong)r, machine.GetRegister(r));
        }
    }

    // SUMMARY:
    // Checks the r0 rule: a write to register 0 is ignored and it still reads as 0.
    [Fact]
    public void SetRegister_OnRegisterZero_IsIgnored()
    {
        Machine machine = new Machine(TestSize);

        machine.SetRegister(0, 5);
        machine.SetRegister(0, ulong.MaxValue);

        Assert.Equal(0UL, machine.GetRegister(0));
    }

    // SUMMARY:
    // Checks that a register number outside 0 to 15 throws for both reading and writing,
    // instead of being ignored.
    [Theory]
    [InlineData(-1)]
    [InlineData(16)]
    [InlineData(99)]
    public void GetOrSetRegister_WithBadRegisterNumber_Throws(int r)
    {
        Machine machine = new Machine(TestSize);

        Assert.Throws<IndexOutOfRangeException>(() => machine.GetRegister(r));
        Assert.Throws<IndexOutOfRangeException>(() => machine.SetRegister(r, 1));
    }

    // SUMMARY:
    // Checks that LoadProgram puts the program's bytes at 0x1000, in order, and doesn't
    // change pc or the registers.
    [Fact]
    public void LoadProgram_CopiesBytesToLoadAddress()
    {
        Machine machine = new Machine(TestSize);
        byte[] program = { 0x05, 0x00, 0x10, 0x20, 0x00, 0x00, 0x00, 0x00 };

        machine.LoadProgram(program);

        Assert.Equal(0x20100005u, machine.Memory.ReadUInt32(0x1000));
        Assert.Equal(0u, machine.Memory.ReadUInt32(0x1004));
        Assert.Equal(0x1000UL, machine.Pc);
        Assert.Equal((ulong)TestSize, machine.GetRegister(MachineConstants.StackPointer));
    }

    // SUMMARY:
    // Checks that a program which exactly fills the space from 0x1000 to the end of
    // memory loads, and its last byte lands on the last byte of memory.
    [Fact]
    public void LoadProgram_AcceptsProgramThatExactlyFits()
    {
        Machine machine = new Machine(TestSize);
        byte[] program = new byte[TestSize - 0x1000];
        program[program.Length - 1] = 0xAB;

        machine.LoadProgram(program);

        Assert.Equal((byte)0xAB, machine.Memory.ReadUInt8(TestSize - 1));
    }

    // SUMMARY:
    // Checks that a program too large for the space after 0x1000 throws ArgumentException
    // and not a trap: one byte too many, as large as all of memory, and larger than memory.
    [Theory]
    [InlineData(TestSize - 0x1000 + 1)]
    [InlineData(TestSize)]
    [InlineData(TestSize + 1)]
    public void LoadProgram_ThrowsWhenProgramDoesNotFit(int programLength)
    {
        Machine machine = new Machine(TestSize);
        byte[] program = new byte[programLength];

        Assert.Throws<ArgumentException>(() => machine.LoadProgram(program));
    }

    // SUMMARY:
    // Checks that a memory size which isn't a multiple of 4 KB (4096) is refused.
    [Theory]
    [InlineData(100)]
    [InlineData(4097)]
    [InlineData(0x4000 + 4)]
    public void NewMachine_RejectsSizeThatIsNotMultipleOf4KB(int memorySize)
    {
        Assert.Throws<ArgumentException>(() => new Machine(memorySize));
    }

    // SUMMARY:
    // Checks that a memory size no larger than the null page is refused, because it leaves
    // no room for a program after 0x1000.
    [Theory]
    [InlineData(0)]
    [InlineData(0x1000)]
    public void NewMachine_RejectsSizeNotLargerThanNullPage(int memorySize)
    {
        Assert.Throws<ArgumentException>(() => new Machine(memorySize));
    }
}
