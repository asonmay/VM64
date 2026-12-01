// Counts down from 10 to 1, one number per line, then prints "Liftoff!".
//
// Run it with:
//   dotnet run --project src/Stack64.Cli -- run examples/countdown.s
//
// Shows: a simple loop, sys 2 (print integer), and sys 1 (print character).

main:
    li   r10, 10            // r10 = the counter

loop:
    // Print the counter and a newline.
    mov  r1, r10
    sys  2
    li   r1, '\n'
    sys  1

    // Count down and loop until the counter reaches 0.
    subi r10, r10, 1
    bnez r10, loop

    li   r1, liftoff
    li   r2, 9
    sys  4
    halt

liftoff:
    .ascii "Liftoff!\n"
