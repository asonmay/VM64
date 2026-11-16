using System;
using System.Buffers.Binary;
using Stack64.Core.Isa;
using Stack64.Core;
using Stack64.VM.Traps;

namespace Stack64.VM;

// SUMMARY:
// The machine's memory: a flat block of bytes, read and written in little-endian order
// (lowest byte at the lowest address), as docs/isa.md §8 requires.
// Addresses are ulong because they come from 64-bit registers. Reads return unsigned
// values; sign extension is the load instruction's job, not memory's.
// Every read, write, and instruction fetch is checked first, and a bad address throws a
// VmTrapException: the null page (addresses below 0x1000) is off limits, the whole access
// must be inside memory, and the address must be a multiple of the access size.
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
        CheckAccess(address, 1, false);
        return Slice(address, 1)[0];
    }

    // SUMMARY:
    // Reads 2 bytes starting at the address as one little-endian value.
    public ushort ReadUInt16(ulong address)
    {
        CheckAccess(address, 2, false);
        return BinaryPrimitives.ReadUInt16LittleEndian(Slice(address, 2));
    }

    // SUMMARY:
    // Reads 4 bytes starting at the address as one little-endian value.
    public uint ReadUInt32(ulong address)
    {
        CheckAccess(address, 4, false);
        return BinaryPrimitives.ReadUInt32LittleEndian(Slice(address, 4));
    }

    // SUMMARY:
    // Reads 8 bytes starting at the address as one little-endian value.
    public ulong ReadUInt64(ulong address)
    {
        CheckAccess(address, 8, false);
        return BinaryPrimitives.ReadUInt64LittleEndian(Slice(address, 8));
    }

    // SUMMARY:
    // Writes one byte at the address.
    public void WriteUInt8(ulong address, byte value)
    {
        CheckAccess(address, 1, false);
        Slice(address, 1)[0] = value;
    }

    // SUMMARY:
    // Writes the value as 2 bytes starting at the address, lowest byte first.
    public void WriteUInt16(ulong address, ushort value)
    {
        CheckAccess(address, 2, false);
        BinaryPrimitives.WriteUInt16LittleEndian(Slice(address, 2), value);
    }

    // SUMMARY:
    // Writes the value as 4 bytes starting at the address, lowest byte first.
    public void WriteUInt32(ulong address, uint value)
    {
        CheckAccess(address, 4, false);
        BinaryPrimitives.WriteUInt32LittleEndian(Slice(address, 4), value);
    }

    // SUMMARY:
    // Writes the value as 8 bytes starting at the address, lowest byte first.
    public void WriteUInt64(ulong address, ulong value)
    {
        CheckAccess(address, 8, false);
        BinaryPrimitives.WriteUInt64LittleEndian(Slice(address, 8), value);
    }

    // SUMMARY:
    // Copies a block of bytes into memory starting at the address. Used to load a program.
    // Unlike the reads and writes, it may write into the null page and has no alignment rule,
    // because it is the VM loading a program and not the program running.
    // Throws an OutOfBounds trap if the block doesn't fit inside memory.
    public void Load(ReadOnlySpan<byte> data, ulong address)
    {
        if(data.Length > Size || address > (ulong)(Size - data.Length))
        {
            throw new VmTrapException(TrapType.OutOfBounds, null, address);
        }
        data.CopyTo(Slice(address, data.Length));
    }

    // SUMMARY:
    // Returns a view of length bytes of memory starting at the address, without copying.
    // It makes no trap checks of its own, so callers check the address first.
    private Span<byte> Slice(ulong address, int length)
    {
        int start = checked((int)address);
        return Bytes.AsSpan(start, length);
    }

    // SUMMARY:
    // Checks a memory access of size bytes at the address and throws the matching trap if it
    // is bad. The checks run in this order, most serious first: null page (NullFetch for an
    // instruction fetch, NullAccess otherwise), out of bounds, then misaligned.
    // The trap has no Pc, because Machine.Step adds it when it catches the trap.
    private void CheckAccess(ulong address, int size, bool isFetch)
    {
        if(address < MachineConstants.NullPageSize)
        {
            if(isFetch)
            {
                throw new VmTrapException(TrapType.NullFetch, null, address);
            }
            else
            {
                throw new VmTrapException(TrapType.NullAccess, null, address);
            }
        }
        if(address > (ulong)(Size - size))
        {
            throw new VmTrapException(TrapType.OutOfBounds, null, address);
        }
        if((address & (ulong)(size-1)) != 0)
        {
            throw new VmTrapException(TrapType.MisalignedAccess, null, address);
        }
    }

    // SUMMARY:
    // Reads the 32-bit instruction word at pc. It makes the same checks as ReadUInt32,
    // except that a pc in the null page throws NullFetch instead of NullAccess.
    public uint FetchInstruction(ulong pc)
    {
        CheckAccess(pc, MachineConstants.InstructionSize, true);
        return ReadUInt32(pc);
    }
}
