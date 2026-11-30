namespace Stack64.Assembler;

// SUMMARY:
// One operand of an instruction or directive. Each kind is its own subclass, so later passes
// use a switch on the type to handle them. Line and Column point at the operand, so range
// errors can point at the exact value.
public abstract class Operand
{
    public int Line { get; }
    public int Column { get; }

    protected Operand(int line, int column)
    {
        Line = line;
        Column = column;
    }
}

// SUMMARY:
// A register like r3, sp, or lr. Register is its number, 0-15.
public class RegisterOperand : Operand
{
    public int Register { get; }

    public RegisterOperand(int register, int line, int column) : base(line, column)
    {
        Register = register;
    }
}

// SUMMARY:
// A number or character like 5, -1, 0xFF, or 'A'. The range isn't checked here, since each
// instruction and directive has its own range. Values from 2^63 to 2^64 - 1 (like
// 0xFFFFFFFFFFFFFFFF) are stored as their 64-bit pattern, so they come out negative.
public class ImmediateOperand : Operand
{
    public long Value { get; }

    public ImmediateOperand(long value, int line, int column) : base(line, column)
    {
        Value = value;
    }
}

// SUMMARY:
// A use of a label, like loop in jmp loop. The label might not be defined yet (a forward
// reference), so the name is resolved later by the assembler passes.
public class LabelOperand : Operand
{
    public string Name { get; }

    public LabelOperand(string name, int line, int column) : base(line, column)
    {
        Name = name;
    }
}

// SUMMARY:
// 16 bits of a label's address, starting at bit Shift (0 for the low half, 16 for the high
// half). Never written by the user: lowering makes these for li rd, label, and pass 2 fills
// in the value once the label's address is known. Like %lo/%hi in real assemblers.
public class LabelPartOperand : Operand
{
    public string Name { get; }
    public int Shift { get; }

    public LabelPartOperand(string name, int shift, int line, int column) : base(line, column)
    {
        Name = name;
        Shift = shift;
    }
}

// SUMMARY:
// A memory operand like [sp+8]. Base is the register number and Offset is the signed byte
// offset (0 for [sp]).
public class MemoryOperand : Operand
{
    public int Base { get; }
    public long Offset { get; }

    public MemoryOperand(int baseRegister, long offset, int line, int column) : base(line, column)
    {
        Base = baseRegister;
        Offset = offset;
    }
}

// SUMMARY:
// A string like "hi\n", already decoded by the lexer. Only .ascii and .asciz use these.
public class StringOperand : Operand
{
    public string Value { get; }

    public StringOperand(string value, int line, int column) : base(line, column)
    {
        Value = value;
    }
}
