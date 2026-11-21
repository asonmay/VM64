using Stack64.Core.Isa;
using Stack64.VM;
using Stack64.VM.Traps;
using static Stack64.Tests.VM.TestPrograms;

namespace Stack64.Tests.VM;

// SUMMARY:
// Tests for running load and store instructions (0x3_) through the machine: values
// round-trip at every size, signed loads sign-extend and unsigned loads zero-fill,
// stores write only their own bytes, offsets can be negative, r0 behaves, and a bad
// address traps with the right type, pc, and address.
// The address checks themselves are covered by MemoryTests. These check that the
// machine works out the right address and size and passes the trap along.
public class MachineMemoryTests
{
    private const ulong Data = 0x2000;
    private const ulong AllOnes = 0xFFFFFFFFFFFFFFFFUL;
    private const ulong Pattern = 0x1122334455667788UL;

    // SUMMARY:
    // Checks that storing a value and loading it back with the unsigned load of the same
    // size gives the same value, for all four sizes. The values use every byte of their
    // size, so a load or store that handles too few bytes is caught.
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
    // Checks the task's example as a whole program: store 0xFF as 8 bits, then ld8 reads
    // it as -1 (all ones) and ld8u reads it as 255.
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
    // Checks what each load puts in rd for a value already in memory. Signed loads copy
    // the top bit of their size into the upper bits, and unsigned loads fill them with 0.
    // The rows cover all ones, only the top bit set, the largest positive value, and values
    // whose low byte alone would give a different answer (to catch sign-extending from
    // the wrong size).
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
    // Checks that each load reads only its own number of bytes. Memory holds a 64-bit
    // pattern, stored little-endian, so a smaller load sees only the low bytes.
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
    // Checks that each store writes only the low bytes of rd. Memory starts as all ones,
    // so any byte the store should not touch is still 0xFF afterward.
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
    // Checks that a store changes no register: rd is the value to store, not a destination,
    // and the base register keeps its address.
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
    // Checks that a positive offset is added to the base register for both loads and stores.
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
    // Checks a negative offset: st64 r1, [sp-8] writes just below the top of memory, the
    // matching load reads it back, and sp itself doesn't move.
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
    // Checks that a load into r0 is ignored: the instruction runs and pc moves, but r0
    // stays 0.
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
    // Checks that a store from r0 writes 0, replacing what was in memory.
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
    // Checks that ld64 from [r0+0], a null pointer read, throws a NullAccess trap with
    // the pc of the load and address 0, leaves pc on it, and does not change rd.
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
    // Checks that a store into the null page also throws NullAccess, with the address
    // it tried to write.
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
    // Checks that a load or store at an address that isn't a multiple of its size throws
    // a MisalignedAccess trap carrying that address, and that a failed store writes nothing.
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
    // Checks that 8-bit loads and stores work at an odd address, because a 1-byte access
    // is never misaligned.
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
    // Checks that a load or store at the first address past the end of memory throws an
    // OutOfBounds trap carrying that address.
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
    // Checks that an address which wraps below zero ([r0-8] is a huge unsigned number)
    // throws OutOfBounds instead of crashing the VM.
    [Fact]
    public void AddressThatWrapsBelowZero_TrapsWithOutOfBounds()
    {
        Machine machine = Load(I(Opcode.Ld64, rd: 1, rs: 0, imm: -8));

        VmTrapException trap = Assert.Throws<VmTrapException>(() => machine.Step());

        Assert.Equal(TrapType.OutOfBounds, trap.Type);
        Assert.Equal(0xFFFFFFFFFFFFFFF8UL, trap.Address);
    }

    // SUMMARY:
    // Checks that the last 8 bytes of memory can be stored to and loaded from, so the
    // bounds check isn't off by one.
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
    // Checks that Run reports a bad load as a Trapped result, counting only the
    // instructions that finished before it.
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
