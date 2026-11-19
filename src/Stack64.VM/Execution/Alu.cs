using Stack64.Core.Isa;
using Stack64.VM.Traps;

namespace Stack64.VM.Execution;

// SUMMARY:
// The arithmetic logic unit: all of the machine's math in one place (see docs/isa.md §5).
// It reads no machine state and changes nothing, so it can be tested without a Machine.
// The register and immediate forms of an instruction (add and addi) both use it.
public static class Alu
{
    // SUMMARY:
    // Returns the result of doing op on a and b. The values are raw 64-bit register
    // contents, and the op decides whether they are read as signed or unsigned.
    //   Arithmetic wraps on overflow.
    //   Shifts use only the low 6 bits of b, so the amount is always 0 to 63.
    //   Slt and Sltu return 1 or 0.
    //   long.MinValue / -1 doesn't fit in 64 bits, so Div returns long.MinValue and Rem returns 0.
    // Throws VmTrapException (DivideByZero, with no Pc) if b is 0 for Div, Divu, Rem, or Remu.
    public static ulong Compute(AluOp op, ulong a, ulong b)
    {
        bool isDivision = op == AluOp.Div || op == AluOp.Divu || op == AluOp.Rem || op == AluOp.Remu;
        if(isDivision && b == 0)
        {
            throw new VmTrapException(TrapType.DivideByZero, null, null);
        }

        int shift = (int)(b & 63);

        switch(op)
        {
            case AluOp.Add:
                return a + b;
            case AluOp.Sub:
                return a - b;
            case AluOp.And:
                return a & b;
            case AluOp.Or:
                return a | b;
            case AluOp.Xor:
                return a ^ b;
            case AluOp.Sll:
                return a << shift;
            case AluOp.Srl:
                return a >> shift;
            case AluOp.Sra:
                return (ulong)((long)a >> shift);
            case AluOp.Slt:
                return (long)a < (long)b ? 1UL : 0UL;
            case AluOp.Sltu:
                return a < b ? 1UL : 0UL;
            case AluOp.Mul:
                return a * b;
            case AluOp.Div:
                if((long)a == long.MinValue && (long)b == -1)
                {
                    return a;
                }
                return (ulong)((long)a / (long)b);
            case AluOp.Divu:
                return a / b;
            case AluOp.Rem:
                if((long)a == long.MinValue && (long)b == -1)
                {
                    return 0;
                }
                return (ulong)((long)a % (long)b);
            case AluOp.Remu:
                return a % b;
            default:
                throw new InvalidOperationException("Unhandled ALU operation.");
        }
    }
}
