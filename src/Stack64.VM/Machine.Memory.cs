using System.Security.Cryptography;

using Stack64.Core.Isa;

namespace Stack64.VM;

public partial class Machine
{
    // SUMMARY:
    // Runs a Memory group instruction (0x3_): a load (ld8 to ld64) or a store (st8 to st64).
    // The address is rs + imm. The add wraps, so a negative offset like [sp-8] works.
    //   Loads:  read 1, 2, 4, or 8 bytes into rd. The plain forms (ld8, ld16, ld32)
    //           sign-extend the value to 64 bits, and the U forms fill the upper bits with 0.
    //   Stores: write the low 1, 2, 4, or 8 bytes of rd to memory. Here rd is the value
    //           to store, not a destination, and no register changes.
    // Throws VmTrapException (with no Pc) from Memory if the address is in the null page,
    // outside memory, or not a multiple of the size.
    private void ExecuteMemory(DecodedInstruction instruction, ref ulong nextPc)
    {
        ulong address = GetRegister(instruction.Rs) + (ulong)instruction.Imm;
        switch(instruction.Opcode)
        {
            case Opcode.Ld8U:
                SetRegister(instruction.Rd, Memory.ReadUInt8(address));
                break;
            case Opcode.Ld16U:
                SetRegister(instruction.Rd, Memory.ReadUInt16(address));
                break;
            case Opcode.Ld32U:
                SetRegister(instruction.Rd, Memory.ReadUInt32(address));
                break;
            case Opcode.Ld64:
                SetRegister(instruction.Rd, Memory.ReadUInt64(address));
                break;
            case Opcode.Ld8:
                SetRegister(instruction.Rd, (ulong)(long)(sbyte)Memory.ReadUInt8(address));
                break;
            case Opcode.Ld16:
                SetRegister(instruction.Rd, (ulong)(long)(short)Memory.ReadUInt16(address));
                break;
            case Opcode.Ld32:
                SetRegister(instruction.Rd, (ulong)(long)(int)Memory.ReadUInt32(address));
                break;
            case Opcode.St8:
                Memory.WriteUInt8(address, (byte)GetRegister(instruction.Rd));
                break;
            case Opcode.St16:
                Memory.WriteUInt16(address, (ushort)GetRegister(instruction.Rd));
                break;
            case Opcode.St32:
                Memory.WriteUInt32(address, (uint)GetRegister(instruction.Rd));
                break;
            case Opcode.St64:
                Memory.WriteUInt64(address, GetRegister(instruction.Rd));
                break;
            default:
                throw new InvalidOperationException("Unhandled memory opcode.");
        }
    }
}
