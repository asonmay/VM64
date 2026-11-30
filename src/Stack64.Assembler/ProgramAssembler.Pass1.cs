using System;

using Stack64.Core;

namespace Stack64.Assembler;

public partial class ProgramAssembler
{
    // SUMMARY:
    // Walks the statements and works out where each one goes, without writing any bytes.
    // Each label's address goes into Symbols, and duplicate labels are reported. The final
    // size is saved in ProgramSize for pass 2.
    private void Pass1(List<Statement> statements)
    {
        ulong addressCounter = MachineConstants.LoadAddress;
        foreach(Statement statement in statements)
        {
            if(statement is LabelStatement labelStatement)
            {
                string label = labelStatement.Name;
                if(Symbols.ContainsKey(label))
                {
                    Diagnostics.Add(new Diagnostic($"Duplicate label '{label}'", labelStatement.Line, labelStatement.Column));
                }
                else
                {
                    Symbols.Add(label, addressCounter);
                }
            }
            else if(statement is DirectiveStatement directiveStatement)
            {
                Diagnostics.Add(new Diagnostic($"Directives not implemented yet", directiveStatement.Line, directiveStatement.Column));
            }

            addressCounter += SizeOf(statement, addressCounter);
        }

        ProgramSize = (int)(addressCounter - MachineConstants.LoadAddress);
    }
}
