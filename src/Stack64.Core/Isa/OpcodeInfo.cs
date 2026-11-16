using System;

namespace Stack64.Core.Isa;

// SUMMARY:
// The facts about one instruction: one row of OpcodeTable.
// The properties have no setters, so a row can't change after it is created.
//   Opcode:       the 8-bit opcode, for example Opcode.Addi (0x20)
//   Mnemonic:     the name written in assembly, always lowercase, for example "addi"
//   OperandShape: how the operands are written in assembly, for example RdRsImm
//   Format:       how the fields are packed into the 32-bit word, for example I
public class OpcodeInfo
{
    public Opcode Opcode {get;}
    public string Mnemonic {get;}
    public OperandShape OperandShape {get;}
    public InstructionFormat Format {get;}

    // SUMMARY:
    // Creates one table row from its four values.
    public OpcodeInfo(Opcode opcode, string mnemonic, OperandShape operandShape, InstructionFormat format)
    {
        Opcode = opcode;
        Mnemonic = mnemonic;
        OperandShape = operandShape;
        Format = format;
    }
}
