using Stack64.Core.Isa;
using Stack64.VM;
using Stack64.VM.Traps;
using static Stack64.Tests.VM.TestPrograms;

namespace Stack64.Tests.VM;

// SUMMARY:
// Tests for running loads and stores through the machine.
public class MachineMemoryTests
{
    private const ulong Data = 0x2000;
    private const ulong AllOnes = 0xFFFFFFFFFFFFFFFFUL;
    private const ulong Pattern = 0x1122334455667788UL;

    // SUMMARY:
    // Checks that a stored value loads back the same at every size.
    [Theory]
    [InlineData(Opcode.St8, Opcode.Ld8U, 0xABUL)]
    [InlineData(Opcode.St16, Opcode.Ld16U, 0xABCDUL)]
    [InlineData(Opcode.St32, Opcode.Ld32U, 0xABCD1234UL)]
    [InlineData(Opcode.St64, Opcode.Ld64, 0xABCD1234DEADBEEFUL)]
    public void StoreThenLoad_GivesBackSameValue(Opcode store, Opcode load, ulong value)
    {
        Machine machine = Load(
            I(store, rd: 1, rs: 2, imm: 0),
            I(load, rd: 3, rs: 2, imm: 0));
        machine.SetRegister(1, value);
        machine.SetRegister(2, Data);

        machine.Step();
        machine.Step();

        Assert.Equal(value, machine.GetRegister(3));
        Assert.Equal(0x1008UL, machine.Pc);
    }

    // SUMMARY:
    // Checks that a stored 0xFF loads as -1 with ld8 and 255 with ld8u.
    [Fact]
    public void Run_StoreByteThenLoadSignedAndUnsigned()
    {
        Machine machine = Run(
            I(Opcode.Addi, rd: 1, rs: 0, imm: 0xFF),
            I(Opcode.Addi, rd: 2, rs: 0, imm: 0x2000),
            I(Opcode.St8, rd: 1, rs: 2, imm: 0),
            I(Opcode.Ld8, rd: 3, rs: 2, imm: 0),
            I(Opcode.Ld8U, rd: 4, rs: 2, imm: 0),
            Halt());

        Assert.Equal(AllOnes, machine.GetRegister(3));
        Assert.Equal(255UL, machine.GetRegister(4));
    }

    // SUMMARY:
    // Checks that signed loads sign-extend and unsigned loads zero-fill.
    [Theory]
    [InlineData(Opcode.Ld8, 0xFFUL, 0xFFFFFFFFFFFFFFFFUL)]
    [InlineData(Opcode.Ld8U, 0xFFUL, 0xFFUL)]
    [InlineData(Opcode.Ld8, 0x80UL, 0xFFFFFFFFFFFFFF80UL)]
    [InlineData(Opcode.Ld8U, 0x80UL, 0x80UL)]
    [InlineData(Opcode.Ld8, 0x7FUL, 0x7FUL)]
    [InlineData(Opcode.Ld16, 0xFFFFUL, 0xFFFFFFFFFFFFFFFFUL)]
    [InlineData(Opcode.Ld16U, 0xFFFFUL, 0xFFFFUL)]
    [InlineData(Opcode.Ld16, 0x8000UL, 0xFFFFFFFFFFFF8000UL)]
    [InlineData(Opcode.Ld16U, 0x8000UL, 0x8000UL)]
    [InlineData(Opcode.Ld16, 0x7FFFUL, 0x7FFFUL)]
    [InlineData(Opcode.Ld16, 0x1234UL, 0x1234UL)]
    [InlineData(Opcode.Ld16, 0x0080UL, 0x0080UL)]
    [InlineData(Opcode.Ld32, 0xFFFFFFFFUL, 0xFFFFFFFFFFFFFFFFUL)]
    [InlineData(Opcode.Ld32U, 0xFFFFFFFFUL, 0xFFFFFFFFUL)]
    [InlineData(Opcode.Ld32, 0x80000000UL, 0xFFFFFFFF80000000UL)]
    [InlineData(Opcode.Ld32U, 0x80000000UL, 0x80000000UL)]
    [InlineData(Opcode.Ld32, 0x7FFFFFFFUL, 0x7FFFFFFFUL)]
    [InlineData(Opcode.Ld32, 0x12345678UL, 0x12345678UL)]
    [InlineData(Opcode.Ld32, 0x00008000UL, 0x00008000UL)]
    [InlineData(Opcode.Ld64, 0x8000000000000000UL, 0x8000000000000000UL)]
    [InlineData(Opcode.Ld64, 0xFFFFFFFFFFFFFFFFUL, 0xFFFFFFFFFFFFFFFFUL)]
    public void Load_ExtendsValueToSixtyFourBits(Opcode load, ulong inMemory, ulong expected)
    {
        Machine machine = Load(I(load, rd: 1, rs: 2, imm: 0));
        machine.Memory.WriteUInt64(Data, inMemory);
        machine.SetRegister(1, 0x5555555555555555UL);
        machine.SetRegister(2, Data);

        machine.Step();

        Assert.Equal(expected, machine.GetRegister(1));
        Assert.Equal(0x1004UL, machine.Pc);
    }

