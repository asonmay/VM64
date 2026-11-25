using Stack64.Core.Isa;

namespace Stack64.Tests.Core;

// SUMMARY:
// Tests that OpcodeTable and the Opcode enum agree.
public class OpcodeTableTests
{
    // SUMMARY:
    // Checks that every opcode has exactly one row.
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
    // Checks that IsDefined matches the enum for all 256 bytes.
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