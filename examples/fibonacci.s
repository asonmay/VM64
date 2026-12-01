// Prints the first 20 Fibonacci numbers, one per line, then stops.
//
// Run it with:
//   dotnet run --project src/Stack64.Cli -- run examples/fibonacci.s
//
// Registers:
//   r10 = a (the current number)
//   r11 = b (the next number)
//   r12 = how many numbers are left to print

main:
    li   r10, 0             // a = 0
    li   r11, 1             // b = 1
    li   r12, 20            // print 20 numbers

loop:
    mov  r1, r10            // sys 2 prints the integer in r1
    sys  2
    li   r1, '\n'           // sys 1 prints the character in r1
    sys  1

    add  r7, r10, r11       // next = a + b
    mov  r10, r11           // a = b
    mov  r11, r7            // b = next

    subi r12, r12, 1        // one fewer left
    bnez r12, loop          // keep going until none are left

    halt
