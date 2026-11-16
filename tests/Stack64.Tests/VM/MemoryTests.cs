using Stack64.VM;

namespace Stack64.Tests.VM;

// SUMMARY:
// Tests for Memory: values round-trip at every size, bytes are stored little-endian,
// writes stay inside their own bytes, and Load copies a block in.
public class MemoryTests
{
    private const int TestSize = 0x4000;

    // SUMMARY:
    // Checks that Size is the size given to the constructor and that new memory is all zeros.
    [Fact]
    public void NewMemory_HasGivenSizeAndIsAllZeros()
    {
        Memory memory = new Memory(TestSize);

        Assert.Equal(TestSize, memory.Size);
        for (ulong address = 0; address < TestSize; address += 8)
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

        memory.Load(program, 0x1000);

        Assert.Equal(0x20100005u, memory.ReadUInt32(0x1000));
        Assert.Equal((byte)0, memory.ReadUInt8(0x0FFF));
        Assert.Equal((byte)0, memory.ReadUInt8(0x1004));
    }
}
