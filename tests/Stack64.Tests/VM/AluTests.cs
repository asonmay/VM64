using Stack64.Core.Isa;
using Stack64.VM.Execution;
using Stack64.VM.Traps;

namespace Stack64.Tests.VM;

// SUMMARY:
// Tests for Alu.Compute: wrapping arithmetic, shifts, signed and unsigned compares,
// division, and the divide-by-zero trap.
public class AluTests
{
    // SUMMARY:
    // Checks that Compute returns the expected result. The values are written as signed
    // longs so negative numbers are easy to read, then cast to the ulong bits the ALU takes
    // (so -1 means all 64 bits set, which is also ulong.MaxValue).
    [Theory]
    [InlineData(AluOp.Add, 2L, 3L, 5L)]
    [InlineData(AluOp.Add, -1L, 1L, 0L)]
    [InlineData(AluOp.Sub, 0L, 1L, -1L)]
    [InlineData(AluOp.Mul, -2L, 3L, -6L)]
    [InlineData(AluOp.And, 0b1100L, 0b1010L, 0b1000L)]
    [InlineData(AluOp.Or, 0b1100L, 0b1010L, 0b1110L)]
    [InlineData(AluOp.Xor, 0b1100L, 0b1010L, 0b0110L)]
    [InlineData(AluOp.Sll, 5L, 2L, 20L)]
    [InlineData(AluOp.Sll, 5L, 64L, 5L)]
    [InlineData(AluOp.Sra, -8L, 1L, -4L)]
    [InlineData(AluOp.Srl, -8L, 1L, long.MaxValue - 3)]
    [InlineData(AluOp.Slt, -1L, 1L, 1L)]
    [InlineData(AluOp.Sltu, -1L, 1L, 0L)]
    [InlineData(AluOp.Div, -7L, 2L, -3L)]
    [InlineData(AluOp.Rem, -7L, 2L, -1L)]
    [InlineData(AluOp.Divu, -1L, 2L, long.MaxValue)]
    [InlineData(AluOp.Remu, -1L, 2L, 1L)]
    [InlineData(AluOp.Div, long.MinValue, -1L, long.MinValue)]
    [InlineData(AluOp.Rem, long.MinValue, -1L, 0L)]
    public void Compute_ReturnsExpectedResult(AluOp op, long a, long b, long expected)
    {
        ulong result = Alu.Compute(op, (ulong)a, (ulong)b);

        Assert.Equal((ulong)expected, result);
    }

    // SUMMARY:
    // Checks that dividing by zero throws a DivideByZero trap with no pc and no address.
    [Theory]
    [InlineData(AluOp.Div)]
    [InlineData(AluOp.Divu)]
    [InlineData(AluOp.Rem)]
    [InlineData(AluOp.Remu)]
    public void Compute_DivideByZero_Traps(AluOp op)
    {
        VmTrapException trap = Assert.Throws<VmTrapException>(() => Alu.Compute(op, 5, 0));

        Assert.Equal(TrapType.DivideByZero, trap.Type);
        Assert.Null(trap.Pc);
        Assert.Null(trap.Address);
    }
}
