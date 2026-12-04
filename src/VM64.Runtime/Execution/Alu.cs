using VM64.Core.Isa;
using VM64.Runtime.Traps;

namespace VM64.Runtime.Execution;

// SUMMARY:
// The ALU: all of the machine's math, with no state, so it's testable without a Machine.
public static class Alu
{
    // SUMMARY:
    // Returns a op b. Arithmetic wraps (including long.MinValue / -1), and shifts use the
    // low 6 bits of b. Traps with DivideByZero if a division has b = 0.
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