    // SUMMARY:
    // Checks that each load reads only its own bytes.
    [Theory]
    [InlineData(Opcode.Ld8U, 0x88UL)]
    [InlineData(Opcode.Ld16U, 0x7788UL)]
    [InlineData(Opcode.Ld32U, 0x55667788UL)]
    [InlineData(Opcode.Ld64, 0x1122334455667788UL)]
    public void Load_ReadsOnlyItsOwnBytes(Opcode load, ulong expected)
    {
        Machine machine = Load(I(load, rd: 1, rs: 2, imm: 0));
        machine.Memory.WriteUInt64(Data, Pattern);
        machine.SetRegister(2, Data);

        machine.Step();

        Assert.Equal(expected, machine.GetRegister(1));
    }

    // SUMMARY:
    // Checks that each store writes only the low bytes of rd.
    [Theory]
    [InlineData(Opcode.St8, 0xFFFFFFFFFFFFFF88UL)]
    [InlineData(Opcode.St16, 0xFFFFFFFFFFFF7788UL)]
    [InlineData(Opcode.St32, 0xFFFFFFFF55667788UL)]
    [InlineData(Opcode.St64, 0x1122334455667788UL)]
    public void Store_WritesOnlyTheLowBytesOfRd(Opcode store, ulong expectedInMemory)
    {
        Machine machine = Load(I(store, rd: 1, rs: 2, imm: 0));
        machine.Memory.WriteUInt64(Data, AllOnes);
        machine.SetRegister(1, Pattern);
        machine.SetRegister(2, Data);

        machine.Step();

        Assert.Equal(expectedInMemory, machine.Memory.ReadUInt64(Data));
        Assert.Equal(0x1004UL, machine.Pc);
    }

    // SUMMARY:
    // Checks that a store changes no registers.
    [Fact]
    public void Store_ChangesNoRegisters()
    {
        Machine machine = Load(I(Opcode.St64, rd: 1, rs: 2, imm: 8));
        machine.SetRegister(1, Pattern);
        machine.SetRegister(2, Data);

        machine.Step();

        Assert.Equal(Pattern, machine.GetRegister(1));
        Assert.Equal(Data, machine.GetRegister(2));
        Assert.Equal(Pattern, machine.Memory.ReadUInt64(Data + 8));
        Assert.Equal(0UL, machine.Memory.ReadUInt64(Data));
    }

