// Reads text and prints it back in uppercase, until the input ends.
//
// Run it with (type some text, then Ctrl+D to end the input):
//   dotnet run --project src/Stack64.Cli -- run examples/echo.s
// or pipe text in:
//   echo "hello there" | dotnet run --project src/Stack64.Cli -- run examples/echo.s
//
// Shows: sys 3 (read character), and comparing characters.

loop:
    sys  3                  // r1 = next character, or -1 at the end of the input
    blt  r1, r0, done       // -1 is negative, so this stops at the end

    // Lowercase letters 'a' to 'z' become 'A' to 'Z' (32 lower in ASCII).
    li   r7, 'a'
    blt  r1, r7, print
    li   r7, 'z'
    bgt  r1, r7, print
    subi r1, r1, 32

print:
    sys  1
    jmp  loop

done:
    halt
