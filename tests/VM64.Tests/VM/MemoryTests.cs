using VM64.Core.Isa;
using VM64.Runtime;
using VM64.Runtime.Devices;
using VM64.Runtime.Traps;

namespace VM64.Tests.VM;

// SUMMARY:
// Tests for Memory.
public class MemoryTests
{
    private const int TestSize = 0x4000;

    // SUMMARY:
    // Checks that new memory has the given size and is all zeros.
    [Fact]
    public void NewMemory_HasGivenSizeAndIsAllZeros()
    {
        Memory memory = new Memory(TestSize);

        Assert.Equal(TestSize, memory.Size);
        for (ulong address = 0x1000; address < TestSize; address += 8)
        {
            Assert.Equal(0UL, memory.ReadUInt64(address));
        }
    }

    // SUMMARY:
    // Checks that a written value reads back the same at every size.
    [Fact]
    public void Write_ThenRead_GivesBackSameValue()
    {
        Memory memory = new Memory(TestSize);

        memory.WriteUInt8(0x2000, 0xAB);
        memory.WriteUInt16(0x2010, 0xABCD);
        memory.WriteUInt32(0x2020, 0xDEADBEEF);
        memory.WriteUInt64(0x2030, 0x1122334455667788);
        memory.WriteUInt8(0x2040, byte.MaxValue);
        memory.WriteUInt16(0x2050, ushort.MaxValue);
        memory.WriteUInt32(0x2060, uint.MaxValue);
        memory.WriteUInt64(0x2070, ulong.MaxValue);

        Assert.Equal((byte)0xAB, memory.ReadUInt8(0x2000));
        Assert.Equal((ushort)0xABCD, memory.ReadUInt16(0x2010));
        Assert.Equal(0xDEADBEEFu, memory.ReadUInt32(0x2020));
        Assert.Equal(0x1122334455667788UL, memory.ReadUInt64(0x2030));
        Assert.Equal(byte.MaxValue, memory.ReadUInt8(0x2040));
        Assert.Equal(ushort.MaxValue, memory.ReadUInt16(0x2050));
        Assert.Equal(uint.MaxValue, memory.ReadUInt32(0x2060));
        Assert.Equal(ulong.MaxValue, memory.ReadUInt64(0x2070));
    }

    // SUMMARY:
    // Checks that values are stored lowest byte first.
    [Fact]
    public void WriteUInt64_StoresLowestByteFirst()
    {
        Memory memory = new Memory(TestSize);
        byte[] expected = { 0x88, 0x77, 0x66, 0x55, 0x44, 0x33, 0x22, 0x11 };

        memory.WriteUInt64(0x2000, 0x1122334455667788);

        for (int i = 0; i < expected.Length; i++)
        {
            Assert.Equal(expected[i], memory.ReadUInt8(0x2000 + (ulong)i));
        }
    }

    // SUMMARY:
    // Checks that a smaller read gets the low part of a larger value.
    [Fact]
    public void SmallerRead_GetsLowPartOfLargerValue()
    {
        Memory memory = new Memory(TestSize);

        memory.WriteUInt64(0x2000, 0x1122334455667788);

        Assert.Equal(0x55667788u, memory.ReadUInt32(0x2000));
        Assert.Equal((ushort)0x7788, memory.ReadUInt16(0x2000));
        Assert.Equal((byte)0x88, memory.ReadUInt8(0x2000));
    }

    // SUMMARY:
    // Checks that a 16-bit write leaves neighboring bytes alone.
    [Fact]
    public void WriteUInt16_DoesNotTouchNeighboringBytes()
    {
        Memory memory = new Memory(TestSize);
        memory.WriteUInt64(0x2000, ulong.MaxValue);

        memory.WriteUInt16(0x2002, 0x0000);

        Assert.Equal(0xFFFFFFFF0000FFFFUL, memory.ReadUInt64(0x2000));
    }

    // SUMMARY:
    // Checks that Load copies bytes in at the address.
    [Fact]
    public void Load_CopiesBytesStartingAtAddress()
    {
        Memory memory = new Memory(TestSize);
        byte[] program = { 0x05, 0x00, 0x10, 0x20 };

        memory.Load(program, 0x1008);

        Assert.Equal(0x20100005u, memory.ReadUInt32(0x1008));
        Assert.Equal(0u, memory.ReadUInt32(0x1004));
        Assert.Equal(0u, memory.ReadUInt32(0x100C));
    }

    // SUMMARY:
    // Checks that reads and writes in the null page trap.
    [Theory]
    [InlineData(0x0000UL)]
    [InlineData(0x0008UL)]
    [InlineData(0x0FF8UL)]
    public void ReadOrWrite_InNullPage_ThrowsNullAccess(ulong address)
    {
        Memory memory = new Memory(TestSize);

        VmTrapException readTrap = Assert.Throws<VmTrapException>(() => memory.ReadUInt64(address));
        VmTrapException writeTrap = Assert.Throws<VmTrapException>(() => memory.WriteUInt64(address, 1));

        Assert.Equal(TrapType.NullAccess, readTrap.Type);
        Assert.Equal(address, readTrap.Address);
        Assert.Null(readTrap.Pc);
        Assert.Equal(TrapType.NullAccess, writeTrap.Type);
        Assert.Equal(address, writeTrap.Address);
    }

