using System;

namespace Stack64.Core.Isa;

/// <summary>
/// The facts about one instruction: one row of <see cref="OpcodeTable"/>.
/// The properties have no setters, so a row can't change after it is created.
/// </summary>
public class OpcodeInfo
{
    /// <summary>The instruction's 8-bit opcode, for example <c>Opcode.Addi</c> (0x20).</summary>
    public Opcode Opcode {get;}

    /// <summary>The name written in assembly, always lowercase, for example "addi".</summary>
    public string Mnemonic {get;}

    /// <summary>How the operands are written in assembly, for example <c>RdRsImm</c> for "addi r1, r2, 5".</summary>
    public OperandShape OperandShape {get;}

    /// <summary>How the fields are packed into the 32-bit word, for example <c>I</c>.</summary>
    public InstructionFormat Format {get;}

    /// <summary>Creates one table row from its four values.</summary>
    public OpcodeInfo(Opcode opcode, string mnemonic, OperandShape operandShape, InstructionFormat format)
    {
        Opcode = opcode;
        Mnemonic = mnemonic;
        OperandShape = operandShape;
        Format = format;
    }
}
