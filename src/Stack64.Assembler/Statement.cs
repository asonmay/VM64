namespace Stack64.Assembler;

// SUMMARY:
// One parsed statement: a label, an instruction, or a directive. The parser's output is a
// flat list of these. Line and Column point at the statement's first token, for errors.
public abstract class Statement
{
    public int Line { get; }
    public int Column { get; }

    protected Statement(int line, int column)
    {
        Line = line;
        Column = column;
    }
}

// SUMMARY:
// A label definition like loop:. Name keeps its case, because labels are case-sensitive.
public class LabelStatement : Statement
{
    public string Name { get; }

    public LabelStatement(string name, int line, int column) : base(line, column)
    {
        Name = name;
    }
}

// SUMMARY:
// An instruction like addi r1, r0, 5. Mnemonic is lowercase. It can be a real instruction
// or a pseudo-instruction (li, mov, ...); real ones have already had their operands checked.
public class InstructionStatement : Statement
{
    public string Mnemonic { get; }
    public List<Operand> Operands { get; }

    public InstructionStatement(string mnemonic, List<Operand> operands, int line, int column) : base(line, column)
    {
        Mnemonic = mnemonic;
        Operands = operands;
    }
}

// SUMMARY:
// A directive like .word 1, 2. Name is lowercase and includes the dot. The arguments aren't
// checked here; the directive pass checks them.
public class DirectiveStatement : Statement
{
    public string Name { get; }
    public List<Operand> Arguments { get; }

    public DirectiveStatement(string name, List<Operand> arguments, int line, int column) : base(line, column)
    {
        Name = name;
        Arguments = arguments;
    }
}
