using VM64.Core.Isa;
using VM64.Runtime.Execution;
namespace VM64.Runtime;

public partial class Machine
{
    // SUMMARY:
    // Runs a register-register ALU instruction: rd = rs op rt.
    private void ExecuteAluR(DecodedInstruction instruction, ref ulong nextPc)
    {
        AluOp op = (AluOp)((byte)instruction.Opcode & 0xF);
        ulong a = GetRegister(instruction.Rs);
        ulong b = GetRegister(instruction.Rt);

        ulong result = Alu.Compute(op, a, b);
        SetRegister(instruction.Rd, result);
    }

    // SUMMARY:
    // Runs a register-immediate ALU instruction: rd = rs op imm.
    // movz and movk are in this group too, so they are handed to their own methods.
    private void ExecuteAluI(DecodedInstruction instruction, ref ulong nextPc)
    {
        if(instruction.Opcode == Opcode.Movz)
        {
            ExecuteMovz(instruction);
            return;
        }
        if(instruction.Opcode == Opcode.Movk)
        {
            ExecuteMovk(instruction);
            return;
        }

        AluOp op = (AluOp)((byte)instruction.Opcode & 0xF);
        ulong a = GetRegister(instruction.Rs);
        ulong b = (ulong)instruction.Imm;

        ulong result = Alu.Compute(op, a, b);
        SetRegister(instruction.Rd, result);
    }

    // SUMMARY:
    // Runs movz: sets rd to imm shifted into place, with every other bit 0.
    private void ExecuteMovz(DecodedInstruction instruction)
    {
        int shift = instruction.Rs * 16;
        ulong value = (ulong)instruction.Imm << shift;

        SetRegister(instruction.Rd, value);
    }

    // SUMMARY:
    // Runs movk: replaces one 16-bit piece of rd with imm and keeps the rest.
    private void ExecuteMovk(DecodedInstruction instruction)
    {
        int shift = instruction.Rs * 16;
        ulong mask = 0xFFFFUL << shift;
        ulong value = (ulong)instruction.Imm << shift;

        ulong kept = GetRegister(instruction.Rd) & ~mask;
        SetRegister(instruction.Rd, kept | value);
    }
}
