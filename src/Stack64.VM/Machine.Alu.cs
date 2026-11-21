using Stack64.Core.Isa;
using Stack64.VM.Execution;
namespace Stack64.VM;

public partial class Machine
{
    // SUMMARY:
    // Runs an AluR group instruction (0x1_): math or logic on two registers, like add or sub.
    // Does rd = rs op rt, where the ALU operation is the low hex digit of the opcode.
    // A divide by zero throws a VmTrapException from the ALU.
    private void ExecuteAluR(DecodedInstruction instruction, ref ulong nextPc)
    {
        AluOp op = (AluOp)((byte)instruction.Opcode & 0xF);
        ulong a = GetRegister(instruction.Rs);
        ulong b = GetRegister(instruction.Rt);

        ulong result = Alu.Compute(op, a, b);
        SetRegister(instruction.Rd, result);
    }

    // SUMMARY:
    // Runs an AluI group instruction (0x2_): math or logic on a register and an immediate,
    // like addi, plus movz and movk.
    // Does rd = rs op imm, using the same ALU operations as the register forms. The
    // immediate was already sign-extended by the decoder, and the cast keeps its bits.
    // movz and movk are in this group but are not ALU operations, so they are handed to
    // their own methods first.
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
    // Runs movz: sets rd to the 16-bit immediate shifted into place, with every other bit 0.
    // For this instruction Rs is the shift field (0 to 3), not a register.
    // The shift is the field times 16, so the immediate lands in bits 0, 16, 32, or 48.
    private void ExecuteMovz(DecodedInstruction instruction)
    {
        int shift = instruction.Rs * 16;
        ulong value = (ulong)instruction.Imm << shift;

        SetRegister(instruction.Rd, value);
    }

    // SUMMARY:
    // Runs movk: replaces one 16-bit piece of rd with the immediate and keeps the other bits.
    // For this instruction Rs is the shift field (0 to 3), not a register.
    // It clears the 16 bits at the shift with a mask, then ORs the immediate in there.
    private void ExecuteMovk(DecodedInstruction instruction)
    {
        int shift = instruction.Rs * 16;
        ulong mask = 0xFFFFUL << shift;
        ulong value = (ulong)instruction.Imm << shift;

        ulong kept = GetRegister(instruction.Rd) & ~mask;
        SetRegister(instruction.Rd, kept | value);
    }
}
