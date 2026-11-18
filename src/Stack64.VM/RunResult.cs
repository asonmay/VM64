using Stack64.VM.Traps;

namespace Stack64.VM;

// SUMMARY:
// What happened during one call to Machine.Run. Run returns this instead of throwing,
// so the caller can check how the program ended without a try/catch.
//   Reason:   why the run stopped
//   Steps:    how many instructions ran
//   ExitCode: the value the program exited with
//   Trap:     the trap that stopped the run, or null unless Reason is Trapped
public class RunResult
{
    public StopReason Reason { get; }
    public long Steps { get; }
    public long ExitCode { get; }
    public VmTrapException? Trap { get; }

    // SUMMARY:
    // Creates a run result. Pass null for trap unless the reason is Trapped.
    public RunResult(StopReason reason, long steps, long exitCode, VmTrapException? trap)
    {
        Reason = reason;
        Steps = steps;
        ExitCode = exitCode;
        Trap = trap;
    }
}
