using System.Buffers.Binary;

using Stack64.Core;
using Stack64.Core.Isa;

namespace Stack64.Assembler;

public partial class ProgramAssembler
{
    // SUMMARY:
    // Walks the statements again, now that every label's address is known, and writes each
    // instruction and directive into Output. The address moves with the same SizeOf as pass 1,
    // and the final address is checked against pass 1's, since a mismatch is an assembler bug.
    private void Pass2(List<Statement> statements)
    {
        Output = new byte[ProgramSize];
        ulong addressCounter = MachineConstants.LoadAddress;
        foreach(Statement statement in statements)
        {
            if(statement is InstructionStatement instructionStatement)
            {
                if(addressCounter % MachineConstants.InstructionSize != 0)
                {
                    Report($"instruction at 0x{addressCounter:X} is not 4-byte aligned (add .align 4)", instructionStatement.Line, instructionStatement.Column);
                }
                else
                {
                    EncodeInstruction(instructionStatement, addressCounter);
                }
            }
            else if(statement is DirectiveStatement directiveStatement)
            {
                byte[] bytes = BuildDirective(directiveStatement, addressCounter, true);
                bytes.CopyTo(Output, (int)(addressCounter - MachineConstants.LoadAddress));
            }
            addressCounter += SizeOf(statement, addressCounter);
        }

        if(addressCounter - MachineConstants.LoadAddress != (ulong)ProgramSize)
        {
            throw new InvalidOperationException("Pass 1 and pass 2 disagree on the program size.");
        }
    }

    // SUMMARY:
    // Turns one instruction's operands into DecodedInstruction fields, range-checks them,
    // encodes it, and writes the 4 bytes little-endian at its address. If anything is wrong
    // (unknown mnemonic, value out of range, bad target), it's reported and the word stays 0.
    private void EncodeInstruction(InstructionStatement instructionStatement, ulong address)
    {
        if(!OpcodeTable.TryGetByMnemonic(instructionStatement.Mnemonic, out OpcodeInfo? opcodeInfo))
        {
            Report($"unknown mnemonic '{instructionStatement.Mnemonic}'", instructionStatement.Line, instructionStatement.Column);
            return;
        }

        List<Operand> operands = instructionStatement.Operands;
        string mnemonic = instructionStatement.Mnemonic;
        int rd = 0;
        int rs = 0;
        int rt = 0;
        long imm = 0;
        bool valid = true;

        switch(opcodeInfo.OperandShape)
        {
            case OperandShape.None:
                break;
            case OperandShape.RdRsRt:
                rd = RegisterOf(operands[0]);
                rs = RegisterOf(operands[1]);
                rt = RegisterOf(operands[2]);
                break;
            case OperandShape.RdRsImm:
                rd = RegisterOf(operands[0]);
                rs = RegisterOf(operands[1]);
                if(IsShiftImmediate(opcodeInfo.Opcode))
                {
                    valid = TryImmediate(operands[2], 0, 63, mnemonic, out imm);
                }
                else
                {
                    valid = TryImmediate(operands[2], short.MinValue, short.MaxValue, mnemonic, out imm);
                }
                break;
            case OperandShape.RdImmShift:
                rd = RegisterOf(operands[0]);
                bool immediateValid = TryImmediate(operands[1], 0, ushort.MaxValue, mnemonic, out imm);
                bool shiftValid = TryShift(operands[2], mnemonic, out rs);
                valid = immediateValid && shiftValid;
                break;
            case OperandShape.RdMem:
                rd = RegisterOf(operands[0]);
                MemoryOperand memory = (MemoryOperand)operands[1];
                rs = memory.Base;
                imm = memory.Offset;
                valid = CheckRange(imm, short.MinValue, short.MaxValue, "a memory offset", memory);
                break;
            case OperandShape.RsRtLabel:
                rs = RegisterOf(operands[0]);
                rt = RegisterOf(operands[1]);
                valid = TryOffset(operands[2], address, short.MinValue, short.MaxValue, mnemonic, out imm);
                break;
            case OperandShape.Label:
                valid = TryOffset(operands[0], address, -0x800000, 0x7FFFFF, mnemonic, out imm);
                break;
            case OperandShape.Rs:
                rs = RegisterOf(operands[0]);
                break;
            case OperandShape.Imm:
                valid = TryImmediate(operands[0], 0, ushort.MaxValue, mnemonic, out imm);
                break;
        }

        if(!valid)
        {
            return;
        }

        uint word = InstructionEncoder.Encode(new DecodedInstruction(opcodeInfo.Opcode, rd, rs, rt, imm));
        int index = (int)(address - MachineConstants.LoadAddress);
        BinaryPrimitives.WriteUInt32LittleEndian(Output.AsSpan(index), word);
    }

