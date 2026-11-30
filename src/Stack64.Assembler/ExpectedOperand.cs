namespace Stack64.Assembler;

// SUMMARY:
// What kind of operand an instruction wants in one position. Target accepts a label or a
// number (an absolute address), which is what branches and jumps take. ImmediateOrLabel is
// the same check with a different error word, for li's value.
public enum ExpectedOperand
{
    Register,
    Immediate,
    Memory,
    Target,
    ImmediateOrLabel,
}
