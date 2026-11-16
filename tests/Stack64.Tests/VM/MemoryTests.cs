using Stack64.Core.Isa;
using Stack64.VM;
using Stack64.VM.Traps;

namespace Stack64.Tests.VM;

// SUMMARY:
// Tests for Memory: values round-trip at every size, bytes are stored little-endian,
// writes stay inside their own bytes, Load copies a block in, and bad addresses throw
// the right trap (null page, out of bounds, misaligned).
public class MemoryTests
{
    private const int TestSize = 0x4000;

    // SUMMARY:
    // Checks that Size is the size given to the constructor and that new memory is all zeros.
    // It starts after the null page, because reading inside the null page traps.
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
    // Checks that a value written at each size reads back unchanged, including the
    // largest value each size can hold.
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
    // Checks the byte order: a 64-bit value is stored lowest byte first, so reading
    // the 8 bytes one at a time gives 88 77 66 55 44 33 22 11.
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
    // Checks that a smaller read at the same address gets the low part of a larger value,
    // which is what little-endian guarantees.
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
    // Checks that a 16-bit write changes only its own 2 bytes and leaves the bytes
    // on both sides alone.
    [Fact]
    public void WriteUInt16_DoesNotTouchNeighboringBytes()
    {
        Memory memory = new Memory(TestSize);
        memory.WriteUInt64(0x2000, ulong.MaxValue);

        memory.WriteUInt16(0x2002, 0x0000);

        Assert.Equal(0xFFFFFFFF0000FFFFUL, memory.ReadUInt64(0x2000));
    }

    // SUMMARY:
    // Checks that Load copies the bytes in order starting at the address and leaves
    // the bytes before and after the block alone.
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
    // Checks that reads and writes anywhere in the null page (0x0000 to 0x0FFF) throw
    // NullAccess with the address filled in and no Pc.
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
    // Checks both edges of the null page: the last byte inside it (0x0FFF) throws,
    // and the first byte after it (0x1000) works.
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
    // Checks the end of memory: an access that uses the last bytes exactly works, and one
    // whose last byte is past the end throws OutOfBounds even though it starts inside.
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
    // Checks that addresses at and far past the end of memory throw OutOfBounds, including
    // huge ones where a careless address + size check would wrap around and pass.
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
    // Checks alignment at address 0x1004: a 64-bit access throws MisalignedAccess because
    // 0x1004 isn't a multiple of 8, while 32-bit, 16-bit, and 8-bit accesses work there.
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
    // Checks that odd addresses throw MisalignedAccess for 16-bit and 32-bit accesses,
    // and that an 8-bit access is never misaligned.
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
    // Checks the order of the checks when an address breaks more than one rule:
    // null page wins over misaligned, and out of bounds wins over misaligned.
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
    // Checks that FetchInstruction returns the 32-bit word stored at the pc.
    [Fact]
    public void FetchInstruction_ReturnsWordAtPc()
    {
        Memory memory = new Memory(TestSize);
        memory.WriteUInt32(0x1000, 0x20100005);

        Assert.Equal(0x20100005u, memory.FetchInstruction(0x1000));
    }

    // SUMMARY:
    // Checks that a fetch from the null page throws NullFetch, not NullAccess, and that
    // a fetch still gets the other two traps: OutOfBounds and MisalignedAccess.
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
    // Checks that Load, unlike a normal write, is allowed to write into the null page
    // and at an odd address. The bytes are read back through a later, legal address.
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
    // Checks that Load throws OutOfBounds when the block doesn't fit: it runs past the end,
    // it starts past the end, or it is larger than all of memory. A block that ends exactly
    // at the end of memory is allowed.
    [Fact]
    public void Load_ThrowsOutOfBoundsWhenBlockDoesNotFit()
    {
        Memory memory = new Memory(TestSize);
        byte[] eightBytes = new byte[8];
        byte[] largerThanMemory = new byte[TestSize + 1];

        memory.Load(eightBytes, TestSize - 8);
        VmTrapException runsPastEnd = Assert.Throws<VmTrapException>(() => memory.Load(eightBytes, TestSize - 4));
        VmTrapException startsPastEnd = Assert.Throws<VmTrapException>(() => memory.Load(eightBytes, ulong.MaxValue));
        VmTrapException tooLarge = Assert.Throws<VmTrapException>(() => memory.Load(largerThanMemory, 0x1000));

        Assert.Equal(TrapType.OutOfBounds, runsPastEnd.Type);
        Assert.Equal(TrapType.OutOfBounds, startsPastEnd.Type);
        Assert.Equal(TrapType.OutOfBounds, tooLarge.Type);
    }
}
