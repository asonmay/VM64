using System.Buffers.Binary;
using Stack64.Assembler;
using Stack64.Core;
using Stack64.VM;
using Stack64.VM.IO;
using Stack64.VM.Traps;

namespace Stack64.Web;

// SUMMARY:
// One run of a program in the browser: assembles the source, owns the machine and its
// queued IO, and runs it a slice at a time so the page never freezes. It also holds what
// the debugger needs: the machine code listing, breakpoints, and single steps.
// - Listing: the program as rows of address, hex, disassembly, and labels.
// - Binary: the assembled program's bytes, as loaded at 0x1000.
// - ProgramSize: the program's size in bytes.
// - LastPc, LastWord: the most recent instruction the machine started, for the inspector.
public class ProgramSession
{
    private readonly QueuedSystemIO Io;

    public Machine Machine { get; }
    public List<ListingRow> Listing { get; }
    public byte[] Binary { get; }
    public int ProgramSize => Binary.Length;
    public ulong? LastPc { get; private set; }
    public uint LastWord { get; private set; }
    public long TotalSteps { get; private set; }
    public bool HasEnded { get; private set; }

    private ProgramSession(Machine machine, QueuedSystemIO io, List<ListingRow> listing, byte[] binary)
    {
        Machine = machine;
        Io = io;
        Listing = listing;
        Binary = binary;
        Machine.BeforeStep += (pc, word) =>
        {
            LastPc = pc;
            LastWord = word;
        };
    }

    // SUMMARY:
    // Assembles and loads the source. Returns null and fills errors if it doesn't assemble.
    public static ProgramSession? Start(string source, List<Diagnostic> errors)
    {
        AssemblyResult result = ProgramAssembler.Assemble(source);
        if (result.Diagnostics.Count > 0)
        {
            errors.AddRange(result.Diagnostics);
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
            errors.Add(new Diagnostic(e.Message, 1, 1));
            return null;
        }
        return new ProgramSession(machine, io, BuildListing(result.Binary, result.Symbols), result.Binary);
    }

    // SUMMARY:
    // Splits the program into 4-byte rows starting at the load address, disassembles each,
    // and attaches label names by address. 1 to 3 leftover bytes become one .byte row.
    public static List<ListingRow> BuildListing(byte[] binary, Dictionary<string, ulong> symbols)
    {
        Dictionary<ulong, List<string>> labelsAt = new Dictionary<ulong, List<string>>();
        foreach (KeyValuePair<string, ulong> symbol in symbols)
        {
            if (!labelsAt.TryGetValue(symbol.Value, out List<string>? names))
            {
                names = new List<string>();
                labelsAt[symbol.Value] = names;
            }
            names.Add(symbol.Key);
        }

        List<ListingRow> rows = new List<ListingRow>();
        for (int offset = 0; offset < binary.Length; offset += 4)
        {
            ulong address = MachineConstants.LoadAddress + (ulong)offset;
            string labels = labelsAt.TryGetValue(address, out List<string>? names) ? string.Join(", ", names) : "";
            if (binary.Length - offset >= 4)
            {
                uint word = BinaryPrimitives.ReadUInt32LittleEndian(binary.AsSpan(offset, 4));
                string text = NameTarget(Disassembler.Disassemble(word, address), labelsAt);
                rows.Add(new ListingRow(address, word.ToString("X8"), text, labels));
            }
            else
            {
                byte[] tail = binary[offset..];
                string hex = string.Concat(tail.Select(b => b.ToString("X2")));
                string text = ".byte " + string.Join(", ", tail.Select(b => $"0x{b:X2}"));
                rows.Add(new ListingRow(address, hex, text, labels));
            }
        }
        return rows;
    }

    // SUMMARY:
    // If a jump, call, or branch ends with an address that has a label, adds the label's
    // name, like "call 0x12A0 <draw>".
    private static string NameTarget(string text, Dictionary<ulong, List<string>> labelsAt)
    {
        bool isTransfer = text.StartsWith("j") || text.StartsWith("call") || text.StartsWith("b");
        int start = text.LastIndexOf(" 0x");
        if (!isTransfer || start < 0)
        {
            return text;
        }
        string hex = text[(start + 3)..];
        if (ulong.TryParse(hex, System.Globalization.NumberStyles.HexNumber, null, out ulong target)
            && labelsAt.TryGetValue(target, out List<string>? names))
        {
            return $"{text} <{names[0]}>";
        }
        return text;
    }

    // SUMMARY:
    // Runs up to maxSteps instructions and returns why it stopped. With breakpoints
    // (addresses) it runs one instruction at a time and sets hitBreakpoint when Pc reaches
    // one, before running it. The first instruction isn't checked, so continuing from a
    // breakpoint works.
    public RunResult RunSlice(long maxSteps, HashSet<ulong> breakpoints, out bool hitBreakpoint)
    {
        hitBreakpoint = false;
        if (breakpoints.Count == 0)
        {
            return Record(Machine.Run(maxSteps));
        }

        long steps = 0;
        while (true)
        {
            if (steps > 0 && breakpoints.Contains(Machine.Pc))
            {
                hitBreakpoint = true;
                return new RunResult(StopReason.StepLimit, steps, Machine.ExitCode, null);
            }
            RunResult result = Record(Machine.Run(1));
            steps += result.Steps;
            if (result.Reason != StopReason.StepLimit || steps >= maxSteps)
            {
                return new RunResult(result.Reason, steps, result.ExitCode, result.Trap);
            }
        }
    }

    // SUMMARY:
    // Runs exactly one instruction (or retries a read char that is still waiting).
    public RunResult Step()
    {
        return Record(Machine.Run(1));
    }

    // SUMMARY:
    // Adds the steps to TotalSteps and notes when the program halted or trapped.
    private RunResult Record(RunResult result)
    {
        TotalSteps += result.Steps;
        if (result.Reason == StopReason.Halted || result.Reason == StopReason.Trapped)
        {
            HasEnded = true;
        }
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
