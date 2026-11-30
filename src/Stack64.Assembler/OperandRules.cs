using Stack64.Core.Isa;

namespace Stack64.Assembler;

// SUMMARY:
// Checks that an instruction's operands have the right count and kinds. The parser uses it
// for real instructions, and the pseudo-instruction step can use it for its own shapes.
public static class OperandRules
{
    // SUMMARY:
    // The operands each OperandShape expects, in order (see docs/assembly.md §8).
    public static ExpectedOperand[] For(OperandShape shape)
    {
        switch (shape)
        {
            case OperandShape.None:
                return [];
            case OperandShape.RdRsRt:
                return [ExpectedOperand.Register, ExpectedOperand.Register, ExpectedOperand.Register];
            case OperandShape.RdRsImm:
                return [ExpectedOperand.Register, ExpectedOperand.Register, ExpectedOperand.Immediate];
            case OperandShape.RdImmShift:
                return [ExpectedOperand.Register, ExpectedOperand.Immediate, ExpectedOperand.Immediate];
            case OperandShape.RdMem:
                return [ExpectedOperand.Register, ExpectedOperand.Memory];
            case OperandShape.RsRtLabel:
                return [ExpectedOperand.Register, ExpectedOperand.Register, ExpectedOperand.Target];
            case OperandShape.Label:
                return [ExpectedOperand.Target];
            case OperandShape.Rs:
                return [ExpectedOperand.Register];
            case OperandShape.Imm:
                return [ExpectedOperand.Immediate];
            default:
                throw new InvalidOperationException($"Operand shape {shape} has no operand rules.");
        }
    }

    // SUMMARY:
    // Returns an error message if the operands don't match, or null if they do. Example:
    // "addi expects register, register, immediate but got register, immediate".
    public static string? Mismatch(InstructionStatement instruction, ExpectedOperand[] expected)
    {
        bool matches = instruction.Operands.Count == expected.Length;
        for (int i = 0; matches && i < expected.Length; i++)
        {
            matches = Fits(instruction.Operands[i], expected[i]);
        }
        if (matches)
        {
            return null;
        }

        string wanted = expected.Length == 0 ? "no operands" : string.Join(", ", expected.Select(Describe));
        string got = instruction.Operands.Count == 0 ? "no operands" : string.Join(", ", instruction.Operands.Select(Describe));
        return $"{instruction.Mnemonic} expects {wanted} but got {got}";
    }

    // SUMMARY:
    // True if the operand is an allowed kind for this position.
    private static bool Fits(Operand operand, ExpectedOperand expected)
    {
        switch (expected)
        {
            case ExpectedOperand.Register:
                return operand is RegisterOperand;
            case ExpectedOperand.Immediate:
                return operand is ImmediateOperand;
            case ExpectedOperand.Memory:
                return operand is MemoryOperand;
            case ExpectedOperand.Target:
            case ExpectedOperand.ImmediateOrLabel:
                return operand is LabelOperand || operand is ImmediateOperand;
            default:
                return false;
        }
    }

    // SUMMARY:
    // The word used for an expected operand in error messages.
    private static string Describe(ExpectedOperand expected)
    {
        switch (expected)
        {
            case ExpectedOperand.Register:
                return "register";
            case ExpectedOperand.Immediate:
                return "immediate";
            case ExpectedOperand.Memory:
                return "memory operand";
            case ExpectedOperand.ImmediateOrLabel:
                return "immediate or label";
            default:
                return "label or address";
        }
    }

    // SUMMARY:
    // The word used for an operand the user wrote in error messages.
    private static string Describe(Operand operand)
    {
        switch (operand)
        {
            case RegisterOperand:
                return "register";
            case ImmediateOperand:
                return "immediate";
            case MemoryOperand:
                return "memory operand";
            case LabelOperand:
                return "label";
            default:
                return "string";
        }
    }
}
