using System;
using System.Buffers.Binary;

namespace Stack64.VM;

// SUMMARY:
// The machine's memory: a flat block of bytes, read and written in little-endian order
// (lowest byte at the lowest address), as docs/isa.md §8 requires.
// Addresses are ulong because they come from 64-bit registers. Reads return unsigned
// values; sign extension is the load instruction's job, not memory's.
// There are no trap checks yet (null page, bounds, alignment). Until those are added,
// a bad address throws one of C#'s own exceptions.
public class Memory
{
    private readonly byte[] Bytes;
    public int Size => Bytes.Length;

    // SUMMARY:
    // Creates memory of the given size in bytes, with every byte set to 0.
    public Memory(int size)
    {
        Bytes = new byte[size];
    }

    // SUMMARY:
    // Reads the byte at the address.
    public byte ReadUInt8(ulong address)
    {
        return Slice(address, 1)[0];
    }

    // SUMMARY:
    // Reads 2 bytes starting at the address as one little-endian value.
    public ushort ReadUInt16(ulong address)
    {
        return BinaryPrimitives.ReadUInt16LittleEndian(Slice(address, 2));
    }

    // SUMMARY:
    // Reads 4 bytes starting at the address as one little-endian value.
    public uint ReadUInt32(ulong address)
    {
        return BinaryPrimitives.ReadUInt32LittleEndian(Slice(address, 4));
    }

    // SUMMARY:
    // Reads 8 bytes starting at the address as one little-endian value.
    public ulong ReadUInt64(ulong address)
    {
        return BinaryPrimitives.ReadUInt64LittleEndian(Slice(address, 8));
    }

    // SUMMARY:
    // Writes one byte at the address.
    public void WriteUInt8(ulong address, byte value)
    {
        Slice(address, 1)[0] = value;
    }

    // SUMMARY:
    // Writes the value as 2 bytes starting at the address, lowest byte first.
    public void WriteUInt16(ulong address, ushort value)
    {
        BinaryPrimitives.WriteUInt16LittleEndian(Slice(address, 2), value);
    }

    // SUMMARY:
    // Writes the value as 4 bytes starting at the address, lowest byte first.
    public void WriteUInt32(ulong address, uint value)
    {
        BinaryPrimitives.WriteUInt32LittleEndian(Slice(address, 4), value);
    }

    // SUMMARY:
    // Writes the value as 8 bytes starting at the address, lowest byte first.
    public void WriteUInt64(ulong address, ulong value)
    {
        BinaryPrimitives.WriteUInt64LittleEndian(Slice(address, 8), value);
    }

    // SUMMARY:
    // Copies a block of bytes into memory starting at the address. Used to load a program.
    public void Load(ReadOnlySpan<byte> data, ulong address)
    {
        data.CopyTo(Slice(address, data.Length));
    }

    // SUMMARY:
    // Returns a view of length bytes of memory starting at the address, without copying.
    // Throws if the address doesn't fit in an int or the range runs past the end of memory.
    private Span<byte> Slice(ulong address, int length)
    {
        int start = checked((int)address);
        return Bytes.AsSpan(start, length);
    }
}
