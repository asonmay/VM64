namespace Stack64.Cli;

// SUMMARY:
// The CLI's exit codes, so scripts and CI can tell what happened. A program that halts
// exits with its own code instead (0 for halt, r1 for sys 0).
// - Usage: an unknown command, a bad flag, or a file that can't be read or written.
// - AssemblyErrors: the source had errors.
// - Trapped: the program trapped.
// - StepLimit: the program was still running when it hit --max-steps.
public static class ExitCodes
{
    public const int Usage = 1;
    public const int AssemblyErrors = 2;
    public const int Trapped = 3;
    public const int StepLimit = 4;
}