    // SUMMARY:
    // Checks that the null page ends at 0x1000.
    [Fact]
    public void NullPage_EndsAt0x1000()
    {
        Memory memory = new Memory(TestSize);

        VmTrapException trap = Assert.Throws<VmTrapException>(() => memory.ReadUInt8(0x0FFF));
        memory.WriteUInt8(0x1000, 0x7F);

        Assert.Equal(TrapType.NullAccess, trap.Type);
        Assert.Equal((byte)0x7F, memory.ReadUInt8(0x1000));
    }

    // SUMMARY:
    // Checks that the last valid address works and one past it traps.
    [Fact]
    public void Bounds_LastValidAddressWorksAndOnePastThrows()
    {
        Memory memory = new Memory(TestSize);
        ulong lastValid = TestSize - 8;
        ulong startsInsideEndsOutside = TestSize - 4;

        memory.WriteUInt64(lastValid, ulong.MaxValue);
        VmTrapException trap = Assert.Throws<VmTrapException>(() => memory.ReadUInt64(startsInsideEndsOutside));

        Assert.Equal(ulong.MaxValue, memory.ReadUInt64(lastValid));
        Assert.Equal(TrapType.OutOfBounds, trap.Type);
        Assert.Equal(startsInsideEndsOutside, trap.Address);
    }

    // SUMMARY:
    // Checks that addresses past the end of memory trap, even huge ones.
    [Theory]
    [InlineData(0x4000UL)]
    [InlineData(0x100000000UL)]
    [InlineData(0xFFFFFFFFFFFFFFF8UL)]
    [InlineData(ulong.MaxValue)]
    public void ReadOrWrite_PastEndOfMemory_ThrowsOutOfBounds(ulong address)
    {
        Memory memory = new Memory(TestSize);

        VmTrapException readTrap = Assert.Throws<VmTrapException>(() => memory.ReadUInt8(address));
        VmTrapException wideReadTrap = Assert.Throws<VmTrapException>(() => memory.ReadUInt64(address));
        VmTrapException writeTrap = Assert.Throws<VmTrapException>(() => memory.WriteUInt32(address, 1));

        Assert.Equal(TrapType.OutOfBounds, readTrap.Type);
        Assert.Equal(address, readTrap.Address);
        Assert.Equal(TrapType.OutOfBounds, wideReadTrap.Type);
        Assert.Equal(TrapType.OutOfBounds, writeTrap.Type);
    }

    // SUMMARY:
    // Checks that alignment depends on the access size.
    [Fact]
    public void Alignment_DependsOnAccessSize()
    {
        Memory memory = new Memory(TestSize);

        VmTrapException readTrap = Assert.Throws<VmTrapException>(() => memory.ReadUInt64(0x1004));
        VmTrapException writeTrap = Assert.Throws<VmTrapException>(() => memory.WriteUInt64(0x1004, 1));
        memory.WriteUInt32(0x1004, 0xDEADBEEF);

        Assert.Equal(TrapType.MisalignedAccess, readTrap.Type);
        Assert.Equal(0x1004UL, readTrap.Address);
        Assert.Equal(TrapType.MisalignedAccess, writeTrap.Type);
        Assert.Equal(0xDEADBEEFu, memory.ReadUInt32(0x1004));
        Assert.Equal((ushort)0xBEEF, memory.ReadUInt16(0x1004));
        Assert.Equal((byte)0xEF, memory.ReadUInt8(0x1004));
    }

    // SUMMARY:
    // Checks that odd addresses are misaligned except for bytes.
    [Theory]
    [InlineData(0x1001UL)]
    [InlineData(0x1003UL)]
    [InlineData(0x1007UL)]
    public void OddAddress_IsMisalignedExceptForBytes(ulong address)
    {
        Memory memory = new Memory(TestSize);

        VmTrapException trap16 = Assert.Throws<VmTrapException>(() => memory.ReadUInt16(address));
        VmTrapException trap32 = Assert.Throws<VmTrapException>(() => memory.ReadUInt32(address));
        memory.WriteUInt8(address, 0x5A);

        Assert.Equal(TrapType.MisalignedAccess, trap16.Type);
        Assert.Equal(TrapType.MisalignedAccess, trap32.Type);
        Assert.Equal((byte)0x5A, memory.ReadUInt8(address));
    }

    // SUMMARY:
    // Checks that the null page check runs first, then bounds, then alignment.
    [Fact]
    public void Checks_RunInOrderNullThenBoundsThenAlignment()
    {
        Memory memory = new Memory(TestSize);

        VmTrapException nullAndMisaligned = Assert.Throws<VmTrapException>(() => memory.ReadUInt64(0x0003));
        VmTrapException outsideAndMisaligned = Assert.Throws<VmTrapException>(() => memory.ReadUInt64(TestSize + 3));

        Assert.Equal(TrapType.NullAccess, nullAndMisaligned.Type);
        Assert.Equal(TrapType.OutOfBounds, outsideAndMisaligned.Type);
    }

