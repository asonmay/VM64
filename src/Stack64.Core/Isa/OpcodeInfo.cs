using System;

namespace Stack64.Core.Isa;

// SUMMARY:
// One row of OpcodeTable: an instruction's opcode, mnemonic, operand shape, and format.
public class OpcodeInfo
{
    public Opcode Opcode {get;}
    public string Mnemonic {get;}
    public OperandShape OperandShape {get;}
    public InstructionFormat Format {get;}

    // SUMMARY:
    // Creates a table row.
    public OpcodeInfo(Opcode opcode, string mnemonic, OperandShape operandShape, InstructionFormat format)
    {
        Opcode = opcode;
        Mnemonic = mnemonic;
        OperandShape = operandShape;
        Format = format;
    }
}
