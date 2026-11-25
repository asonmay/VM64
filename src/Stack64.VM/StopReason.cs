namespace Stack64.VM;

// SUMMARY:
// Why Machine.Run stopped.
public enum StopReason
{
    Halted,
    Trapped,
    StepLimit
}
