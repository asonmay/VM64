using Stack64.Assembler;
using Stack64.Core;
using Stack64.VM;
using Stack64.VM.IO;
using Stack64.VM.Traps;

namespace Stack64.Cli;

// SUMMARY:
// stack64 run <file> [--trace] [--mem <size>] [--max-steps <n>]: runs a binary, or a .s file
// assembled in memory. This is where the pieces meet: the machine gets the IO, and --trace
// connects the VM's BeforeStep hook to the disassembler. Trace lines and errors go to the
// errors writer, so they never mix with the program's own output.
public static class RunCommand
{
    public const string Usage = "stack64 run <file.bin | file.s> [--trace] [--mem <size>] [--max-steps <n>]";
    public const long DefaultMaxSteps = 100_000_000;

    // SUMMARY:
    // Runs the command and returns the exit code: the program's own exit code if it halts,
    // otherwise one of ExitCodes.
    public static int Execute(string[] args, TextWriter errors, ISystemIO io)
    {
        ParsedArguments? parsed = ParsedArguments.Parse(args, ["--mem", "--max-steps"], ["--trace"], errors);
        string? input = parsed?.SingleFile(Usage, errors);
        if (parsed == null || input == null)
        {
            return ExitCodes.Usage;
        }

        int memorySize = MachineConstants.DefaultMemorySize;
        if (parsed.Options.TryGetValue("--mem", out string? memoryText) && !TryParseSize(memoryText, out memorySize))
        {
            errors.WriteLine($"error: bad --mem size '{memoryText}' (use bytes, or a K or M suffix like 2M)");
            return ExitCodes.Usage;
        }

        long maxSteps = DefaultMaxSteps;
        if (parsed.Options.TryGetValue("--max-steps", out string? stepsText) && (!long.TryParse(stepsText, out maxSteps) || maxSteps <= 0))
        {
            errors.WriteLine($"error: bad --max-steps '{stepsText}' (use a positive whole number)");
            return ExitCodes.Usage;
        }

        if (!ProgramFiles.TryLoadProgram(input, errors, out byte[] binary, out int failureCode))
        {
            return failureCode;
        }

        Machine machine;
        try
        {
            machine = new Machine(memorySize, io);
            machine.LoadProgram(binary);
        }
        catch (ArgumentException e)
        {
            errors.WriteLine($"error: {e.Message}");
            return ExitCodes.Usage;
        }

        if (parsed.Flags.Contains("--trace"))
        {
            machine.BeforeStep += (pc, word) => errors.WriteLine($"0x{pc:X4}  {word:X8}  {Disassembler.Disassemble(word, pc)}");
        }

        RunResult result = RunToEnd(machine, maxSteps);
        switch (result.Reason)
        {
            case StopReason.Halted:
                return (int)result.ExitCode;
            case StopReason.Trapped:
                errors.WriteLine($"trap: {DescribeTrap(result.Trap!, machine)}");
                return ExitCodes.Trapped;
            default:
                errors.WriteLine($"stopped: hit the step limit ({maxSteps} steps). Use --max-steps to allow more.");
                return ExitCodes.StepLimit;
        }
    }

    // SUMMARY:
    // Runs the machine until it halts, traps, or uses up maxSteps in total. The terminal has
    // no screen, so a frame syscall just keeps going. Console input blocks, so the machine
    // never stops to wait for input here.
    private static RunResult RunToEnd(Machine machine, long maxSteps)
    {
        long stepsLeft = maxSteps;
        RunResult result;
        do
        {
            result = machine.Run(stepsLeft);
            stepsLeft -= result.Steps;
        }
        while (result.Reason == StopReason.Yielded && stepsLeft > 0);
        return result;
    }

    // SUMMARY:
    // Parses a memory size: plain bytes, or a whole number with a K or M suffix (2M, 512K).
    // The Machine constructor checks the size itself is valid.
    public static bool TryParseSize(string text, out int size)
    {
        size = 0;
        long multiplier = 1;
        string digits = text;
        if (text.EndsWith('K') || text.EndsWith('k'))
        {
            multiplier = 1024;
            digits = text[..^1];
        }
        else if (text.EndsWith('M') || text.EndsWith('m'))
        {
            multiplier = 1024 * 1024;
            digits = text[..^1];
        }

        if (!long.TryParse(digits, out long number) || number <= 0 || number * multiplier > int.MaxValue)
        {
            return false;
        }
        size = (int)(number * multiplier);
        return true;
    }

    // SUMMARY:
    // Describes a trap with the instruction that caused it, like
    // "DivideByZero at 0x1010: div r3, r1, r2". If the instruction itself can't be read
    // (the trap was a bad fetch), only the kind and address are shown.
    private static string DescribeTrap(VmTrapException trap, Machine machine)
    {
        ulong pc = trap.Pc ?? machine.Pc;
        string text = $"{trap.Type} at 0x{pc:X}";
        if (trap.Address != null)
        {
            text += $" (address 0x{trap.Address:X})";
        }

        try
        {
            uint word = machine.Memory.FetchInstruction(pc);
            text += $": {Disassembler.Disassemble(word, pc)}";
        }
        catch (VmTrapException)
        {
        }
        return text;
    }
}
