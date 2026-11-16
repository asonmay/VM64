using System.Diagnostics.CodeAnalysis;

namespace Stack64.Core.Isa;

/// <summary>
/// The single list of facts about every Stack64 v0.1 instruction (see docs/isa.md §4).
/// The assembler, the disassembler, and the VM's illegal-opcode check all read from here.
/// To add an instruction: add it to <see cref="Opcode"/>, then add one row to <see cref="All"/>.
/// </summary>
public static class OpcodeTable
{
    /// <summary>Every instruction, in spec order.</summary>
    public static IReadOnlyList<OpcodeInfo> All { get; } = Array.AsReadOnly(new OpcodeInfo[]
    {
        // 0x0_ System
        new OpcodeInfo(Opcode.Halt, "halt", OperandShape.None, InstructionFormat.None),
        new OpcodeInfo(Opcode.Sys,  "sys",  OperandShape.Imm,  InstructionFormat.I),

        // 0x1_ ALU, register-register
        new OpcodeInfo(Opcode.Add,  "add",  OperandShape.RdRsRt, InstructionFormat.R),
        new OpcodeInfo(Opcode.Sub,  "sub",  OperandShape.RdRsRt, InstructionFormat.R),
        new OpcodeInfo(Opcode.And,  "and",  OperandShape.RdRsRt, InstructionFormat.R),
        new OpcodeInfo(Opcode.Or,   "or",   OperandShape.RdRsRt, InstructionFormat.R),
        new OpcodeInfo(Opcode.Xor,  "xor",  OperandShape.RdRsRt, InstructionFormat.R),
        new OpcodeInfo(Opcode.Sll,  "sll",  OperandShape.RdRsRt, InstructionFormat.R),
        new OpcodeInfo(Opcode.Srl,  "srl",  OperandShape.RdRsRt, InstructionFormat.R),
        new OpcodeInfo(Opcode.Sra,  "sra",  OperandShape.RdRsRt, InstructionFormat.R),
        new OpcodeInfo(Opcode.Slt,  "slt",  OperandShape.RdRsRt, InstructionFormat.R),
        new OpcodeInfo(Opcode.Sltu, "sltu", OperandShape.RdRsRt, InstructionFormat.R),
        new OpcodeInfo(Opcode.Mul,  "mul",  OperandShape.RdRsRt, InstructionFormat.R),
        new OpcodeInfo(Opcode.Div,  "div",  OperandShape.RdRsRt, InstructionFormat.R),
        new OpcodeInfo(Opcode.Divu, "divu", OperandShape.RdRsRt, InstructionFormat.R),
        new OpcodeInfo(Opcode.Rem,  "rem",  OperandShape.RdRsRt, InstructionFormat.R),
        new OpcodeInfo(Opcode.Remu, "remu", OperandShape.RdRsRt, InstructionFormat.R),

        // 0x2_ ALU, register-immediate, plus movz/movk
        new OpcodeInfo(Opcode.Addi,  "addi",  OperandShape.RdRsImm,    InstructionFormat.I),
        new OpcodeInfo(Opcode.Andi,  "andi",  OperandShape.RdRsImm,    InstructionFormat.I),
        new OpcodeInfo(Opcode.Ori,   "ori",   OperandShape.RdRsImm,    InstructionFormat.I),
        new OpcodeInfo(Opcode.Xori,  "xori",  OperandShape.RdRsImm,    InstructionFormat.I),
        new OpcodeInfo(Opcode.Slli,  "slli",  OperandShape.RdRsImm,    InstructionFormat.I),
        new OpcodeInfo(Opcode.Srli,  "srli",  OperandShape.RdRsImm,    InstructionFormat.I),
        new OpcodeInfo(Opcode.Srai,  "srai",  OperandShape.RdRsImm,    InstructionFormat.I),
        new OpcodeInfo(Opcode.Slti,  "slti",  OperandShape.RdRsImm,    InstructionFormat.I),
        new OpcodeInfo(Opcode.Sltiu, "sltiu", OperandShape.RdRsImm,    InstructionFormat.I),
        new OpcodeInfo(Opcode.Movz,  "movz",  OperandShape.RdImmShift, InstructionFormat.I),
        new OpcodeInfo(Opcode.Movk,  "movk",  OperandShape.RdImmShift, InstructionFormat.I),

        // 0x3_ Memory
        new OpcodeInfo(Opcode.Ld8,   "ld8",   OperandShape.RdMem, InstructionFormat.I),
        new OpcodeInfo(Opcode.Ld8U,  "ld8u",  OperandShape.RdMem, InstructionFormat.I),
        new OpcodeInfo(Opcode.Ld16,  "ld16",  OperandShape.RdMem, InstructionFormat.I),
        new OpcodeInfo(Opcode.Ld16U, "ld16u", OperandShape.RdMem, InstructionFormat.I),
        new OpcodeInfo(Opcode.Ld32,  "ld32",  OperandShape.RdMem, InstructionFormat.I),
        new OpcodeInfo(Opcode.Ld32U, "ld32u", OperandShape.RdMem, InstructionFormat.I),
        new OpcodeInfo(Opcode.Ld64,  "ld64",  OperandShape.RdMem, InstructionFormat.I),
        new OpcodeInfo(Opcode.St8,   "st8",   OperandShape.RdMem, InstructionFormat.I),
        new OpcodeInfo(Opcode.St16,  "st16",  OperandShape.RdMem, InstructionFormat.I),
        new OpcodeInfo(Opcode.St32,  "st32",  OperandShape.RdMem, InstructionFormat.I),
        new OpcodeInfo(Opcode.St64,  "st64",  OperandShape.RdMem, InstructionFormat.I),

        // 0x4_ Branches
        new OpcodeInfo(Opcode.Beq,  "beq",  OperandShape.RsRtLabel, InstructionFormat.B),
        new OpcodeInfo(Opcode.Bne,  "bne",  OperandShape.RsRtLabel, InstructionFormat.B),
        new OpcodeInfo(Opcode.Blt,  "blt",  OperandShape.RsRtLabel, InstructionFormat.B),
        new OpcodeInfo(Opcode.Bge,  "bge",  OperandShape.RsRtLabel, InstructionFormat.B),
        new OpcodeInfo(Opcode.Bltu, "bltu", OperandShape.RsRtLabel, InstructionFormat.B),
        new OpcodeInfo(Opcode.Bgeu, "bgeu", OperandShape.RsRtLabel, InstructionFormat.B),

        // 0x5_ Jumps and calls
        new OpcodeInfo(Opcode.Jmp,   "jmp",   OperandShape.Label, InstructionFormat.J),
        new OpcodeInfo(Opcode.Call,  "call",  OperandShape.Label, InstructionFormat.J),
        new OpcodeInfo(Opcode.Jr,    "jr",    OperandShape.Rs,    InstructionFormat.R),
        new OpcodeInfo(Opcode.Callr, "callr", OperandShape.Rs,    InstructionFormat.R),
    });

