using System.Buffers.Binary;

namespace Stack64.Assembler;

public partial class ProgramAssembler
{
    private const long MaxDirectiveSize = 16 * 1024 * 1024;

    // SUMMARY:
    // Builds the bytes a directive emits at the given address (docs/assembly.md §10). This is
    // the one place that knows each directive, so its size (pass 1) and its bytes (pass 2)
    // can never disagree: SizeOf is just the length of this array.
    // In pass 1, labels may not be defined yet, so they count as 0 and nothing is reported.
    // Pass 2 calls it with report = true. A broken directive emits no bytes in either pass.
    private byte[] BuildDirective(DirectiveStatement directive, ulong address, bool report)
    {
        switch(directive.Name)
        {
            case ".byte":
                return BuildValues(directive, 1, -128, 255, false, report);
            case ".half":
                return BuildValues(directive, 2, short.MinValue, ushort.MaxValue, false, report);
            case ".word":
                return BuildValues(directive, 4, int.MinValue, uint.MaxValue, true, report);
            case ".quad":
                return BuildValues(directive, 8, long.MinValue, long.MaxValue, true, report);
            case ".ascii":
                return BuildString(directive, false, report);
            case ".asciz":
                return BuildString(directive, true, report);
            case ".zero":
                if(!TryCount(directive, 0, report, out long count))
                {
                    return [];
                }
                return new byte[count];
            case ".align":
                if(!TryCount(directive, 1, report, out long alignment))
                {
                    return [];
                }
                if((alignment & (alignment - 1)) != 0)
                {
                    ReportIf(report, $".align needs a power of 2 but got {alignment}", directive.Arguments[0]);
                    return [];
                }
                ulong padding = ((ulong)alignment - address % (ulong)alignment) % (ulong)alignment;
                return new byte[padding];
            default:
                ReportIf(report, $"unknown directive '{directive.Name}'", directive.Line, directive.Column);
                return [];
        }
    }

    // SUMMARY:
    // Builds .byte/.half/.word/.quad: each value becomes width bytes, little-endian. Values
    // must be numbers in min..max; .word and .quad also accept labels (their address).
    private byte[] BuildValues(DirectiveStatement directive, int width, long min, long max, bool allowLabels, bool report)
    {
        if(directive.Arguments.Count == 0)
        {
            ReportIf(report, $"{directive.Name} needs at least one value", directive.Line, directive.Column);
            return [];
        }

        byte[] bytes = new byte[directive.Arguments.Count * width];
        bool valid = true;
        for(int i = 0; i < directive.Arguments.Count; i++)
        {
            Operand argument = directive.Arguments[i];
            long value;
            if(argument is ImmediateOperand immediate)
            {
                value = immediate.Value;
                if(value < min || value > max)
                {
                    ReportIf(report, $"{value} is out of range for {directive.Name} ({min} to {max})", argument);
                    valid = false;
                }
            }
            else if(argument is LabelOperand label && allowLabels)
            {
                if(Symbols.TryGetValue(label.Name, out ulong labelAddress))
                {
                    value = (long)labelAddress;
                }
                else
                {
                    ReportIf(report, $"undefined label '{label.Name}'", argument);
                    value = 0;
                    valid = false;
                }
            }
            else
            {
                string allowed = allowLabels ? "numbers or labels" : "numbers";
                ReportIf(report, $"{directive.Name} takes {allowed}", argument);
                return [];
            }

            Span<byte> slot = bytes.AsSpan(i * width, width);
            switch(width)
            {
                case 1:
                    slot[0] = (byte)value;
                    break;
                case 2:
                    BinaryPrimitives.WriteUInt16LittleEndian(slot, (ushort)value);
                    break;
                case 4:
                    BinaryPrimitives.WriteUInt32LittleEndian(slot, (uint)value);
                    break;
                default:
                    BinaryPrimitives.WriteUInt64LittleEndian(slot, (ulong)value);
                    break;
            }
        }

        if(!valid)
        {
            Array.Clear(bytes);
        }
        return bytes;
    }

    // SUMMARY:
    // Builds .ascii and .asciz: the string's bytes, plus a 0 byte for .asciz. The lexer has
    // already made sure every character is ASCII.
    private byte[] BuildString(DirectiveStatement directive, bool addZero, bool report)
    {
        if(directive.Arguments.Count != 1 || directive.Arguments[0] is not StringOperand text)
        {
            ReportIf(report, $"{directive.Name} takes one string", directive.Line, directive.Column);
            return [];
        }

        byte[] bytes = new byte[text.Value.Length + (addZero ? 1 : 0)];
        for(int i = 0; i < text.Value.Length; i++)
        {
            bytes[i] = (byte)text.Value[i];
        }
        return bytes;
    }

    // SUMMARY:
    // Reads the single number argument of .zero or .align and checks it's at least min and
    // no more than MaxDirectiveSize (so a typo can't ask for gigabytes).
    private bool TryCount(DirectiveStatement directive, long min, bool report, out long count)
    {
        count = 0;
        if(directive.Arguments.Count != 1 || directive.Arguments[0] is not ImmediateOperand number)
        {
            ReportIf(report, $"{directive.Name} takes one number", directive.Line, directive.Column);
            return false;
        }
        if(number.Value < min || number.Value > MaxDirectiveSize)
        {
            ReportIf(report, $"{number.Value} is out of range for {directive.Name} ({min} to {MaxDirectiveSize})", number);
            return false;
        }
        count = number.Value;
        return true;
    }

    // SUMMARY:
    // Reports an error at an operand, but only in pass 2, so each error is reported once.
    private void ReportIf(bool report, string message, Operand operand)
    {
        ReportIf(report, message, operand.Line, operand.Column);
    }

    // SUMMARY:
    // Reports an error at a position, but only in pass 2, so each error is reported once.
    private void ReportIf(bool report, string message, int line, int column)
    {
        if(report)
        {
            Report(message, line, column);
        }
    }
}
