using Stack64.Core.Isa;

namespace Stack64.Tests.Core;

public class OpcodeTableTests
{
    /// <summary>
    /// Checks that every opcode has exactly one row, which catches a forgotten row
    /// and a repeated row.
    /// </summary>
    [Fact]
    public void All_HasExactlyOneRowForEveryOpcode()
    {
        foreach (Opcode op in Enum.GetValues<Opcode>())
        {
            int rows = OpcodeTable.All.Count(info => info.Opcode == op);

            Assert.True(rows == 1, $"{op} has {rows} rows, expected 1");
        }
    }

    /// <summary>
    /// Checks that IsDefined agrees with the Opcode enum for all 256 possible bytes.
    /// </summary>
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