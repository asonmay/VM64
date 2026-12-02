using System.Text;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Stack64.Assembler;
using Stack64.Core;
using Stack64.VM;
using Stack64.VM.Devices;
using Stack64.VM.Traps;

namespace Stack64.Web.Pages;

// SUMMARY:
// The emulator page: editor, disassembly, screen, inspector, output, and console. The
// markup is in Home.razor. Programs run one slice per frame (see RunLoopAsync), so the
// page stays responsive, and every panel reads the machine's state when it renders.
public partial class Home
{
    private const int FrameMilliseconds = 16;
    private const int RegisterCount = 16;
    private const int MemoryRows = 16;
    private const int MemoryBytesPerRow = 8;
    private const int MaxConsoleEntries = 500;
    private const long LiveViewMaxSteps = 100;
    private const string CanvasId = "screen";
    private const string ListingId = "listing";
    private const string HexId = "hex";
    private const string SourceId = "source";
    private const string GutterId = "gutter";
    private const string OutputId = "output";
    private const string NewProgramSource = "main:\n    halt\n";

    private static readonly SpeedOption[] Speeds =
    [
        new SpeedOption("Max (12M instr/s)", 200_000),
        new SpeedOption("Fast (1.2M instr/s)", 20_000),
        new SpeedOption("60k instr/s", 1_000),
        new SpeedOption("6k instr/s", 100),
        new SpeedOption("600 instr/s", 10),
        new SpeedOption("60 instr/s", 1)
    ];

    private static readonly string[] InspectorTabs = ["CPU", "Registers", "Memory", "Devices"];

    private string Source = "";
    private string FileName = "hello.s";
    private string ExampleName = "hello";
    private string InputLine = "";
    private string Status = "No program";
    private string LeftTab = "source";
    private string InspectorTab = "CPU";
    private string BottomTab = "console";
    private int SpeedIndex;
    private int BreakpointsVersion;
    private bool IsRunning;
    private bool IsWaitingForInput;
    private bool IsBottomCollapsed;
    private bool IsScreenReady;
    private bool ScrollToPc;
    private int ShownOutputLength;
    private ProgramSession? Session;
    private List<ListingRow> Listing = new();
    private byte[] Binary = [];
    private ulong? TrapPc;
    private ulong MemoryAddress = MachineConstants.LoadAddress;
    private byte[] Rgba = [];
    private readonly ulong[] PreviousRegisters = new ulong[RegisterCount + 1];
    private readonly HashSet<ulong> Breakpoints = new();
    private readonly HashSet<int> ErrorLines = new();
    private readonly List<string> ExampleNames = ExamplePrograms.Names();
    private readonly List<ConsoleEntry> ConsoleEntries = new();
    private readonly StringBuilder Output = new();

    private bool IsPaused => Session != null && !Session.HasEnded && !IsRunning;
    private bool ShowsLive => !IsRunning || Speeds[SpeedIndex].StepsPerFrame <= LiveViewMaxSteps;
    private ulong? ShownPc => Session != null && ShowsLive && !Session.Machine.IsHalted && TrapPc == null ? Session.Machine.Pc : null;
    private int LineCount => Source.Count(c => c == '\n') + 1;
    private int ScreenWidth => Session?.Machine.Screen.Width ?? MachineConstants.DefaultScreenWidth;
    private int ScreenHeight => Session?.Machine.Screen.Height ?? MachineConstants.DefaultScreenHeight;
    private string MemoryAddressText => $"0x{MemoryAddress:X}";

    // SUMMARY:
    // Loads hello.s into the editor when the page opens.
    protected override void OnInitialized()
    {
        Source = ExamplePrograms.Read(ExampleName);
        Log("Ready. Opened example hello.s.", "info");
    }

