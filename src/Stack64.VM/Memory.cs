using System;
using System.Buffers.Binary;
using Stack64.Core.Isa;
using Stack64.Core;
using Stack64.VM.Traps;

namespace Stack64.VM;

// SUMMARY:
// The machine's byte-addressed, little-endian memory. Every access is checked and traps
// on the null page, out of bounds, or a misaligned address.
public class Memory
{
    private readonly byte[] Bytes;
    public int Size => Bytes.Length;

    // SUMMARY:
    // Creates zeroed memory of the given size in bytes.
    public Memory(int size)
    {
        Bytes = new byte[size];
    }

    // SUMMARY:
    // Reads 1 byte at the address.
    public byte ReadUInt8(ulong address)
    {
        CheckAccess(address, 1, false);
        return Slice(address, 1)[0];
    }

    // SUMMARY:
    // Reads 2 bytes at the address.
    public ushort ReadUInt16(ulong address)
    {
        CheckAccess(address, 2, false);
        return BinaryPrimitives.ReadUInt16LittleEndian(Slice(address, 2));
    }

    // SUMMARY:
    // Reads 4 bytes at the address.
    public uint ReadUInt32(ulong address)
    {
        CheckAccess(address, 4, false);
        return BinaryPrimitives.ReadUInt32LittleEndian(Slice(address, 4));
    }

    // SUMMARY:
    // Reads 8 bytes at the address.
    public ulong ReadUInt64(ulong address)
    {
        CheckAccess(address, 8, false);
        return BinaryPrimitives.ReadUInt64LittleEndian(Slice(address, 8));
    }

    // SUMMARY:
    // Writes 1 byte at the address.
    public void WriteUInt8(ulong address, byte value)
    {
        CheckAccess(address, 1, false);
        Slice(address, 1)[0] = value;
    }

    // SUMMARY:
    // Writes 2 bytes at the address.
    public void WriteUInt16(ulong address, ushort value)
    {
        CheckAccess(address, 2, false);
        BinaryPrimitives.WriteUInt16LittleEndian(Slice(address, 2), value);
    }

    // SUMMARY:
    // Writes 4 bytes at the address.
    public void WriteUInt32(ulong address, uint value)
    {
        CheckAccess(address, 4, false);
        BinaryPrimitives.WriteUInt32LittleEndian(Slice(address, 4), value);
    }

    // SUMMARY:
    // Writes 8 bytes at the address.
    public void WriteUInt64(ulong address, ulong value)
    {
        CheckAccess(address, 8, false);
        BinaryPrimitives.WriteUInt64LittleEndian(Slice(address, 8), value);
    }

    // SUMMARY:
    // Copies bytes into memory for loading a program. Only the bounds are checked, since
    // the VM is writing, not a program. Throws ArgumentException if the data doesn't fit.
    public void Load(ReadOnlySpan<byte> data, ulong address)
    {
        if(data.Length > Size || address > (ulong)(Size - data.Length))
        {
            throw new ArgumentException("Data does not fit in memory at that address.");
        }
        data.CopyTo(Slice(address, data.Length));
    }

    // SUMMARY:
    // Returns a view of memory with no checks. Callers check the address first.
    private Span<byte> Slice(ulong address, int length)
    {
        int start = checked((int)address);
        return Bytes.AsSpan(start, length);
    }

    // SUMMARY:
    // Throws the matching trap if an access is bad, checking the null page, then bounds,
    // then alignment.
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
    // Reads the instruction word at pc. Like ReadUInt32, but the null page traps as NullFetch.
    public uint FetchInstruction(ulong pc)
    {
        CheckAccess(pc, MachineConstants.InstructionSize, true);
        return BinaryPrimitives.ReadUInt32LittleEndian(Slice(pc, MachineConstants.InstructionSize));
    }
}