    // SUMMARY:
    // Checks that a positive offset is added to the base.
    [Fact]
    public void PositiveOffset_IsAddedToBase()
    {
        Machine machine = Load(
            I(Opcode.St64, rd: 1, rs: 2, imm: 16),
            I(Opcode.Ld64, rd: 3, rs: 2, imm: 16));
        machine.SetRegister(1, Pattern);
        machine.SetRegister(2, Data);

        machine.Step();
        machine.Step();

        Assert.Equal(Pattern, machine.Memory.ReadUInt64(Data + 16));
        Assert.Equal(Pattern, machine.GetRegister(3));
    }

    // SUMMARY:
    // Checks that a negative offset from sp works.
    [Fact]
    public void NegativeOffset_FromStackPointer_Works()
    {
        Machine machine = Load(
            I(Opcode.St64, rd: 1, rs: 15, imm: -8),
            I(Opcode.Ld64, rd: 2, rs: 15, imm: -8));
        machine.SetRegister(1, Pattern);

        machine.Step();
        machine.Step();

        Assert.Equal(Pattern, machine.Memory.ReadUInt64(MemorySize - 8));
        Assert.Equal(Pattern, machine.GetRegister(2));
        Assert.Equal((ulong)MemorySize, machine.GetRegister(15));
    }

    // SUMMARY:
    // Checks that a load into r0 is ignored.
    [Fact]
    public void LoadIntoR0_IsIgnored()
    {
        Machine machine = Load(I(Opcode.Ld64, rd: 0, rs: 2, imm: 0));
        machine.Memory.WriteUInt64(Data, Pattern);
        machine.SetRegister(2, Data);

        machine.Step();

        Assert.Equal(0UL, machine.GetRegister(0));
        Assert.Equal(0x1004UL, machine.Pc);
    }

    // SUMMARY:
    // Checks that a store from r0 writes 0.
    [Fact]
    public void StoreFromR0_WritesZero()
    {
        Machine machine = Load(I(Opcode.St64, rd: 0, rs: 2, imm: 0));
        machine.Memory.WriteUInt64(Data, AllOnes);
        machine.SetRegister(2, Data);

        machine.Step();

        Assert.Equal(0UL, machine.Memory.ReadUInt64(Data));
    }

    // SUMMARY:
    // Checks that a load from a null pointer traps.
    [Fact]
    public void LoadFromNullPointer_TrapsWithNullAccess()
    {
        Machine machine = Load(I(Opcode.Ld64, rd: 1, rs: 0, imm: 0));
        machine.SetRegister(1, 77);

        VmTrapException trap = Assert.Throws<VmTrapException>(() => machine.Step());

        Assert.Equal(TrapType.NullAccess, trap.Type);
        Assert.Equal(0x1000UL, trap.Pc);
        Assert.Equal(0UL, trap.Address);
        Assert.Equal(0x1000UL, machine.Pc);
        Assert.Equal(77UL, machine.GetRegister(1));
    }

    // SUMMARY:
    // Checks that a store into the null page traps.
    [Fact]
    public void StoreToNullPage_TrapsWithNullAccess()
    {
        Machine machine = Load(I(Opcode.St64, rd: 1, rs: 0, imm: 8));

        VmTrapException trap = Assert.Throws<VmTrapException>(() => machine.Step());

        Assert.Equal(TrapType.NullAccess, trap.Type);
        Assert.Equal(0x1000UL, trap.Pc);
        Assert.Equal(8UL, trap.Address);
    }

    // SUMMARY:
    // Checks that a misaligned load or store traps and writes nothing.
    [Theory]
    [InlineData(Opcode.Ld16, 1L)]
    [InlineData(Opcode.Ld16U, 1L)]
    [InlineData(Opcode.Ld32, 2L)]
    [InlineData(Opcode.Ld32U, 2L)]
    [InlineData(Opcode.Ld64, 4L)]
    [InlineData(Opcode.St16, 1L)]
    [InlineData(Opcode.St32, 2L)]
    [InlineData(Opcode.St64, 4L)]
    public void MisalignedAddress_Traps(Opcode opcode, long offset)
    {
        Machine machine = Load(I(opcode, rd: 1, rs: 2, imm: offset));
        machine.SetRegister(1, AllOnes);
        machine.SetRegister(2, Data);

        VmTrapException trap = Assert.Throws<VmTrapException>(() => machine.Step());

        Assert.Equal(TrapType.MisalignedAccess, trap.Type);
        Assert.Equal(0x1000UL, trap.Pc);
        Assert.Equal(Data + (ulong)offset, trap.Address);
        Assert.Equal(0x1000UL, machine.Pc);
        Assert.Equal(0UL, machine.Memory.ReadUInt64(Data));
    }

