using Stack64.VM.IO;

namespace Stack64.Cli;

// SUMMARY:
// Picks the command from the first argument and runs it. Output and errors are passed in as
// TextWriters (and the program's IO as an ISystemIO), so tests can capture everything
// instead of using the real terminal.
public static class CommandLine
{
    public const string Help =
        "Stack64: assembler, disassembler, and VM\n" +
        "\n" +
        "usage:\n" +
        "  " + AsmCommand.Usage + "\n" +
        "  " + RunCommand.Usage + "\n" +
        "  " + DisasmCommand.Usage + "\n" +
        "\n" +
        "run options:\n" +
        "  --trace           print each instruction to stderr before it runs\n" +
        "  --mem <size>      memory size, like 2M or 512K (default 1M)\n" +
        "  --max-steps <n>   stop after n instructions (default 100000000)\n";

    // SUMMARY:
    // Runs the command named by args[0] and returns the exit code. No arguments prints the
    // help to errors and fails; --help or help prints it to output and succeeds.
    public static int Run(string[] args, TextWriter output, TextWriter errors, ISystemIO io)
    {
        if (args.Length == 0)
        {
            errors.Write(Help);
            return ExitCodes.Usage;
        }

        string[] rest = args[1..];
        switch (args[0])
        {
            case "asm":
                return AsmCommand.Execute(rest, output, errors);
            case "run":
                return RunCommand.Execute(rest, errors, io);
            case "disasm":
                return DisasmCommand.Execute(rest, output, errors);
            case "help":
            case "--help":
            case "-h":
                output.Write(Help);
                return 0;
            default:
                errors.WriteLine($"error: unknown command '{args[0]}'");
                errors.Write(Help);
                return ExitCodes.Usage;
        }
    }
}
