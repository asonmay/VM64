using Stack64.VM.Traps;

namespace Stack64.VM;

// SUMMARY:
// What Machine.Run returns: why it stopped, how many steps ran, the exit code, and the
// trap if there was one.
public class RunResult
{
    public StopReason Reason { get; }
    public long Steps { get; }
    public long ExitCode { get; }
    public VmTrapException? Trap { get; }

    // SUMMARY:
    // Creates a run result.
    public RunResult(StopReason reason, long steps, long exitCode, VmTrapException? trap)
    {
        Reason = reason;
        Steps = steps;
        ExitCode = exitCode;
        Trap = trap;
    }
}
