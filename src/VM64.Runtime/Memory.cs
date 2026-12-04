using System;
using System.Buffers.Binary;
using VM64.Core.Isa;
using VM64.Core;
using VM64.Runtime.Devices;
using VM64.Runtime.Traps;

namespace VM64.Runtime;

// SUMMARY:
// The machine's byte-addressed, little-endian memory: RAM from 0 to Size, plus any
// memory-mapped devices added above it. Every access is checked and traps on the null page,
// out of bounds, or a misaligned address. Accesses to a device's range go to that device.
public class Memory
{
    private readonly byte[] Bytes;
    private readonly List<IMemoryDevice> Devices = new();
    public int Size => Bytes.Length;

    public Memory(int size)
    {
        Bytes = new byte[size];
    }

    // SUMMARY:
    // Reads 1 byte at the address.
    public byte ReadUInt8(ulong address)
    {
        IMemoryDevice? device = CheckAccess(address, 1, false);
        if (device != null)
        {
            return (byte)ReadDevice(device, address, 1);
        }
        return Slice(address, 1)[0];
    }

    // SUMMARY:
    // Reads 2 bytes at the address.
    public ushort ReadUInt16(ulong address)
    {
        IMemoryDevice? device = CheckAccess(address, 2, false);
        if (device != null)
        {
            return (ushort)ReadDevice(device, address, 2);
        }
        return BinaryPrimitives.ReadUInt16LittleEndian(Slice(address, 2));
    }

    // SUMMARY:
    // Reads 4 bytes at the address.
    public uint ReadUInt32(ulong address)
    {
        IMemoryDevice? device = CheckAccess(address, 4, false);
        if (device != null)
        {
            return (uint)ReadDevice(device, address, 4);
        }
        return BinaryPrimitives.ReadUInt32LittleEndian(Slice(address, 4));
    }

    // SUMMARY:
    // Reads 8 bytes at the address.
    public ulong ReadUInt64(ulong address)
    {
        IMemoryDevice? device = CheckAccess(address, 8, false);
        if (device != null)
        {
            return ReadDevice(device, address, 8);
        }
        return BinaryPrimitives.ReadUInt64LittleEndian(Slice(address, 8));
    }

    // SUMMARY:
    // Writes 1 byte at the address.
    public void WriteUInt8(ulong address, byte value)
    {
        IMemoryDevice? device = CheckAccess(address, 1, false);
        if (device != null)
        {
            WriteDevice(device, address, 1, value);
            return;
        }
        Slice(address, 1)[0] = value;
    }

    // SUMMARY:
    // Writes 2 bytes at the address.
    public void WriteUInt16(ulong address, ushort value)
    {
        IMemoryDevice? device = CheckAccess(address, 2, false);
        if (device != null)
        {
            WriteDevice(device, address, 2, value);
            return;
        }
        BinaryPrimitives.WriteUInt16LittleEndian(Slice(address, 2), value);
    }

    // SUMMARY:
    // Writes 4 bytes at the address.
    public void WriteUInt32(ulong address, uint value)
    {
        IMemoryDevice? device = CheckAccess(address, 4, false);
        if (device != null)
        {
            WriteDevice(device, address, 4, value);
            return;
        }
        BinaryPrimitives.WriteUInt32LittleEndian(Slice(address, 4), value);
    }

    // SUMMARY:
    // Writes 8 bytes at the address.
    public void WriteUInt64(ulong address, ulong value)
    {
        IMemoryDevice? device = CheckAccess(address, 8, false);
        if (device != null)
        {
            WriteDevice(device, address, 8, value);
            return;
        }
        BinaryPrimitives.WriteUInt64LittleEndian(Slice(address, 8), value);
    }

    // SUMMARY:
    // Maps a device into the address space. Throws ArgumentException if its range overlaps
    // RAM or another device.
    public void AddDevice(IMemoryDevice device)
    {
        if (device.Size == 0 || device.BaseAddress < (ulong)Size || device.BaseAddress + device.Size < device.BaseAddress)
        {
            throw new ArgumentException("A device must be above RAM and can't wrap past the end of the address space.");
        }
        foreach (IMemoryDevice other in Devices)
        {
            if (device.BaseAddress < other.BaseAddress + other.Size && other.BaseAddress < device.BaseAddress + device.Size)
            {
                throw new ArgumentException("A device can't overlap another device.");
            }
        }
        Devices.Add(device);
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
    // then alignment. Returns the device that owns the address, or null for RAM.
    // Instruction fetches only look in RAM, so code can't run from a device.
    private IMemoryDevice? CheckAccess(ulong address, int size, bool isFetch)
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

        IMemoryDevice? device = null;
        if(address > (ulong)(Size - size))
        {
            if(!isFetch)
            {
                device = FindDevice(address, size);
            }
            if(device == null)
            {
                throw new VmTrapException(TrapType.OutOfBounds, null, address);
            }
        }
        if((address & (ulong)(size-1)) != 0)
        {
            throw new VmTrapException(TrapType.MisalignedAccess, null, address);
        }
        return device;
    }

    // SUMMARY:
    // Returns the device whose range holds all size bytes at address, or null if none does.
    private IMemoryDevice? FindDevice(ulong address, int size)
    {
        foreach (IMemoryDevice device in Devices)
        {
            if (address >= device.BaseAddress && device.Size >= (ulong)size && address - device.BaseAddress <= device.Size - (ulong)size)
            {
                return device;
            }
        }
        return null;
    }

    // SUMMARY:
    // Reads size bytes from a device, lowest address first, and joins them little-endian.
    private static ulong ReadDevice(IMemoryDevice device, ulong address, int size)
    {
        ulong offset = address - device.BaseAddress;
        ulong value = 0;
        for (int i = 0; i < size; i++)
        {
            value |= (ulong)device.Read(offset + (ulong)i) << (8 * i);
        }
        return value;
    }

    // SUMMARY:
    // Splits value into size bytes, little-endian, and writes them to a device.
    private static void WriteDevice(IMemoryDevice device, ulong address, int size, ulong value)
    {
        ulong offset = address - device.BaseAddress;
        for (int i = 0; i < size; i++)
        {
            device.Write(offset + (ulong)i, (byte)(value >> (8 * i)));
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
