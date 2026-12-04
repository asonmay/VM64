namespace VM64.Runtime.Devices;

// SUMMARY:
// A memory-mapped device: it owns Size addresses starting at BaseAddress, and Memory sends
// every load and store in that range here one byte at a time, with offset counted from
// BaseAddress. Memory has already checked bounds and alignment.
public interface IMemoryDevice
{
    ulong BaseAddress { get; }
    ulong Size { get; }

    // SUMMARY:
    // Returns the byte at offset.
    byte Read(ulong offset);

    // SUMMARY:
    // Stores value at offset. A device may ignore writes to read-only parts.
    void Write(ulong offset, byte value);
}
