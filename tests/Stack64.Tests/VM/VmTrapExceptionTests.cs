using Stack64.Core.Isa;
using Stack64.VM.Traps;

namespace Stack64.Tests.VM;

// SUMMARY:
// Tests for VmTrapException: its message, its properties, and WithPc.
public class VmTrapExceptionTests
{
    // SUMMARY:
    // Checks that the message names the trap type and shows the known addresses in hex,
    // leaving out the ones that are null.
    [Theory]
    [InlineData(TrapType.MisalignedAccess, 0x1008UL, 0x2003UL, "MisalignedAccess at pc=0x1008, address=0x2003")]
    [InlineData(TrapType.DivideByZero, 0x1010UL, null, "DivideByZero at pc=0x1010")]
    [InlineData(TrapType.OutOfBounds, null, 0x100000UL, "OutOfBounds, address=0x100000")]
    [InlineData(TrapType.NullAccess, 0x1000UL, 0UL, "NullAccess at pc=0x1000, address=0x0")]
    [InlineData(TrapType.IllegalInstruction, null, null, "IllegalInstruction")]
    public void Message_ShowsTypeAndHexAddresses(TrapType type, ulong? pc, ulong? address, string expectedMessage)
    {
        VmTrapException trap = new VmTrapException(type, pc, address);

        Assert.Equal(expectedMessage, trap.Message);
    }

    // SUMMARY:
    // Checks that the constructor stores the three values it was given.
    [Fact]
    public void Constructor_StoresTypePcAndAddress()
    {
        VmTrapException trap = new VmTrapException(TrapType.MisalignedAccess, 0x1008, 0x2003);

        Assert.Equal(TrapType.MisalignedAccess, trap.Type);
        Assert.Equal(0x1008UL, trap.Pc);
        Assert.Equal(0x2003UL, trap.Address);
    }

    // SUMMARY:
    // Checks that WithPc fills in the Pc on a new trap, keeps the type and address,
    // and leaves the original trap unchanged.
    [Fact]
    public void WithPc_AddsPcAndKeepsTheRest()
    {
        VmTrapException original = new VmTrapException(TrapType.OutOfBounds, null, 0x100000);

        VmTrapException withPc = original.WithPc(0x1004);

        Assert.Equal(TrapType.OutOfBounds, withPc.Type);
        Assert.Equal(0x1004UL, withPc.Pc);
        Assert.Equal(0x100000UL, withPc.Address);
        Assert.Equal("OutOfBounds at pc=0x1004, address=0x100000", withPc.Message);
        Assert.Null(original.Pc);
    }
}
