namespace Stack64.Core.Isa;

// SUMMARY:
// The service numbers for sys (see docs/isa.md §7). Arguments go in r1 and r2, and the
// result comes back in r1.
public enum Syscall
{
    Exit = 0,
    PrintChar = 1,
    PrintInt = 2,
    ReadChar = 3,
    PrintString = 4,
    Frame = 16,
    PollChar = 17
}
