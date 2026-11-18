namespace Stack64.VM;

// SUMMARY:
// Why Machine.Run stopped.
//   Halted:    the program ran halt (or exited), which is the normal way to finish
//   Trapped:   an instruction trapped (see docs/isa.md §6)
//   StepLimit: the program was still running when it used up its allowed steps
public enum StopReason
{
    Halted,
    Trapped,
    StepLimit
}
