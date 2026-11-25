namespace Stack64.Core.Isa;

// SUMMARY:
// The services a program can ask for with sys imm, where imm is the service number
// (see docs/isa.md §7). Arguments go in r1 and r2, and a result comes back in r1.
// The numbers are written out so they always match the spec table. Any other number
// is unassigned and traps with UnknownSyscall.
//   Exit:        stop the machine with exit code r1
//   PrintChar:   print the low 8 bits of r1 as a character
//   PrintInt:    print r1 as a signed 64-bit decimal number
//   ReadChar:    set r1 to the next input character, or -1 at the end of input
//   PrintString: print r2 bytes starting at address r1
public enum Syscall
{
    Exit = 0,
    PrintChar = 1,
    PrintInt = 2,
    ReadChar = 3,
    PrintString = 4
}