using Stack64.Assembler;
using Stack64.VM;
using Stack64.VM.IO;
using Stack64.VM.Traps;

namespace Stack64.Web;

// SUMMARY:
// One run of a program in the browser: assembles the source, owns the machine and its
// queued IO, and runs it a slice at a time so the page never freezes. The page calls
// RunSlice once per frame until the program halts or traps.
// - StepsPerSlice: how many instructions run per frame at most.
public class ProgramSession
{
    public const long StepsPerSlice = 200_000;

    private readonly QueuedSystemIO Io;

    public Machine Machine { get; }
    public long TotalSteps { get; private set; }

    private ProgramSession(Machine machine, QueuedSystemIO io)
    {
        Machine = machine;
        Io = io;
    }

    // SUMMARY:
    // Assembles and loads the source. Returns null and fills errors if it doesn't assemble.
    public static ProgramSession? Start(string source, List<string> errors)
    {
        AssemblyResult result = ProgramAssembler.Assemble(source);
        if (result.Diagnostics.Count > 0)
        {
            foreach (Diagnostic diagnostic in result.Diagnostics)
            {
                errors.Add(diagnostic.ToString());
            }
            return null;
        }

        QueuedSystemIO io = new QueuedSystemIO();
        Machine machine = new Machine(io: io);
        try
        {
            machine.LoadProgram(result.Binary);
        }
        catch (ArgumentException e)
        {
            errors.Add($"error: {e.Message}");
            return null;
        }
        return new ProgramSession(machine, io);
    }

    // SUMMARY:
    // Runs up to StepsPerSlice instructions and returns why it stopped.
    public RunResult RunSlice()
    {
        RunResult result = Machine.Run(StepsPerSlice);
        TotalSteps += result.Steps;
        return result;
    }

    // SUMMARY:
    // Returns the output the program wrote since the last call.
    public string TakeOutput()
    {
        return Io.TakeOutput();
    }

    // SUMMARY:
    // Sends a line the user typed, ending with '\n' like Enter in a terminal.
    public void SendLine(string line)
    {
        Io.AddInput(line + "\n");
    }

    // SUMMARY:
    // Sends keys from the screen as they are, with no '\n' added, for sys 17 to read.
    public void SendKeys(string keys)
    {
        Io.AddInput(keys);
    }

    // SUMMARY:
    // Describes why the program ended, like "Halted (exit code 0)" or
    // "Trap: DivideByZero at 0x1010: div r3, r1, r2".
    public string DescribeEnd(RunResult result)
    {
        if (result.Reason == StopReason.Halted)
        {
            return $"Halted (exit code {result.ExitCode}) after {TotalSteps:N0} steps";
        }

        VmTrapException trap = result.Trap!;
        ulong pc = trap.Pc ?? Machine.Pc;
        string text = $"Trap: {trap.Type} at 0x{pc:X}";
        if (trap.Address != null)
        {
            text += $" (address 0x{trap.Address:X})";
        }
        try
        {
            text += $": {Disassembler.Disassemble(Machine.Memory.FetchInstruction(pc), pc)}";
        }
        catch (VmTrapException)
        {
        }
        return text;
    }
}
