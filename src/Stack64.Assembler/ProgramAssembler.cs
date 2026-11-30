using System;

using Stack64.Core;

namespace Stack64.Assembler;

// SUMMARY:
// Turns assembly source into a binary: lexer, parser, lowering (pseudo-instructions become
// real ones), then two passes. Pass 1 records every
// label's address in Symbols, and pass 2 encodes each instruction into Output. It's a
// partial class, so each pass lives in its own ProgramAssembler.*.cs file.
public partial class ProgramAssembler
{
    private readonly List<Diagnostic> Diagnostics;
    private readonly Dictionary<string, ulong> Symbols;

    private int ProgramSize;
    private byte[] Output = [];

    public ProgramAssembler()
    {
        Diagnostics = new List<Diagnostic>();
        Symbols = new Dictionary<string, ulong>();
    }

    // SUMMARY:
    // How many bytes a statement takes when it starts at currentAddress. Pass 1 and pass 2
    // both use it, so they always agree on every address. Labels take no space. A directive's
    // size is the length of the bytes it builds (.align is why currentAddress is needed).
    private ulong SizeOf(Statement statement, ulong currentAddress)
    {
        if(statement is InstructionStatement)
        {
            return MachineConstants.InstructionSize;
        }
        else if(statement is DirectiveStatement directiveStatement)
        {
            return (ulong)BuildDirective(directiveStatement, currentAddress, false).Length;
        }
        else
        {
            return 0;
        }
    }

    // SUMMARY:
    // Assembles a whole source file. Every stage adds to one shared error list. If there are
    // any errors, the binary is empty (docs/assembly.md §11).
    public static AssemblyResult Assemble(string source)
    {
        ProgramAssembler assembler = new ProgramAssembler();

        Lexer lexer = new Lexer(source, assembler.Diagnostics);
        List<Token> tokens = lexer.Tokenize();

        Parser parser = new Parser(tokens, assembler.Diagnostics);
        List<Statement> statements = assembler.Lower(parser.Parse());

        assembler.Pass1(statements);
        assembler.Pass2(statements);
        
        if(assembler.Diagnostics.Count > 0)
        {
            return new AssemblyResult(Array.Empty<byte>(), assembler.Diagnostics, assembler.Symbols);
        }
        return new AssemblyResult(assembler.Output, assembler.Diagnostics, assembler.Symbols);
    }
}
