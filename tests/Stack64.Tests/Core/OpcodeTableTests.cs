using Stack64.Core.Isa;

namespace Stack64.Tests.Core;

// SUMMARY:
// Tests for OpcodeTable: the table and the Opcode enum must agree.
public class OpcodeTableTests
{
    // SUMMARY:
    // Checks that every opcode has exactly one row, which catches a forgotten row
    // and a repeated row.
    [Fact]
    public void All_HasExactlyOneRowForEveryOpcode()
    {
        foreach (Opcode op in Enum.GetValues<Opcode>())
        {
            int rows = OpcodeTable.All.Count(info => info.Opcode == op);

            Assert.True(rows == 1, $"{op} has {rows} rows, expected 1");
        }
    }

    // SUMMARY:
    // Checks that IsDefined agrees with the Opcode enum for all 256 possible bytes.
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