    // SUMMARY:
    // Checks that FetchInstruction returns the word at pc.
    [Fact]
    public void FetchInstruction_ReturnsWordAtPc()
    {
        Memory memory = new Memory(TestSize);
        memory.WriteUInt32(0x1000, 0x20100005);

        Assert.Equal(0x20100005u, memory.FetchInstruction(0x1000));
    }

    // SUMMARY:
    // Checks that a fetch traps with the right type.
    [Fact]
    public void FetchInstruction_ThrowsTheRightTrap()
    {
        Memory memory = new Memory(TestSize);

        VmTrapException nullTrap = Assert.Throws<VmTrapException>(() => memory.FetchInstruction(0x0));
        VmTrapException boundsTrap = Assert.Throws<VmTrapException>(() => memory.FetchInstruction(TestSize));
        VmTrapException alignTrap = Assert.Throws<VmTrapException>(() => memory.FetchInstruction(0x1002));

        Assert.Equal(TrapType.NullFetch, nullTrap.Type);
        Assert.Equal(0UL, nullTrap.Address);
        Assert.Null(nullTrap.Pc);
        Assert.Equal(TrapType.OutOfBounds, boundsTrap.Type);
        Assert.Equal(TrapType.MisalignedAccess, alignTrap.Type);
    }

    // SUMMARY:
    // Checks that Load may write into the null page and at odd addresses.
    [Fact]
    public void Load_MayWriteIntoNullPageAndAtOddAddresses()
    {
        Memory memory = new Memory(TestSize);
        byte[] straddlesNullPage = { 0x11, 0x22, 0x33, 0x44 };
        byte[] oddAddress = { 0xAA, 0xBB };

        memory.Load(straddlesNullPage, 0x0FFE);
        memory.Load(oddAddress, 0x2001);

        Assert.Equal((ushort)0x4433, memory.ReadUInt16(0x1000));
        Assert.Equal(0x00BBAA00u, memory.ReadUInt32(0x2000));
    }

    // SUMMARY:
    // Checks that Load throws when the data doesn't fit.
    [Fact]
    public void Load_ThrowsWhenDataDoesNotFit()
    {
        Memory memory = new Memory(TestSize);
        byte[] eightBytes = new byte[8];
        byte[] largerThanMemory = new byte[TestSize + 1];

        memory.Load(eightBytes, TestSize - 8);
        Assert.Throws<ArgumentException>(() => memory.Load(eightBytes, TestSize - 4));
        Assert.Throws<ArgumentException>(() => memory.Load(eightBytes, ulong.MaxValue));
        Assert.Throws<ArgumentException>(() => memory.Load(largerThanMemory, 0x1000));
    }

    // SUMMARY:
    // Checks that a device can't overlap RAM or another device, or be empty.
    [Theory]
    [InlineData(0x1000UL, 0x10UL)]
    [InlineData(TestSize - 8UL, 0x10UL)]
    [InlineData(0xF0000FF8UL, 0x10UL)]
    [InlineData(0xF0000000UL, 0x2000UL)]
    [InlineData(0xF0000800UL, 0x10UL)]
    [InlineData(0xF0002000UL, 0UL)]
    [InlineData(0xFFFFFFFFFFFFFFF8UL, 0x10UL)]
    public void AddDevice_BadRange_Throws(ulong baseAddress, ulong size)
    {
        Memory memory = new Memory(TestSize);
        memory.AddDevice(new FakeDevice(0xF0000000, 0x1000));

        Assert.Throws<ArgumentException>(() => memory.AddDevice(new FakeDevice(baseAddress, size)));
    }

    // SUMMARY:
    // Checks that devices right next to each other and to RAM's end are fine.
    [Fact]
    public void AddDevice_TouchingRanges_Works()
    {
        Memory memory = new Memory(TestSize);

        memory.AddDevice(new FakeDevice(TestSize, 0x1000));
        memory.AddDevice(new FakeDevice(TestSize + 0x1000UL, 0x1000));
        memory.WriteUInt8(TestSize, 5);

        Assert.Equal(5, memory.ReadUInt8(TestSize));
    }

    // SUMMARY:
    // A device that just stores bytes, for placing devices at any address.
    private class FakeDevice : IMemoryDevice
    {
        private readonly byte[] Bytes;

        public ulong BaseAddress { get; }
        public ulong Size => (ulong)Bytes.Length;

        public FakeDevice(ulong baseAddress, ulong size)
        {
            BaseAddress = baseAddress;
            Bytes = new byte[size];
        }

        // SUMMARY:
        // Returns the stored byte.
        public byte Read(ulong offset)
        {
            return Bytes[offset];
        }

        // SUMMARY:
        // Stores the byte.
        public void Write(ulong offset, byte value)
        {
            Bytes[offset] = value;
        }
    }
}
