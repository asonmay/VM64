# Stack64

Stack64 is a 64-bit virtual machine with its own instruction set, assembler, disassembler, command-line tools, and a browser-based emulator, all built from scratch in C#. It's the first layer of a full computing stack I'm building: **my language → compiler → assembler → VM → OS**.

![The Stack64 web emulator running pong, paused mid-game with the disassembly and registers showing](docs/images/web-ui.png)

## What's in it

- **An ISA I designed:** 49 instructions, 16 registers, fixed 32-bit encoding, little-endian, compare-and-branch, link-register calls. Spec in [`docs/isa.md`](docs/isa.md).
- **A VM** that runs it with a trapping null page, traps for bad instructions and memory errors, system calls, and a memory-mapped screen.
- **An assembler** with labels, data directives, pseudo-instructions, and error messages with line and column numbers.
- **A disassembler** whose output can be assembled again into exactly the same bytes (checked by round-trip tests).
- **A CLI** (`stack64 asm | run | disasm`) with an instruction trace.
- **A web emulator** (Blazor WebAssembly, runs entirely in the browser): editor, machine code and disassembly views, step-by-step debugging with breakpoints, registers, memory viewer, a 128×128 screen, and keyboard input.
- **Example programs**, including games written in Stack64 assembly: pong, snake, and a brick-breaker.

## Hello, world

```
main:
    li   r1, message        // r1 = address of the string
    li   r2, 14             // r2 = length in bytes
    sys  4                  // system call 4: print string
    halt

message:
    .ascii "Hello, world!\n"
```

```
$ dotnet run --project src/Stack64.Cli -- run examples/hello.s
Hello, world!
```

What the assembler turned it into (`li` with a label becomes two instructions, `movz` + `movk`):

```
$ dotnet run --project src/Stack64.Cli -- disasm examples/hello.s
0x1000  2E101014  movz r1, 0x1014, 0
0x1004  2F110000  movk r1, 0x0, 16
0x1008  2020000E  addi r2, r0, 14
0x100C  01000004  sys 4
0x1010  00000000  halt
0x1014  6C6C6548  .word 0x6C6C6548
...
```

## Quickstart

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```
git clone https://github.com/asonmay/Stack64.git
cd Stack64
dotnet build
dotnet test
```

**Run the web emulator**, then open the URL it prints (http://localhost:5075):

```
dotnet run --project src/Stack64.Web
```

Pick an example, press **Run**, and play. Games read the keyboard while the screen has focus.

**Use the command line:**

```
dotnet run --project src/Stack64.Cli -- run examples/factorial.s          # assemble and run
dotnet run --project src/Stack64.Cli -- run examples/hello.s --trace      # print every instruction as it runs
dotnet run --project src/Stack64.Cli -- asm examples/hello.s -o hello.bin # assemble to a flat binary
dotnet run --project src/Stack64.Cli -- run hello.bin                     # run the binary
dotnet run --project src/Stack64.Cli -- disasm hello.bin                  # disassemble it
```

## How it's built

```
                Stack64.Core
     (opcodes, encoder/decoder, constants)
           ▲                    ▲
      Stack64.VM         Stack64.Assembler
  (CPU, memory, traps,    (lexer → parser → two passes,
   syscalls, screen)       directives, disassembler)
           ▲                    ▲
           ├────────────────────┤
     Stack64.Cli           Stack64.Web
  (asm / run / disasm)  (Blazor WebAssembly emulator)
```

## Docs

- [`docs/isa.md`](docs/isa.md): the instruction set: registers, encoding, every instruction, traps, system calls, memory, and devices
- [`docs/assembly.md`](docs/assembly.md): assembly syntax, directives, and pseudo-instructions
- [`docs/calling-convention.md`](docs/calling-convention.md): how functions pass arguments and share registers

## Tools used

**[Claude Code](https://claude.com/claude-code)** was the main tool I used to build Stack64. I used it for:

- **Making tests:** writing the xUnit tests
- **UI:** building the Blazor WebAssembly UI
- **Teaching concepts:** explaining ideas like instruction encoding and two-pass assembly before I built them
- **Reviewing code:** checking my code for bugs, readability, and consistency with the ISA spec
