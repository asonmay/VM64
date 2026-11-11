using Stack64.Core.Isa;

namespace Stack64.Tests.Core;

public class OpcodeTests
{
    // First and last opcode of each group, checked against docs/isa.md §4.
    [Theory]
    [InlineData(Opcode.Halt, 0x00)]
    [InlineData(Opcode.Sys, 0x01)]
    [InlineData(Opcode.Add, 0x10)]
    [InlineData(Opcode.Remu, 0x1E)]
    [InlineData(Opcode.Addi, 0x20)]
    [InlineData(Opcode.Movk, 0x2F)]
    [InlineData(Opcode.Ld8, 0x30)]
    [InlineData(Opcode.St64, 0x3B)]
    [InlineData(Opcode.Beq, 0x40)]
    [InlineData(Opcode.Bgeu, 0x45)]
    [InlineData(Opcode.Jmp, 0x50)]
    [InlineData(Opcode.Callr, 0x53)]
    public void Opcode_HasSpecValue(Opcode op, byte expectedValue)
    {
        Assert.Equal(expectedValue, (byte)op);
    }

    [Fact]
    public void Opcodes_HaveNoDuplicateValues()
    {
        Opcode[] all = Enum.GetValues<Opcode>();

        Assert.Equal(all.Length, all.Distinct().Count());
    }

    [Theory]
    [InlineData(Opcode.Sys, OpcodeGroup.System)]
    [InlineData(Opcode.Add, OpcodeGroup.AluR)]
    [InlineData(Opcode.Addi, OpcodeGroup.AluI)]
    [InlineData(Opcode.Movz, OpcodeGroup.AluI)]
    [InlineData(Opcode.Ld8, OpcodeGroup.Memory)]
    [InlineData(Opcode.St64, OpcodeGroup.Memory)]
    [InlineData(Opcode.Beq, OpcodeGroup.Branch)]
    [InlineData(Opcode.Jmp, OpcodeGroup.Jump)]
    public void GetGroup_ReturnsCorrectGroup(Opcode op, OpcodeGroup expectedGroup)
    {
        Assert.Equal(expectedGroup, op.GetGroup());
    }

    // Every opcode's high hex digit must be one of the six defined groups.
    [Fact]
    public void GetGroup_IsDefinedForEveryOpcode()
    {
        foreach (Opcode op in Enum.GetValues<Opcode>())
        {
            Assert.True(Enum.IsDefined(op.GetGroup()), $"{op} has no defined group");
        }
    }

    // Each immediate ALU opcode is its register version + 0x10 (docs/isa.md §4).
    // Sub has no immediate version, so it isn't listed.
    [Theory]
    [InlineData(Opcode.Add, Opcode.Addi)]
    [InlineData(Opcode.And, Opcode.Andi)]
    [InlineData(Opcode.Or, Opcode.Ori)]
    [InlineData(Opcode.Xor, Opcode.Xori)]
    [InlineData(Opcode.Sll, Opcode.Slli)]
    [InlineData(Opcode.Srl, Opcode.Srli)]
    [InlineData(Opcode.Sra, Opcode.Srai)]
    [InlineData(Opcode.Slt, Opcode.Slti)]
    [InlineData(Opcode.Sltu, Opcode.Sltiu)]
    public void ImmediateOpcode_IsRegisterOpcodePlus0x10(Opcode registerOp, Opcode immediateOp)
    {
        Assert.Equal((byte)registerOp + 0x10, (byte)immediateOp);
    }
}
