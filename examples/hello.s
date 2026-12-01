// Prints "Hello, world!" and a newline, then stops.
//
// Run it with:
//   dotnet run --project src/Stack64.Cli -- run examples/hello.s
//
// Shows: a string in data, loading its address with li, and sys 4 (print string).

main:
    // sys 4 prints r2 bytes starting at the address in r1.
    li   r1, message        // r1 = address of the string (li works with labels)
    li   r2, 14             // r2 = length in bytes
    sys  4
    halt

// Data goes after the code, so the program never runs into it.
message:
    .ascii "Hello, world!\n"
