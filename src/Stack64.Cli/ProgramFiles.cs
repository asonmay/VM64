using Stack64.Assembler;

namespace Stack64.Cli;

// SUMMARY:
// Reading and writing the files the commands use. Every method returns false after writing
// a clean error, so a missing file never shows up as a crash with a stack trace.
public static class ProgramFiles
{
    // SUMMARY:
    // Loads a program as bytes: a .s file is assembled first, anything else is read as a
    // flat binary. On failure, returns the exit code to use (Usage or AssemblyErrors).
    public static bool TryLoadProgram(string path, TextWriter errors, out byte[] binary, out int failureCode)
    {
        if (Path.GetExtension(path).Equals(".s", StringComparison.OrdinalIgnoreCase))
        {
            return TryAssemble(path, errors, out binary, out failureCode);
        }

        failureCode = ExitCodes.Usage;
        return TryReadBytes(path, errors, out binary);
    }

    // SUMMARY:
    // Reads and assembles a source file. Each error is written like a compiler's,
    // hello.s:12:8: error: unknown register 'r16', and the failure code is AssemblyErrors.
    public static bool TryAssemble(string path, TextWriter errors, out byte[] binary, out int failureCode)
    {
        binary = [];
        failureCode = ExitCodes.Usage;
        if (!TryReadText(path, errors, out string source))
        {
            return false;
        }

        AssemblyResult result = ProgramAssembler.Assemble(source);
        if (result.Diagnostics.Count > 0)
        {
            foreach (Diagnostic diagnostic in result.Diagnostics)
            {
                errors.WriteLine($"{path}:{diagnostic}");
            }
            failureCode = ExitCodes.AssemblyErrors;
            return false;
        }

        binary = result.Binary;
        return true;
    }

    // SUMMARY:
    // Writes a binary to a file.
    public static bool TryWriteBytes(string path, byte[] bytes, TextWriter errors)
    {
        try
        {
            File.WriteAllBytes(path, bytes);
            return true;
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            errors.WriteLine($"error: can't write '{path}': {e.Message}");
            return false;
        }
    }

    // SUMMARY:
    // Reads a whole text file.
    private static bool TryReadText(string path, TextWriter errors, out string text)
    {
        try
        {
            text = File.ReadAllText(path);
            return true;
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            errors.WriteLine($"error: can't read '{path}': {e.Message}");
            text = "";
            return false;
        }
    }

    // SUMMARY:
    // Reads a whole binary file.
    private static bool TryReadBytes(string path, TextWriter errors, out byte[] bytes)
    {
        try
        {
            bytes = File.ReadAllBytes(path);
            return true;
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            errors.WriteLine($"error: can't read '{path}': {e.Message}");
            bytes = [];
            return false;
        }
    }
}
