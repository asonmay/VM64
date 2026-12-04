namespace VM64.Runtime;

// SUMMARY:
// Why Machine.Run stopped. Yielded and WaitingForInput are pauses: calling Run again
// continues the program.
public enum StopReason
{
    Halted,
    Trapped,
    StepLimit,
    Yielded,
    WaitingForInput
}
