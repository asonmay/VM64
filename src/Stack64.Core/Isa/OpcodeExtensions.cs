namespace Stack64.Core.Isa;

// SUMMARY:
// Extra methods for Opcode. Because of the this parameter,
// they are called as if they were part of the enum: Opcode.Addi.GetGroup().
public static class OpcodeExtensions
{
    // SUMMARY:
    // Returns the group an opcode belongs to, which is its high hex digit (0x2E is in AluI).
    // A reserved opcode like 0x21 still gets a group, so use OpcodeTable.IsDefined
    // to check whether an opcode is a real instruction.
    public static OpcodeGroup GetGroup(this Opcode op) => (OpcodeGroup)((byte)op >> 4);
}
