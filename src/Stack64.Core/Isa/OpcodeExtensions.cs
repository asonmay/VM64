namespace Stack64.Core.Isa;

public static class OpcodeExtensions
{
    public static OpcodeGroup GetGroup(this Opcode op) => (OpcodeGroup)((byte)op >> 4);
}
