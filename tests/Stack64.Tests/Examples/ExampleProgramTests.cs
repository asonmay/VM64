using Stack64.Cli;
using Stack64.VM.IO;

namespace Stack64.Tests.Examples;

// SUMMARY:
// Golden tests for the demo programs: every examples/*.s file is run through the CLI and its
// output must match the .expected file next to it. A .input file, if there is one, is fed in
// as the program's input. A new example is tested automatically once it has a .expected file.
public class ExampleProgramTests
{
    // SUMMARY:
    // Finds the repo's examples folder by walking up from the test's build folder until it
    // finds Stack64.slnx.
    private static string ExamplesFolder()
    {
        DirectoryInfo? folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder != null && !File.Exists(Path.Combine(folder.FullName, "Stack64.slnx")))
        {
            folder = folder.Parent;
        }
        Assert.NotNull(folder);
        return Path.Combine(folder.FullName, "examples");
    }

    // SUMMARY:
    // The name of every example program, like "hello" for examples/hello.s.
    public static IEnumerable<object[]> ExampleNames()
    {
        foreach (string path in Directory.GetFiles(ExamplesFolder(), "*.s").Order())
        {
            yield return [Path.GetFileNameWithoutExtension(path)];
        }
    }

    // SUMMARY:
    // Runs one example and compares its output with its .expected file. Line endings are
    // normalized so the test also passes on Windows checkouts.
    [Theory]
    [MemberData(nameof(ExampleNames))]
    public void Example_MatchesExpectedOutput(string name)
    {
        string folder = ExamplesFolder();
        string expectedPath = Path.Combine(folder, name + ".expected");
        string inputPath = Path.Combine(folder, name + ".input");
        Assert.True(File.Exists(expectedPath), $"examples/{name}.s has no {name}.expected file");

        string input = File.Exists(inputPath) ? File.ReadAllText(inputPath) : "";
        BufferedSystemIO io = new BufferedSystemIO(input);
        StringWriter errors = new StringWriter();

        int exitCode = CommandLine.Run(["run", Path.Combine(folder, name + ".s")], new StringWriter(), errors, io);

        Assert.Equal("", errors.ToString());
        Assert.Equal(0, exitCode);
        Assert.Equal(File.ReadAllText(expectedPath).Replace("\r\n", "\n"), io.Output.Replace("\r\n", "\n"));
    }
}
