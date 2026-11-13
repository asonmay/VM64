using Stack64.Core.Isa;

namespace Stack64.Tests.Core;

public class OpcodeTableTests
{
    // Catches a forgotten row (an opcode with no row) and a repeated row
    // (two rows for the same opcode).
    [Fact]
    public void All_HasExactlyOneRowForEveryOpcode()
    {
        foreach (Opcode op in Enum.GetValues<Opcode>())
        {
            int rows = OpcodeTable.All.Count(info => info.Opcode == op);

            Assert.True(rows == 1, $"{op} has {rows} rows, expected 1");
        }
    }
    
    // IsDefined must agree with the enum for all 256 possible bytes.
    [Fact]
    public void IsDefined_MatchesEnumForEveryByte()
    {
        for (int value = 0; value <= 0xFF; value++)
        {
            bool inEnum = Enum.IsDefined((Opcode)value);

            Assert.Equal(inEnum, OpcodeTable.IsDefined((byte)value));
        }
    }
}