using Stack64.Cli;
using Stack64.VM.IO;

namespace Stack64.Tests.Cli;

// SUMMARY:
// Tests for the CLI commands, run through CommandLine.Run with captured output, errors, and
// program IO, and real files in a temporary folder that's deleted afterwards.
public class CommandLineTests : IDisposable
{
    private const string HelloSource =
        "main:\n" +
        "    li   r1, message\n" +
        "    li   r2, 14\n" +
        "    sys  4\n" +
        "    halt\n" +
        "message:\n" +
        "    .ascii \"Hello, world!\\n\"\n";

    private readonly string Folder = Path.Combine(Path.GetTempPath(), "stack64-tests-" + Guid.NewGuid());
    private readonly StringWriter Output = new StringWriter();
    private readonly StringWriter Errors = new StringWriter();
    private readonly BufferedSystemIO Io = new BufferedSystemIO();

    public CommandLineTests()
    {
        Directory.CreateDirectory(Folder);
    }

    // SUMMARY:
    // Deletes the temporary folder after each test.
    public void Dispose()
    {
        Directory.Delete(Folder, true);
    }

    // SUMMARY:
    // Writes a file into the temporary folder and returns its full path.
    private string WriteFile(string name, string contents)
    {
        string path = Path.Combine(Folder, name);
        File.WriteAllText(path, contents);
        return path;
    }

    // SUMMARY:
    // Runs the CLI with these arguments and returns the exit code.
    private int Run(params string[] args)
    {
        return CommandLine.Run(args, Output, Errors, Io);
    }

    // SUMMARY:
    // Checks run on a .s file assembles it in memory and runs it.
    [Fact]
    public void Run_SourceFile_PrintsAndSucceeds()
    {
        int exitCode = Run("run", WriteFile("hello.s", HelloSource));

        Assert.Equal(0, exitCode);
        Assert.Equal("Hello, world!\n", Io.Output);
        Assert.Equal("", Errors.ToString());
    }

    // SUMMARY:
    // Checks asm writes a .bin next to the source by default, and run on that binary works.
    [Fact]
    public void Asm_ThenRunBinary()
    {
        string source = WriteFile("hello.s", HelloSource);
        string binary = Path.Combine(Folder, "hello.bin");

        Assert.Equal(0, Run("asm", source));
        Assert.Equal(34, new FileInfo(binary).Length);
        Assert.Equal($"{binary}: 34 bytes\n", Output.ToString().Replace("\r\n", "\n"));

        Assert.Equal(0, Run("run", binary));
        Assert.Equal("Hello, world!\n", Io.Output);
    }

    // SUMMARY:
    // Checks asm -o writes to the given path.
    [Fact]
    public void Asm_OutputOption()
    {
        string target = Path.Combine(Folder, "out.bin");

        Assert.Equal(0, Run("asm", WriteFile("hello.s", HelloSource), "-o", target));
        Assert.True(File.Exists(target));
    }

    // SUMMARY:
    // Checks disasm prints the listing, starting at the load address.
    [Fact]
    public void Disasm_PrintsListing()
    {
        Assert.Equal(0, Run("disasm", WriteFile("hello.s", HelloSource)));

        string listing = Output.ToString();
        Assert.StartsWith("0x1000  2E101014  movz r1, 0x1014, 0\n", listing);
        Assert.EndsWith("0x1020  210A      .byte 0x21, 0xA\n", listing);
    }

    // SUMMARY:
    // Checks a program's own exit code (sys 0 with r1 = 42) becomes the CLI's exit code.
    [Fact]
    public void Run_ExitCodeComesFromProgram()
    {
        Assert.Equal(42, Run("run", WriteFile("exit.s", "li r1, 42\nsys 0\n")));
    }

    // SUMMARY:
    // Checks assembly errors are written like a compiler's, file:line:col, with exit code 2.
    [Fact]
    public void Run_AssemblyErrors()
    {
        string path = WriteFile("bad.s", "addi r1, r16, 5\nadi r1, r0, 1\n");

        Assert.Equal(ExitCodes.AssemblyErrors, Run("run", path));
        Assert.Equal(
            $"{path}:1:10: error: unknown register 'r16'\n{path}:2:1: error: unknown mnemonic 'adi'\n",
            Errors.ToString().Replace("\r\n", "\n"));
    }

    // SUMMARY:
    // Checks a trap shows its kind, pc, and the disassembled instruction, with exit code 3.
    [Fact]
    public void Run_TrapShowsInstruction()
    {
        int exitCode = Run("run", WriteFile("trap.s", "li r1, 1\nli r2, 0\ndiv r3, r1, r2\nhalt\n"));

        Assert.Equal(ExitCodes.Trapped, exitCode);
        Assert.Equal("trap: DivideByZero at 0x1008: div r3, r1, r2", Errors.ToString().Trim());
    }