    // SUMMARY:
    // Works out a branch or jump offset to a label or an absolute address, in instructions
    // from the instruction's own address. Reports an undefined label, a target that isn't a
    // multiple of 4, or an offset outside min..max.
    private bool TryOffset(Operand target, ulong address, long min, long max, string mnemonic, out long offset)
    {
        offset = 0;
        ulong targetAddress;
        string targetName;

        if(target is LabelOperand label)
        {
            if(!Symbols.TryGetValue(label.Name, out targetAddress))
            {
                Report($"undefined label '{label.Name}'", target.Line, target.Column);
                return false;
            }
            targetName = $"'{label.Name}'";
        }
        else
        {
            targetAddress = (ulong)((ImmediateOperand)target).Value;
            targetName = $"0x{targetAddress:X}";
        }

        if(targetAddress % MachineConstants.InstructionSize != 0)
        {
            Report($"{mnemonic} target {targetName} is not a multiple of 4", target.Line, target.Column);
            return false;
        }

        long distance = (long)targetAddress - (long)address;
        offset = distance / MachineConstants.InstructionSize;
        if(offset < min || offset > max)
        {
            Report($"{mnemonic} target {targetName} is out of range", target.Line, target.Column);
            return false;
        }
        return true;
    }

    // SUMMARY:
    // Reads an immediate operand and checks it's within min..max. A LabelPartOperand (from
    // li rd, label) is filled in with 16 bits of the label's address instead.
    private bool TryImmediate(Operand operand, long min, long max, string mnemonic, out long value)
    {
        if(operand is LabelPartOperand part)
        {
            return TryLabelPart(part, out value);
        }
        value = ((ImmediateOperand)operand).Value;
        return CheckRange(value, min, max, mnemonic, operand);
    }

    // SUMMARY:
    // Looks up the label and returns the 16 bits of its address starting at part.Shift.
    // Reports an undefined label, or an address that doesn't fit in the 32 bits li loads.
    // Both halves of one li fail together, so only the low half (Shift 0) reports, to give
    // one error instead of two.
    private bool TryLabelPart(LabelPartOperand part, out long value)
    {
        value = 0;
        bool report = part.Shift == 0;
        if(!Symbols.TryGetValue(part.Name, out ulong labelAddress))
        {
            ReportIf(report, $"undefined label '{part.Name}'", part);
            return false;
        }
        if(labelAddress > uint.MaxValue)
        {
            ReportIf(report, $"label '{part.Name}' is above 4 GiB, so li can't load it", part);
            return false;
        }
        value = (long)((labelAddress >> part.Shift) & 0xFFFF);
        return true;
    }

    // SUMMARY:
    // Reads a movz/movk shift (0, 16, 32, or 48) and returns the 0-3 value that goes in rs.
    private bool TryShift(Operand operand, string mnemonic, out int shiftField)
    {
        long shift = ((ImmediateOperand)operand).Value;
        shiftField = 0;
        if(shift != 0 && shift != 16 && shift != 32 && shift != 48)
        {
            Report($"{mnemonic} shift must be 0, 16, 32, or 48 but got {shift}", operand.Line, operand.Column);
            return false;
        }
        shiftField = (int)(shift / 16);
        return true;
    }

    // SUMMARY:
    // Reports a value outside min..max, pointing at the operand, like
    // "70000 is out of range for addi (-32768 to 32767)".
    private bool CheckRange(long value, long min, long max, string what, Operand operand)
    {
        if(value < min || value > max)
        {
            Report($"{value} is out of range for {what} ({min} to {max})", operand.Line, operand.Column);
            return false;
        }
        return true;
    }

    // SUMMARY:
    // The register number of a register operand. The parser has already checked the kind.
    private static int RegisterOf(Operand operand)
    {
        return ((RegisterOperand)operand).Register;
    }

    // SUMMARY:
    // True for slli, srli, and srai, whose immediate is a 0-63 shift amount.
    private static bool IsShiftImmediate(Opcode opcode)
    {
        return opcode == Opcode.Slli || opcode == Opcode.Srli || opcode == Opcode.Srai;
    }

    // SUMMARY:
    // Adds an error at the given position.
    private void Report(string message, int line, int column)
    {
        Diagnostics.Add(new Diagnostic(message, line, column));
    }
}
