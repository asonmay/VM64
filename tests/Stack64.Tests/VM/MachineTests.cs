using Stack64.Core;
using Stack64.VM;

namespace Stack64.Tests.VM;

// SUMMARY:
// Tests for Machine's startup state, registers, and program loading.
public class MachineTests
{
    private const int TestSize = 0x4000;

    // SUMMARY:
    // Checks the startup state.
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
    // Checks that the default memory size is 1 MiB.
    [Fact]
    public void NewMachine_UsesDefaultMemorySize()
    {
        Machine machine = new Machine();

        Assert.Equal(MachineConstants.DefaultMemorySize, machine.Memory.Size);
        Assert.Equal((ulong)MachineConstants.DefaultMemorySize, machine.GetRegister(MachineConstants.StackPointer));
    }

    // SUMMARY:
    // Checks that registers 1 to 15 read back what was written.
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
    // Checks that writes to r0 are ignored.
    [Fact]
    public void SetRegister_OnRegisterZero_IsIgnored()
    {
        Machine machine = new Machine(TestSize);

        machine.SetRegister(0, 5);
        machine.SetRegister(0, ulong.MaxValue);

        Assert.Equal(0UL, machine.GetRegister(0));
    }

    // SUMMARY:
    // Checks that a bad register number throws.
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
    // Checks that LoadProgram copies the program to 0x1000.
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
    // Checks that a program that exactly fits loads.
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
    // Checks that a program that doesn't fit throws ArgumentException.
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
    // Checks that a memory size that isn't a multiple of 4 KB is refused.
    [Theory]
    [InlineData(100)]
    [InlineData(4097)]
    [InlineData(0x4000 + 4)]
    public void NewMachine_RejectsSizeThatIsNotMultipleOf4KB(int memorySize)
    {
        Assert.Throws<ArgumentException>(() => new Machine(memorySize));
    }

    // SUMMARY:
    // Checks that a memory size no larger than the null page is refused.
    [Theory]
    [InlineData(0)]
    [InlineData(0x1000)]
    public void NewMachine_RejectsSizeNotLargerThanNullPage(int memorySize)
    {
        Assert.Throws<ArgumentException>(() => new Machine(memorySize));
    }
}
