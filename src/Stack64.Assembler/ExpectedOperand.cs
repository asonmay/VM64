namespace Stack64.Assembler;

// SUMMARY:
// What kind of operand an instruction wants in one position. Target accepts a label or a
// number (an absolute address), which is what branches and jumps take.
public enum ExpectedOperand
{
    Register,
    Immediate,
    Memory,
    Target,
}
