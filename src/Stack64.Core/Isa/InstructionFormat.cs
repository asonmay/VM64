using System;

namespace Stack64.Core.Isa;

// SUMMARY:
// The bit layout of a 32-bit instruction word (see "Formats" in docs/isa.md).
// The format says which bits hold which field. It does not say how the
// instruction is written in assembly; that is OperandShape.
//   None: only the opcode byte is used and every other bit is 0 (just halt)
//   R:    [ op:8 ][ rd:4 ][ rs:4 ][ rt:4 ][ unused:12 ]
//   I:    [ op:8 ][ rd:4 ][ rs:4 ][ imm:16 ]
//   B:    [ op:8 ][ rs:4 ][ rt:4 ][ offset:16 ]
//   J:    [ op:8 ][ offset:24 ]
public enum InstructionFormat
{
    None,
    R,
    I,
    B,
    J
}