    // SUMMARY:
    // Checks that byte accesses work at odd addresses.
    [Fact]
    public void ByteAccess_AtOddAddress_IsAllowed()
    {
        Machine machine = Load(
            I(Opcode.St8, rd: 1, rs: 2, imm: 3),
            I(Opcode.Ld8U, rd: 3, rs: 2, imm: 3));
        machine.SetRegister(1, 0xAB);
        machine.SetRegister(2, Data);

        machine.Step();
        machine.Step();

        Assert.Equal(0xABUL, machine.GetRegister(3));
        Assert.Equal(0xAB000000UL, machine.Memory.ReadUInt64(Data));
    }

    // SUMMARY:
    // Checks that an access past the end of memory traps.
    [Theory]
    [InlineData(Opcode.Ld8)]
    [InlineData(Opcode.Ld64)]
    [InlineData(Opcode.St8)]
    [InlineData(Opcode.St64)]
    public void AddressPastEndOfMemory_Traps(Opcode opcode)
    {
        Machine machine = Load(I(opcode, rd: 1, rs: 15, imm: 0));

        VmTrapException trap = Assert.Throws<VmTrapException>(() => machine.Step());

        Assert.Equal(TrapType.OutOfBounds, trap.Type);
        Assert.Equal(0x1000UL, trap.Pc);
        Assert.Equal((ulong)MemorySize, trap.Address);
        Assert.Equal(0x1000UL, machine.Pc);
    }

    // SUMMARY:
    // Checks that an address that wraps below zero traps.
    [Fact]
    public void AddressThatWrapsBelowZero_TrapsWithOutOfBounds()
    {
        Machine machine = Load(I(Opcode.Ld64, rd: 1, rs: 0, imm: -8));

        VmTrapException trap = Assert.Throws<VmTrapException>(() => machine.Step());

        Assert.Equal(TrapType.OutOfBounds, trap.Type);
        Assert.Equal(0xFFFFFFFFFFFFFFF8UL, trap.Address);
    }

    // SUMMARY:
    // Checks that the last 8 bytes of memory can be used.
    [Fact]
    public void LastEightBytesOfMemory_CanBeUsed()
    {
        Machine machine = Load(
            I(Opcode.St64, rd: 1, rs: 2, imm: 0),
            I(Opcode.Ld64, rd: 3, rs: 2, imm: 0));
        machine.SetRegister(1, Pattern);
        machine.SetRegister(2, (ulong)MemorySize - 8);

        machine.Step();
        machine.Step();

        Assert.Equal(Pattern, machine.GetRegister(3));
    }

    // SUMMARY:
    // Checks that Run reports a bad load as Trapped.
    [Fact]
    public void Run_NullLoad_StopsWithTrap()
    {
        Machine machine = Load(
            I(Opcode.Addi, rd: 1, rs: 0, imm: 5),
            I(Opcode.Ld64, rd: 2, rs: 0, imm: 0),
            Halt());

        RunResult result = machine.Run(StepLimit);

        Assert.Equal(StopReason.Trapped, result.Reason);
        Assert.Equal(1L, result.Steps);
        Assert.NotNull(result.Trap);
        Assert.Equal(TrapType.NullAccess, result.Trap.Type);
        Assert.Equal(0x1004UL, result.Trap.Pc);
    }
}
