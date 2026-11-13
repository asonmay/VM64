namespace Stack64.Core.Isa;

/// <summary>
/// Extra methods for <see cref="Opcode"/>. Because of the <c>this</c> parameter,
/// they are called as if they were part of the enum: <c>Opcode.Addi.GetGroup()</c>.
/// </summary>
public static class OpcodeExtensions
{
    /// <summary>Returns the group an opcode belongs to.</summary>
    // The group is the high hex digit of the opcode, so shifting right by 4 bits
    // drops the low digit and leaves it: 0x2E >> 4 = 0x2 = AluI.
    // A reserved opcode (like 0x21) still gets a group here. Use OpcodeTable.IsDefined
    // to check whether an opcode is a real instruction.
    public static OpcodeGroup GetGroup(this Opcode op) => (OpcodeGroup)((byte)op >> 4);
}
