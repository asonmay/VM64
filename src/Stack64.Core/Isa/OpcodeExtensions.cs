namespace Stack64.Core.Isa;

/// <summary>
/// Extra methods for <see cref="Opcode"/>. Because of the <c>this</c> parameter,
/// they are called as if they were part of the enum: <c>Opcode.Addi.GetGroup()</c>.
/// </summary>
public static class OpcodeExtensions
{
    /// <summary>
    /// Returns the group an opcode belongs to, which is its high hex digit (0x2E is in AluI).
    /// A reserved opcode like 0x21 still gets a group, so use <see cref="OpcodeTable.IsDefined"/>
    /// to check whether an opcode is a real instruction.
    /// </summary>
    public static OpcodeGroup GetGroup(this Opcode op) => (OpcodeGroup)((byte)op >> 4);
}
