using Stack64.Core.Isa;

namespace Stack64.VM;

public partial class Machine
{
    // SUMMARY:
    // Runs a load or store at address rs + imm. Loads put the value in rd (sign-extended
    // unless it's a U form), and stores write rd to memory. Memory traps on a bad address.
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
