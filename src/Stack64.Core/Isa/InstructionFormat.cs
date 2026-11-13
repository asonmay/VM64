using System;

namespace Stack64.Core.Isa;

/// <summary>
/// The bit layout of a 32-bit instruction word (see "Formats" in docs/isa.md).
/// The format says which bits hold which field. It does not say how the
/// instruction is written in assembly; that is <see cref="OperandShape"/>.
/// </summary>
public enum InstructionFormat
{
    // Only the opcode byte is used; every other bit is 0. Just halt.
    None,

    // [ op:8 ][ rd:4 ][ rs:4 ][ rt:4 ][ unused:12 ]   three registers
    R,

    // [ op:8 ][ rd:4 ][ rs:4 ][ imm:16 ]              two registers and a 16-bit immediate
    I,

    // [ op:8 ][ rs:4 ][ rt:4 ][ offset:16 ]           two registers to compare and a branch offset
    B,

    // [ op:8 ][ offset:24 ]                           one long jump offset
    J
}