    // SUMMARY:
    // After the first render, loads screen.js and hooks up the keyboard and the editor's
    // line numbers. After later renders, scrolls the disassembly to pc if asked to, and
    // keeps the output scrolled to the bottom when it grows.
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!OperatingSystem.IsBrowser())
        {
            return;
        }
        if (firstRender)
        {
            await ScreenInterop.LoadAsync();
            ScreenInterop.WatchKeys(CanvasId);
            ScreenInterop.SyncScroll(SourceId, GutterId);
            IsScreenReady = true;
        }
        if (IsScreenReady && Output.Length != ShownOutputLength)
        {
            ShownOutputLength = Output.Length;
            ScreenInterop.ScrollToBottom(OutputId);
        }
        if (ScrollToPc && IsScreenReady && Session != null)
        {
            ScrollToPc = false;
            if (LeftTab == "hex")
            {
                ScreenInterop.ScrollRowIntoView(HexId, Components.HexView.RowId(Session.Machine.Pc));
            }
            else
            {
                ScreenInterop.ScrollRowIntoView(ListingId, Components.ListingView.RowId(Session.Machine.Pc));
            }
        }
    }

    // SUMMARY:
    // Starts an empty program.
    private void NewProgram()
    {
        Reset();
        Source = NewProgramSource;
        FileName = "untitled.s";
        ExampleName = "";
        ClearBreakpoints();
        Log("New program.", "info");
    }

    // SUMMARY:
    // Loads a .s file the user picked from their computer into the editor.
    private async Task OpenFileAsync(InputFileChangeEventArgs e)
    {
        using StreamReader reader = new StreamReader(e.File.OpenReadStream(1_000_000));
        string text = await reader.ReadToEndAsync();
        Reset();
        Source = text;
        FileName = e.File.Name;
        ExampleName = "";
        ClearBreakpoints();
        LeftTab = "source";
        Log($"Opened file {FileName}.", "info");
    }

    // SUMMARY:
    // Saves the editor's text as a file.
    private void DownloadSource()
    {
        if (OperatingSystem.IsBrowser())
        {
            ScreenInterop.DownloadText(FileName, Source);
        }
    }

    // SUMMARY:
    // Replaces the editor's source with the chosen example.
    private void LoadExample(ChangeEventArgs e)
    {
        string name = e.Value?.ToString() ?? "";
        if (name == "")
        {
            return;
        }
        Reset();
        ExampleName = name;
        FileName = name + ".s";
        Source = ExamplePrograms.Read(name);
        ClearBreakpoints();
        LeftTab = "source";
        Log($"Opened example {FileName}.", "info");
    }

    // SUMMARY:
    // Assembles the editor's source into a new session, stopped at the first instruction.
    // Returns false and logs the errors if it doesn't assemble.
    private bool StartSession()
    {
        IsRunning = false;
        IsWaitingForInput = false;
        TrapPc = null;
        Output.Clear();
        ErrorLines.Clear();
        List<Diagnostic> errors = new List<Diagnostic>();
        Session = ProgramSession.Start(Source, errors);
        if (Session == null)
        {
            Listing = new List<ListingRow>();
            Binary = [];
            Status = $"Assembly failed: {errors.Count} error{(errors.Count == 1 ? "" : "s")}";
            Log($"Assembly of {FileName} failed with {errors.Count} error{(errors.Count == 1 ? "" : "s")}.", "error");
            foreach (Diagnostic error in errors)
            {
                ErrorLines.Add(error.Line);
                Log($"{FileName}:{error}", "error");
            }
            LeftTab = "source";
            OpenBottomTab("console");
            return false;
        }

        Listing = Session.Listing;
        Binary = Session.Binary;
        Log($"Assembled {FileName}: {Session.ProgramSize:N0} bytes at 0x1000.", "success");
        SnapshotRegisters();
        DrawScreen();
        return true;
    }

    // SUMMARY:
    // Assembles and stops at the first instruction without running it, showing the
    // disassembly so the program can be stepped.
    private void AssembleOnly()
    {
        if (StartSession())
        {
            Status = "Paused at 0x1000";
            ShowMachineCode();
            ScrollToPc = true;
        }
    }

    // SUMMARY:
    // The Run button: pauses a running program, continues a paused one, or starts fresh.
    private async Task ToggleRunAsync()
    {
        if (IsRunning)
        {
            Pause();
            return;
        }
        if (!IsPaused && !StartSession())
        {
            return;
        }
        await RunLoopAsync();
    }

    // SUMMARY:
    // Runs one slice per frame until the program halts, traps, hits a breakpoint, or is
    // paused or reset. Each frame sends the held keys, runs a slice at the chosen speed,
    // then shows the new output and draws the screen. It waits only for what's left of
    // the frame, so a frame that took a long time to run doesn't also wait the full 16 ms.
    private async Task RunLoopAsync()
    {
        ProgramSession session = Session!;
        IsRunning = true;
        Status = "Running";
        Log("Running.", "info");
        if (IsScreenReady && OperatingSystem.IsBrowser())
        {
            ScreenInterop.Focus(CanvasId);
        }

        while (IsRunning && Session == session)
        {
            DateTime frameStart = DateTime.Now;
            if (IsScreenReady && OperatingSystem.IsBrowser())
            {
                session.SendKeys(ScreenInterop.TakeKeys());
            }
            SnapshotRegisters();
            RunResult result = session.RunSlice(Speeds[SpeedIndex].StepsPerFrame, Breakpoints, out bool hitBreakpoint);
            Output.Append(session.TakeOutput());
            DrawScreen();
            if (session.HasEnded)
            {
                IsRunning = false;
                ShowEnd(result);
                break;
            }
            if (hitBreakpoint)
            {
                IsRunning = false;
                Status = $"Breakpoint at 0x{session.Machine.Pc:X}";
                Log(Status + ".", "warning");
                ShowMachineCode();
                ScrollToPc = true;
                break;
            }

            IsWaitingForInput = result.Reason == StopReason.WaitingForInput;
            Status = IsWaitingForInput ? "Waiting for input" : "Running";
            if (ShowsLive)
            {
                ScrollToPc = true;
            }
            StateHasChanged();
            int elapsed = (int)(DateTime.Now - frameStart).TotalMilliseconds;
            await Task.Delay(Math.Max(1, FrameMilliseconds - elapsed));
        }
    }

    // SUMMARY:
    // Pauses the running program, keeping its state so Step and Continue pick up from here.
    private void Pause()
    {
        IsRunning = false;
        if (Session != null)
        {
            Status = $"Paused at 0x{Session.Machine.Pc:X}";
            Log(Status + ".", "info");
            ScrollToPc = true;
        }
    }

    // SUMMARY:
    // Runs one instruction. With no session (or a finished one) it assembles first and
    // stops at the first instruction without running it.
    private void StepOnce()
    {
        if (Session == null || Session.HasEnded)
        {
            AssembleOnly();
            return;
        }

        ShowMachineCode();
        SnapshotRegisters();
        RunResult result = Session.Step();
        Output.Append(Session.TakeOutput());
        DrawScreen();
        ScrollToPc = true;
        IsWaitingForInput = result.Reason == StopReason.WaitingForInput;
        if (Session.HasEnded)
        {
            ShowEnd(result);
        }
        else if (IsWaitingForInput)
        {
            Status = $"Waiting for input at 0x{Session.Machine.Pc:X}";
            OpenBottomTab("output");
        }
        else
        {
            Status = $"Paused at 0x{Session.Machine.Pc:X}";
        }
    }

    // SUMMARY:
    // Throws away the session and clears the screen. The source and breakpoints stay.
    private void Reset()
    {
        bool hadSession = Session != null;
        IsRunning = false;
        IsWaitingForInput = false;
        Session = null;
        TrapPc = null;
        Listing = new List<ListingRow>();
        Binary = [];
        ErrorLines.Clear();
        Status = "No program";
        ClearScreen();
        if (hadSession)
        {
            Log("Reset.", "info");
        }
    }

    // SUMMARY:
    // Shows and logs how the program ended, and marks the trapping instruction.
    private void ShowEnd(RunResult result)
    {
        ProgramSession session = Session!;
        IsWaitingForInput = false;
        Status = session.DescribeEnd(result);
        if (result.Reason == StopReason.Trapped)
        {
            TrapPc = result.Trap!.Pc ?? session.Machine.Pc;
            Log(Status, "error");
            ShowMachineCode();
        }
        else
        {
            Log(Status + ".", "success");
        }
        ScrollToPc = true;
    }

    // SUMMARY:
    // Sends the typed line to the program and echoes it in the output, like a terminal.
    private void SendInput()
    {
        if (Session == null || Session.HasEnded)
        {
            return;
        }
        Session.SendLine(InputLine);
        Output.Append(InputLine).Append('\n');
        InputLine = "";
    }

    // SUMMARY:
    // Switches from the source to the disassembly so pc can be seen. If the hex or
    // disassembly tab is already showing, it stays.
    private void ShowMachineCode()
    {
        if (LeftTab == "source")
        {
            LeftTab = "disassembly";
        }
    }

    // SUMMARY:
    // Adds or removes a breakpoint at this address. BreakpointsVersion tells the
    // disassembly view to redraw.
    private void ToggleBreakpoint(ulong address)
    {
        if (!Breakpoints.Remove(address))
        {
            Breakpoints.Add(address);
        }
        BreakpointsVersion++;
    }

    // SUMMARY:
    // Removes every breakpoint.
    private void ClearBreakpoints()
    {
        Breakpoints.Clear();
        BreakpointsVersion++;
    }

    // SUMMARY:
    // Returns register r, where r = 16 means pc. All zeros with no session.
    private ulong RegisterValue(int r)
    {
        if (Session == null)
        {
            return 0;
        }
        return r == RegisterCount ? Session.Machine.Pc : Session.Machine.GetRegister(r);
    }

    // SUMMARY:
    // Remembers every register and pc, so the view can mark what the next step changes.
    private void SnapshotRegisters()
    {
        for (int r = 0; r <= RegisterCount; r++)
        {
            PreviousRegisters[r] = RegisterValue(r);
        }
    }

    // SUMMARY:
    // Returns whether register r changed since the last snapshot, when the view can follow.
    private bool IsChanged(int r, ulong value)
    {
        return ShowsLive && Session != null && PreviousRegisters[r] != value;
    }

    // SUMMARY:
    // Formats an address like "0x1000 (4096)".
    private static string FormatAddress(ulong value)
    {
        return $"0x{value:X4} ({value})";
    }

    // SUMMARY:
    // The machine's state in one or two words, for the inspector.
    private string StateName
    {
        get
        {
            if (Session == null)
            {
                return "No program";
            }
            if (TrapPc != null)
            {
                return "Trapped";
            }
            if (Session.Machine.IsHalted)
            {
                return "Halted";
            }
            if (IsWaitingForInput)
            {
                return "Waiting for input";
            }
            return IsRunning ? "Running" : "Paused";
        }
    }

    // SUMMARY:
    // The CSS class for the status dot: idle, running, paused, halted, or error.
    private string StateClass
    {
        get
        {
            if (Session == null)
            {
                return "idle";
            }
            if (TrapPc != null)
            {
                return "error";
            }
            if (Session.Machine.IsHalted)
            {
                return "halted";
            }
            return IsRunning && !IsWaitingForInput ? "running" : "paused";
        }
    }

    // SUMMARY:
    // Disassembles the instruction at pc, or "None" if there isn't one to run.
    private string NextInstruction()
    {
        if (Session == null || Session.Machine.IsHalted)
        {
            return "None";
        }
        ulong pc = Session.Machine.Pc;
        try
        {
            return Disassembler.Disassemble(Session.Machine.Memory.FetchInstruction(pc), pc);
        }
        catch (VmTrapException)
        {
            return "(can't fetch)";
        }
    }

    // SUMMARY:
    // Disassembles the last instruction the machine started, or "None".
    private string LastInstruction()
    {
        if (Session?.LastPc == null)
        {
            return "None";
        }
        return $"{Disassembler.Disassemble(Session.LastWord, Session.LastPc.Value)}  @ 0x{Session.LastPc.Value:X}";
    }

    // SUMMARY:
    // Points the memory view at the typed hex address, rounded down to a multiple of 8.
    private void SetMemoryAddress(ChangeEventArgs e)
    {
        string text = (e.Value?.ToString() ?? "").Trim();
        if (text.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
        {
            text = text[2..];
        }
        if (ulong.TryParse(text, System.Globalization.NumberStyles.HexNumber, null, out ulong address))
        {
            JumpMemory(address);
        }
    }

    // SUMMARY:
    // Points the memory view at this address, rounded down to a multiple of 8.
    private void JumpMemory(ulong address)
    {
        MemoryAddress = address & ~7UL;
    }

    // SUMMARY:
    // Returns the byte at address, or null if it isn't RAM outside the null page or the
    // screen. Checked first so the view never causes a trap.
    private byte? ReadByte(ulong address)
    {
        if (Session == null)
        {
            return null;
        }
        Machine machine = Session.Machine;
        bool inRam = address >= MachineConstants.NullPageSize && address < (ulong)machine.Memory.Size;
        bool inScreen = address >= machine.Screen.BaseAddress && address - machine.Screen.BaseAddress < machine.Screen.Size;
        if (!inRam && !inScreen)
        {
            return null;
        }
        return machine.Memory.ReadUInt8(address);
    }

    // SUMMARY:
    // Returns one memory row as hex bytes, with "--" for bytes that can't be read.
    private string MemoryBytes(ulong rowAddress)
    {
        StringBuilder text = new StringBuilder();
        for (int i = 0; i < MemoryBytesPerRow; i++)
        {
            byte? value = ReadByte(rowAddress + (ulong)i);
            text.Append(value == null ? "--" : value.Value.ToString("X2"));
            text.Append(i == MemoryBytesPerRow - 1 ? "" : " ");
        }
        return text.ToString();
    }

    // SUMMARY:
    // Returns one memory row as text, with "." for unprintable or unreadable bytes.
    private string MemoryAscii(ulong rowAddress)
    {
        StringBuilder text = new StringBuilder();
        for (int i = 0; i < MemoryBytesPerRow; i++)
        {
            byte? value = ReadByte(rowAddress + (ulong)i);
            bool printable = value != null && value.Value >= 32 && value.Value < 127;
            text.Append(printable ? (char)value!.Value : '.');
        }
        return text.ToString();
    }

    // SUMMARY:
    // Switches the bottom panel to this tab and expands it.
    private void OpenBottomTab(string tab)
    {
        BottomTab = tab;
        IsBottomCollapsed = false;
    }

    // SUMMARY:
    // Clears whichever bottom tab is showing.
    private void ClearBottomTab()
    {
        if (BottomTab == "output")
        {
            Output.Clear();
        }
        else
        {
            ConsoleEntries.Clear();
        }
    }

    // SUMMARY:
    // Adds a timestamped line to the console, dropping the oldest past MaxConsoleEntries.
    private void Log(string text, string kind)
    {
        ConsoleEntries.Add(new ConsoleEntry(DateTime.Now.ToString("HH:mm:ss"), text, kind));
        if (ConsoleEntries.Count > MaxConsoleEntries)
        {
            ConsoleEntries.RemoveAt(0);
        }
    }

    // SUMMARY:
    // Turns the machine's screen into RGBA and draws it on the canvas.
    private void DrawScreen()
    {
        if (Session == null || !IsScreenReady || !OperatingSystem.IsBrowser())
        {
            return;
        }
        Screen screen = Session.Machine.Screen;
        if (Rgba.Length != screen.Width * screen.Height * 4)
        {
            Rgba = new byte[screen.Width * screen.Height * 4];
        }
        screen.CopyRgbaTo(Rgba);
        ScreenInterop.Draw(CanvasId, screen.Width, screen.Height, Rgba);
    }

    // SUMMARY:
    // Draws an all-black screen.
    private void ClearScreen()
    {
        if (!IsScreenReady || !OperatingSystem.IsBrowser())
        {
            return;
        }
        int width = MachineConstants.DefaultScreenWidth;
        int height = MachineConstants.DefaultScreenHeight;
        byte[] black = new byte[width * height * 4];
        for (int i = 3; i < black.Length; i += 4)
        {
            black[i] = 255;
        }
        ScreenInterop.Draw(CanvasId, width, height, black);
    }
}
