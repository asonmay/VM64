namespace Stack64.Core.Isa;

// SUMMARY:
// Extension methods for Opcode, called like Opcode.Addi.GetGroup().
public static class OpcodeExtensions
{
    // SUMMARY:
    // Returns the opcode's group, which is its high hex digit.
    public static OpcodeGroup GetGroup(this Opcode op) => (OpcodeGroup)((byte)op >> 4);
}
