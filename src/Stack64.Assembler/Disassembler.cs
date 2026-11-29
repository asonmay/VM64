using System;
using System.Buffers.Binary;
using System.Text;
using Stack64.Core;
using Stack64.Core.Isa;

namespace Stack64.Assembler;

// SUMMARY:
// Turns machine code back into assembly text, in the canonical style from docs/assembly.md.
public static class Disassembler
{
    // SUMMARY:
    // Formats one instruction word at the given address. Words that don't decode
    // (data or illegal instructions) come out as a .word directive, so this never fails.
    public static string Disassemble(uint word, ulong address)
    {
        if (!InstructionDecoder.TryDecode(word, out DecodedInstruction instruction)
            || !OpcodeTable.TryGet(instruction.Opcode, out OpcodeInfo? info))
        {
            return $".word {Hex(word)}";
        }

        string mnemonic = info.Mnemonic;

        switch (info.OperandShape)
        {
            case OperandShape.None:
                return mnemonic;
            case OperandShape.RdRsRt:
                return $"{mnemonic} {RegisterName(instruction.Rd)}, {RegisterName(instruction.Rs)}, {RegisterName(instruction.Rt)}";
            case OperandShape.RdRsImm:
                return $"{mnemonic} {RegisterName(instruction.Rd)}, {RegisterName(instruction.Rs)}, {instruction.Imm}";
            case OperandShape.RdImmShift:
                return $"{mnemonic} {RegisterName(instruction.Rd)}, {Hex((ulong)instruction.Imm)}, {instruction.Rs * 16}";
            case OperandShape.RdMem:
                return $"{mnemonic} {RegisterName(instruction.Rd)}, {MemoryOperand(instruction.Rs, instruction.Imm)}";
            case OperandShape.RsRtLabel:
                return $"{mnemonic} {RegisterName(instruction.Rs)}, {RegisterName(instruction.Rt)}, {Hex(Target(address, instruction.Imm))}";
            case OperandShape.Label:
                return $"{mnemonic} {Hex(Target(address, instruction.Imm))}";
            case OperandShape.Rs:
                return $"{mnemonic} {RegisterName(instruction.Rs)}";
            case OperandShape.Imm:
                return $"{mnemonic} {instruction.Imm}";
            default:
                throw new InvalidOperationException($"Operand shape {info.OperandShape} has no disassembly format.");
        }
    }

    // SUMMARY:
    // Formats a whole program as a listing, one line per word: address, raw hex, then the
    // instruction text. Words are read little-endian starting at baseAddress. If 1-3 bytes
    // are left at the end, they come out as a .byte directive on a final line.
    public static string DisassembleListing(ReadOnlySpan<byte> program, ulong baseAddress)
    {
        StringBuilder listing = new StringBuilder();
        int wholeWords = program.Length / MachineConstants.InstructionSize * MachineConstants.InstructionSize;

        for (int offset = 0; offset < wholeWords; offset += MachineConstants.InstructionSize)
        {
            ulong address = baseAddress + (ulong)offset;
            uint word = BinaryPrimitives.ReadUInt32LittleEndian(program.Slice(offset));
            AppendLine(listing, address, $"{word:X8}", Disassemble(word, address));
        }

        ReadOnlySpan<byte> leftover = program.Slice(wholeWords);
        if (leftover.Length > 0)
        {
            string[] values = new string[leftover.Length];
            string raw = "";
            for (int i = 0; i < leftover.Length; i++)
            {
                values[i] = Hex(leftover[i]);
                raw += $"{leftover[i]:X2}";
            }
            AppendLine(listing, baseAddress + (ulong)wholeWords, raw.PadRight(8), $".byte {string.Join(", ", values)}");
        }

        return listing.ToString();
    }

    // SUMMARY:
    // Adds one listing line: the address as 0x plus at least 4 hex digits, the raw bytes, then the text.
    private static void AppendLine(StringBuilder listing, ulong address, string raw, string text)
    {
        listing.Append($"0x{address:X4}  {raw}  {text}\n");
    }

    // SUMMARY:
    // The assembly name of a register: lr for r14, sp for r15, otherwise r0-r13.
    public static string RegisterName(int register)
    {
        return register switch
        {
            MachineConstants.LinkRegister => "lr",
            MachineConstants.StackPointer => "sp",
            _ => $"r{register}",
        };
    }

    // SUMMARY:
    // Formats a memory operand with its offset always shown, e.g. [sp+8], [r2-8], [r3+0].
    private static string MemoryOperand(int baseRegister, long offset)
    {
        string sign = offset < 0 ? "-" : "+";
        return $"[{RegisterName(baseRegister)}{sign}{Math.Abs(offset)}]";
    }

    // SUMMARY:
    // The absolute address a branch or jump goes to. Offsets count instructions from the
    // instruction's own address.
    private static ulong Target(ulong address, long offset)
    {
        return address + (ulong)(offset * MachineConstants.InstructionSize);
    }

    // SUMMARY:
    // Formats a value as 0x plus uppercase hex digits.
    private static string Hex(ulong value)
    {
        return $"0x{value:X}";
    }
}
