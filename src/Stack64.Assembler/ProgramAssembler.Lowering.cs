namespace Stack64.Assembler;

public partial class ProgramAssembler
{
    // SUMMARY:
    // Rewrites pseudo-instructions (docs/assembly.md §9) into real instructions, between the
    // parser and pass 1, so the passes only ever see real instructions. Every other statement
    // is copied as-is. Generated instructions keep the pseudo's line and column, and reuse the
    // user's operands where they can, so errors still point at what the user wrote.
    // A pseudo with the wrong operands is reported and left out, like the parser does for
    // real instructions.
    private List<Statement> Lower(List<Statement> statements)
    {
        List<Statement> lowered = new List<Statement>();
        foreach(Statement statement in statements)
        {
            if(statement is InstructionStatement instruction && TryGetPseudoOperands(instruction.Mnemonic, out ExpectedOperand[] expected))
            {
                string? mismatch = OperandRules.Mismatch(instruction, expected);
                if(mismatch != null)
                {
                    Report(mismatch, instruction.Line, instruction.Column);
                }
                else
                {
                    LowerPseudo(instruction, lowered);
                }
            }
            else
            {
                lowered.Add(statement);
            }
        }
        return lowered;
    }

    // SUMMARY:
    // The operands each pseudo-instruction takes, or false if the mnemonic isn't a pseudo.
    private static bool TryGetPseudoOperands(string mnemonic, out ExpectedOperand[] expected)
    {
        ExpectedOperand register = ExpectedOperand.Register;
        switch(mnemonic)
        {
            case "nop":
            case "ret":
                expected = [];
                return true;
            case "mov":
            case "not":
            case "neg":
                expected = [register, register];
                return true;
            case "li":
                expected = [register, ExpectedOperand.ImmediateOrLabel];
                return true;
            case "subi":
                expected = [register, register, ExpectedOperand.Immediate];
                return true;
            case "bgt":
            case "ble":
            case "bgtu":
            case "bleu":
                expected = [register, register, ExpectedOperand.Target];
                return true;
            case "beqz":
            case "bnez":
                expected = [register, ExpectedOperand.Target];
                return true;
            default:
                expected = [];
                return false;
        }
    }

    // SUMMARY:
    // Adds the real instructions for one pseudo-instruction, whose operands are already checked.
    private void LowerPseudo(InstructionStatement pseudo, List<Statement> output)
    {
        List<Operand> operands = pseudo.Operands;
        Operand zero = new RegisterOperand(0, pseudo.Line, pseudo.Column);

        switch(pseudo.Mnemonic)
        {
            case "nop":
                Emit(output, pseudo, "addi", zero, zero, Number(0, pseudo));
                break;
            case "ret":
                Emit(output, pseudo, "jr", new RegisterOperand(14, pseudo.Line, pseudo.Column));
                break;
            case "mov":
                Emit(output, pseudo, "add", operands[0], operands[1], zero);
                break;
            case "not":
                Emit(output, pseudo, "xori", operands[0], operands[1], Number(-1, pseudo));
                break;
            case "neg":
                Emit(output, pseudo, "sub", operands[0], zero, operands[1]);
                break;
            case "subi":
                ImmediateOperand amount = (ImmediateOperand)operands[2];
                if(amount.Value < -short.MaxValue || amount.Value > -short.MinValue)
                {
                    Report($"{amount.Value} is out of range for subi ({-short.MaxValue} to {-short.MinValue})", amount.Line, amount.Column);
                    return;
                }
                Emit(output, pseudo, "addi", operands[0], operands[1], new ImmediateOperand(-amount.Value, amount.Line, amount.Column));
                break;
            case "bgt":
                Emit(output, pseudo, "blt", operands[1], operands[0], operands[2]);
                break;
            case "ble":
                Emit(output, pseudo, "bge", operands[1], operands[0], operands[2]);
                break;
            case "bgtu":
                Emit(output, pseudo, "bltu", operands[1], operands[0], operands[2]);
                break;
            case "bleu":
                Emit(output, pseudo, "bgeu", operands[1], operands[0], operands[2]);
                break;
            case "beqz":
                Emit(output, pseudo, "beq", operands[0], zero, operands[1]);
                break;
            case "bnez":
                Emit(output, pseudo, "bne", operands[0], zero, operands[1]);
                break;
            case "li":
                LowerLoadImmediate(pseudo, output);
                break;
        }
    }

    // SUMMARY:
    // Lowers li rd, value (docs/assembly.md §9, "li sizing").
    // - A label is always 2 instructions, movz (low 16 bits) + movk (high 16 bits), because
    //   pass 1 needs the size before the label's address is known. Addresses fit in 32 bits.
    // - A number that fits in 16 signed bits is one addi.
    // - Any other number is a movz for its lowest nonzero 16-bit chunk, then a movk for each
    //   nonzero chunk above it, so 1 to 4 instructions.
    private void LowerLoadImmediate(InstructionStatement li, List<Statement> output)
    {
        Operand rd = li.Operands[0];

        if(li.Operands[1] is LabelOperand label)
        {
            Emit(output, li, "movz", rd, new LabelPartOperand(label.Name, 0, label.Line, label.Column), Number(0, li));
            Emit(output, li, "movk", rd, new LabelPartOperand(label.Name, 16, label.Line, label.Column), Number(16, li));
            return;
        }

        ImmediateOperand value = (ImmediateOperand)li.Operands[1];
        if(value.Value >= short.MinValue && value.Value <= short.MaxValue)
        {
            Emit(output, li, "addi", rd, new RegisterOperand(0, li.Line, li.Column), value);
            return;
        }

        ulong bits = (ulong)value.Value;
        bool first = true;
        for(int shift = 0; shift < 64; shift += 16)
        {
            ulong chunk = (bits >> shift) & 0xFFFF;
            if(chunk == 0)
            {
                continue;
            }
            Emit(output, li, first ? "movz" : "movk", rd, Number((long)chunk, li), Number(shift, li));
            first = false;
        }
    }

    // SUMMARY:
    // Adds one generated instruction at the pseudo's line and column.
    private static void Emit(List<Statement> output, InstructionStatement pseudo, string mnemonic, params Operand[] operands)
    {
        output.Add(new InstructionStatement(mnemonic, new List<Operand>(operands), pseudo.Line, pseudo.Column));
    }

    // SUMMARY:
    // Makes a number operand at the pseudo's position, for values the user didn't write.
    private static ImmediateOperand Number(long value, InstructionStatement pseudo)
    {
        return new ImmediateOperand(value, pseudo.Line, pseudo.Column);
    }
}