    // SUMMARY:
    // Checks a trap on an instruction fetch (jumping to address 0) still gets a message, just
    // without an instruction, since there's nothing readable there.
    [Fact]
    public void Run_FetchTrapHasNoInstruction()
    {
        int exitCode = Run("run", WriteFile("null.s", "jr r0\n"));

        Assert.Equal(ExitCodes.Trapped, exitCode);
        Assert.StartsWith("trap: NullFetch at 0x0", Errors.ToString());
        Assert.DoesNotContain(": jr", Errors.ToString());
    }

    // SUMMARY:
    // Checks the step limit gets its own message and exit code 4.
    [Fact]
    public void Run_StepLimit()
    {
        int exitCode = Run("run", WriteFile("loop.s", "loop: jmp loop\n"), "--max-steps", "1000");

        Assert.Equal(ExitCodes.StepLimit, exitCode);
        Assert.Contains("step limit (1000 steps)", Errors.ToString());
    }

    // SUMMARY:
    // Checks a program that calls frame in a loop runs to the end, since the CLI has no screen.
    [Fact]
    public void Run_FrameSyscall_KeepsRunning()
    {
        string source =
            "      li   r10, 3\n" +
            "loop: mov  r1, r10\n" +
            "      sys  2\n" +
            "      sys  16\n" +
            "      subi r10, r10, 1\n" +
            "      bnez r10, loop\n" +
            "      halt\n";

        int exitCode = Run("run", WriteFile("frames.s", source));

        Assert.Equal(0, exitCode);
        Assert.Equal("321", Io.Output);
    }

    // SUMMARY:
    // Checks the step limit counts every step across frames, not per frame.
    [Fact]
    public void Run_FrameLoop_StillHitsStepLimit()
    {
        int exitCode = Run("run", WriteFile("frames.s", "loop: sys 16\n      jmp loop\n"), "--max-steps", "1000");

        Assert.Equal(ExitCodes.StepLimit, exitCode);
        Assert.Contains("step limit (1000 steps)", Errors.ToString());
    }

    // SUMMARY:
    // Checks --trace writes one line per instruction to errors, not to the program's output.
    [Fact]
    public void Run_TraceGoesToErrors()
    {
        Assert.Equal(0, Run("run", WriteFile("two.s", "addi r1, r0, 5\nhalt\n"), "--trace"));

        Assert.Equal("0x1000  20100005  addi r1, r0, 5\n0x1004  00000000  halt\n", Errors.ToString().Replace("\r\n", "\n"));
        Assert.Equal("", Io.Output);
        Assert.Equal("", Output.ToString());
    }

    // SUMMARY:
    // Checks --mem sets the memory size: a program that reads near the top of 2M memory works
    // with --mem 2M and traps with the 1M default.
    [Fact]
    public void Run_MemOption()
    {
        string path = WriteFile("high.s", "li r1, 0x1FFFF8\nld64 r2, [r1]\nhalt\n");

        Assert.Equal(0, Run("run", path, "--mem", "2M"));
        Assert.Equal(ExitCodes.Trapped, Run("run", path));
    }

    // SUMMARY:
    // Checks bad usage gives exit code 1 and an error, without crashing.
    [Theory]
    [InlineData("run")]
    [InlineData("run", "a.s", "b.s")]
    [InlineData("run", "hello.s", "--trce")]
    [InlineData("run", "hello.s", "--mem")]
    [InlineData("run", "hello.s", "--mem", "lots")]
    [InlineData("run", "hello.s", "--mem", "3K")]
    [InlineData("run", "hello.s", "--max-steps", "0")]
    [InlineData("asm", "hello.s", "--trace")]
    [InlineData("run", "missing.s")]
    [InlineData("disasm", "missing.bin")]
    [InlineData("frob")]
    public void Run_BadUsage(params string[] args)
    {
        WriteFile("hello.s", HelloSource);
        string[] withPaths = args.Select(a => a.EndsWith(".s") || a.EndsWith(".bin") ? Path.Combine(Folder, a) : a).ToArray();

        Assert.Equal(ExitCodes.Usage, Run(withPaths));
        Assert.NotEqual("", Errors.ToString());
    }

    // SUMMARY:
    // Checks help succeeds and prints to output, and no arguments fails and prints to errors.
    [Fact]
    public void Help()
    {
        Assert.Equal(0, Run("--help"));
        Assert.Contains("stack64 run", Output.ToString());

        Assert.Equal(ExitCodes.Usage, Run());
        Assert.Contains("stack64 run", Errors.ToString());
    }

    // SUMMARY:
    // Checks memory sizes with and without K/M suffixes, and ones that aren't valid.
    [Theory]
    [InlineData("4096", true, 4096)]
    [InlineData("512K", true, 512 * 1024)]
    [InlineData("2m", true, 2 * 1024 * 1024)]
    [InlineData("0", false, 0)]
    [InlineData("-1M", false, 0)]
    [InlineData("M", false, 0)]
    [InlineData("4096M", false, 0)]
    public void TryParseSize(string text, bool valid, int expected)
    {
        Assert.Equal(valid, RunCommand.TryParseSize(text, out int size));
        Assert.Equal(expected, size);
    }
}
