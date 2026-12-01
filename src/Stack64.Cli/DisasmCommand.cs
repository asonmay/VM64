using Stack64.Assembler;
using Stack64.Core;

namespace Stack64.Cli;

// SUMMARY:
// stack64 disasm <file>: prints a listing (address, hex, instruction) of a binary. A .s file
// is assembled first, which is handy for seeing what pseudo-instructions turn into.
public static class DisasmCommand
{
    public const string Usage = "stack64 disasm <file.bin | file.s>";

    // SUMMARY:
    // Runs the command and returns the exit code.
    public static int Execute(string[] args, TextWriter output, TextWriter errors)
    {
        ParsedArguments? parsed = ParsedArguments.Parse(args, [], [], errors);
        string? input = parsed?.SingleFile(Usage, errors);
        if (input == null)
        {
            return ExitCodes.Usage;
        }

        if (!ProgramFiles.TryLoadProgram(input, errors, out byte[] binary, out int failureCode))
        {
            return failureCode;
        }

        output.Write(Disassembler.DisassembleListing(binary, MachineConstants.LoadAddress));
        return 0;
    }
}
