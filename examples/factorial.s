// Prints n! for n = 0 to 12, using a recursive function.
//
// Run it with:
//   dotnet run --project src/Stack64.Cli -- run examples/factorial.s
//
// Shows: recursion, the stack, and the calling convention (docs/calling-convention.md):
//   - the argument and the return value are in r1
//   - r10 is callee-saved: a function that uses it saves it first and restores it before
//     returning, so the caller can count on it surviving a call
//   - a function that calls another saves lr, because call overwrites it
//   - sp stays a multiple of 16

main:
    li   r10, 0             // r10 = n. fact saves and restores r10, so this survives each call.

main_loop:
    // Print "n! = ".
    mov  r1, r10
    sys  2
    li   r1, equals
    li   r2, 4
    sys  4

    // Print fact(n) and a newline.
    mov  r1, r10
    call fact
    sys  2
    li   r1, '\n'
    sys  1

    // Next n, up to 12. (Registers are 64-bit, so this works up to 20! before overflowing.)
    addi r10, r10, 1
    li   r7, 13
    bne  r10, r7, main_loop
    halt

// fact(r1 = n) -> r1 = n!
fact:
    // Make a 16-byte stack frame and save lr and r10 in it.
    addi sp, sp, -16
    st64 lr, [sp+8]
    st64 r10, [sp+0]

    mov  r10, r1            // keep n in r10, so it's still there after the recursive call
    li   r1, 1              // fact(0) = 1
    beqz r10, fact_done

    subi r1, r10, 1         // r1 = fact(n - 1)
    call fact
    mul  r1, r1, r10        // r1 = n * fact(n - 1)

fact_done:
    // Restore what we saved, free the frame, and return.
    ld64 r10, [sp+0]
    ld64 lr, [sp+8]
    addi sp, sp, 16
    ret

equals:
    .ascii "! = "