    // Both dictionaries are filled from All in the static constructor below,
    // so they can never disagree with the list.
    private static readonly Dictionary<Opcode, OpcodeInfo> ByOpcode = new();
    private static readonly Dictionary<string, OpcodeInfo> ByMnemonic = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Fills both dictionaries from <see cref="All"/>. Runs once, the first time the table is used,
    /// and throws if two rows share an opcode or a mnemonic.
    /// </summary>
    static OpcodeTable()
    {
        foreach (OpcodeInfo info in All)
        {
            ByOpcode.Add(info.Opcode, info);
            ByMnemonic.Add(info.Mnemonic, info);
        }
    }

    /// <summary>Looks up an instruction by opcode. Returns false if there is no row for it.</summary>
    public static bool TryGet(Opcode op, [NotNullWhen(true)] out OpcodeInfo? info)
    {
        return ByOpcode.TryGetValue(op, out info);
    }

    /// <summary>Looks up an instruction by name, ignoring case ("addi" and "ADDI" both work).</summary>
    public static bool TryGetByMnemonic(string mnemonic, [NotNullWhen(true)] out OpcodeInfo? info)
    {
        return ByMnemonic.TryGetValue(mnemonic, out info);
    }

    /// <summary>True if this raw byte is a real opcode. False means it is reserved (illegal instruction).</summary>
    public static bool IsDefined(byte rawOpcode)
    {
        return ByOpcode.ContainsKey((Opcode)rawOpcode);
    }
}
