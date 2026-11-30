using System;

namespace Stack64.Assembler;

// SUMMARY:
// What ProgramAssembler.Assemble returns.
// - Binary: the program's bytes, to load at 0x1000. Empty if there were any errors.
// - Diagnostics: every error, from the lexer, parser, and both passes.
// - Symbols: each label's address, for the debugger and web UI later.
public class AssemblyResult
{
    public byte[] Binary { get; }
    public List<Diagnostic> Diagnostics { get; }
    public Dictionary<string, ulong> Symbols { get; }

    public AssemblyResult(byte[] binary, List<Diagnostic> diagnostics,
                          Dictionary<string, ulong> symbols)
    {
        Binary = binary;
        Diagnostics = diagnostics;
        Symbols = symbols;
    }
}