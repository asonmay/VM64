namespace Stack64.Cli;

// SUMMARY:
// stack64 asm <file.s> [-o <file.bin>]: assembles a source file into a flat binary.
// Without -o, the output goes next to the source with a .bin extension.
public static class AsmCommand
{
    public const string Usage = "stack64 asm <file.s> [-o <file.bin>]";

    // SUMMARY:
    // Runs the command and returns the exit code.
    public static int Execute(string[] args, TextWriter output, TextWriter errors)
    {
        ParsedArguments? parsed = ParsedArguments.Parse(args, ["-o"], [], errors);
        string? input = parsed?.SingleFile(Usage, errors);
        if (parsed == null || input == null)
        {
            return ExitCodes.Usage;
        }

        if (!ProgramFiles.TryAssemble(input, errors, out byte[] binary, out int failureCode))
        {
            return failureCode;
        }

        string outputPath = parsed.Options.TryGetValue("-o", out string? path) ? path : Path.ChangeExtension(input, ".bin");
        if (!ProgramFiles.TryWriteBytes(outputPath, binary, errors))
        {
            return ExitCodes.Usage;
        }

        output.WriteLine($"{outputPath}: {binary.Length} bytes");
        return 0;
    }
}
