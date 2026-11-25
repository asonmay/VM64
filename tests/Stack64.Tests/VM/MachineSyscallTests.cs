using System.Text;

using Stack64.Core.Isa;
using Stack64.VM;
using Stack64.VM.IO;
using Stack64.VM.Traps;
using static Stack64.Tests.VM.TestPrograms;

namespace Stack64.Tests.VM;

// SUMMARY:
// Tests for running sys through the machine (see docs/isa.md §7): exit and its exit code,
// printing characters, integers, and strings, reading input, and the traps for an unknown
// service number and a bad string pointer. Each test gives the machine a BufferedSystemIO
// so it can check exactly what was printed.
public class MachineSyscallTests
{
    // SUMMARY:
    // Checks the whole point of the task: a string stored after the code, printed with
    // sys 4, comes out as "Hello, World!".
    //   0x1000  addi r1, r0, 0x1010   (address of the string)
    //   0x1004  addi r2, r0, 13       (its length)
    //   0x1008  sys 4
    //   0x100C  halt
    //   0x1010  "Hello, World!"
    [Fact]
    public void Run_HelloWorld_PrintsTheString()
    {
        BufferedSystemIO io = new BufferedSystemIO();
        byte[] text = Encoding.ASCII.GetBytes("Hello, World!");

        Run(io, text,
            I(Opcode.Addi, rd: 1, rs: 0, imm: (long)DataAddress(4)),
            I(Opcode.Addi, rd: 2, rs: 0, imm: text.Length),
            Sys(Syscall.PrintString),
            Halt());

        Assert.Equal("Hello, World!", io.Output);
    }

    // SUMMARY:
    // Checks that print integer treats r1 as signed, so negative numbers print with a minus
    // sign instead of as a huge unsigned value.
    [Theory]
    [InlineData(-42L, "-42")]
    [InlineData(0L, "0")]
    [InlineData(1234L, "1234")]
    [InlineData(-1L, "-1")]
    public void Run_PrintInt_PrintsSignedDecimal(long value, string expected)
    {
        BufferedSystemIO io = new BufferedSystemIO();

        Run(io, [],
            I(Opcode.Addi, rd: 1, rs: 0, imm: value),
            Sys(Syscall.PrintInt),
            Halt());

        Assert.Equal(expected, io.Output);
    }

    // SUMMARY:
    // Checks print integer at the extremes of a 64-bit signed value, which addi can't make,
    // so the register is set directly.
    [Theory]
    [InlineData(long.MinValue, "-9223372036854775808")]
    [InlineData(long.MaxValue, "9223372036854775807")]
    public void PrintInt_AtExtremes_PrintsFullValue(long value, string expected)
    {
        BufferedSystemIO io = new BufferedSystemIO();
        Machine machine = Load(io, [], Sys(Syscall.PrintInt));
        machine.SetRegister(1, (ulong)value);

        machine.Step();

        Assert.Equal(expected, io.Output);
    }

    // SUMMARY:
    // Checks that print char prints only the low 8 bits of r1: 0x141 has 0x41 ('A') in
    // its low byte.
    [Theory]
    [InlineData(0x41L, "A")]
    [InlineData(0x141L, "A")]
    [InlineData(0x0AL, "\n")]
    public void Run_PrintChar_PrintsLowByte(long value, string expected)
    {
        BufferedSystemIO io = new BufferedSystemIO();

        Run(io, [],
            I(Opcode.Addi, rd: 1, rs: 0, imm: value),
            Sys(Syscall.PrintChar),
            Halt());

        Assert.Equal(expected, io.Output);
    }

    // SUMMARY:
    // Checks that several system calls in a row add to the same output in order.
    [Fact]
    public void Run_SeveralPrints_AppendInOrder()
    {
        BufferedSystemIO io = new BufferedSystemIO();

        Run(io, [],
            I(Opcode.Addi, rd: 1, rs: 0, imm: 'x'),
            Sys(Syscall.PrintChar),
            I(Opcode.Addi, rd: 1, rs: 0, imm: -7),
            Sys(Syscall.PrintInt),
            I(Opcode.Addi, rd: 1, rs: 0, imm: '!'),
            Sys(Syscall.PrintChar),
            Halt());

        Assert.Equal("x-7!", io.Output);
    }

    // SUMMARY:
    // Checks that exit stops the run as Halted with r1 as the exit code, that the
    // instruction after it never runs, and that pc stays on the sys like it does for halt.
    [Fact]
    public void Run_Exit_HaltsWithExitCode()
    {
        Machine machine = Load(
            I(Opcode.Addi, rd: 1, rs: 0, imm: 3),
            Sys(Syscall.Exit),
            I(Opcode.Addi, rd: 2, rs: 0, imm: 99));

        RunResult result = machine.Run(StepLimit);

        Assert.Equal(StopReason.Halted, result.Reason);
        Assert.Equal(3L, result.ExitCode);
        Assert.Equal(3L, machine.ExitCode);
        Assert.Equal(2L, result.Steps);
        Assert.True(machine.IsHalted);
        Assert.Equal(0x1004UL, machine.Pc);
        Assert.Equal(0UL, machine.GetRegister(2));
    }

    // SUMMARY:
    // Checks that the exit code is read as signed, so exit with r1 = -1 reports -1.
    [Fact]
    public void Run_ExitWithNegativeCode_ReportsNegative()
    {
        Machine machine = Load(
            I(Opcode.Addi, rd: 1, rs: 0, imm: -1),
            Sys(Syscall.Exit));

        RunResult result = machine.Run(StepLimit);

        Assert.Equal(-1L, result.ExitCode);
    }

    // SUMMARY:
    // Checks read char with input "ab": the first two reads return 'a' and 'b', and the
    // third returns -1, which is all ones in the register.
    //   0x1000  sys 3
    //   0x1004  addi r3, r1, 0
    //   0x1008  sys 3
    //   0x100C  addi r4, r1, 0
    //   0x1010  sys 3
    //   0x1014  halt
    [Fact]
    public void Run_ReadChar_ReturnsEachCharThenMinusOne()
    {
        BufferedSystemIO io = new BufferedSystemIO("ab");

        Machine machine = Run(io, [],
            Sys(Syscall.ReadChar),
            I(Opcode.Addi, rd: 3, rs: 1, imm: 0),
            Sys(Syscall.ReadChar),
            I(Opcode.Addi, rd: 4, rs: 1, imm: 0),
            Sys(Syscall.ReadChar),
            Halt());

        Assert.Equal((ulong)'a', machine.GetRegister(3));
        Assert.Equal((ulong)'b', machine.GetRegister(4));
        Assert.Equal(ulong.MaxValue, machine.GetRegister(1));
    }

    // SUMMARY:
    // Checks a program that echoes its input: it reads characters and prints each one until
    // read char returns -1.
    //   0x1000  addi r2, r0, -1
    //   0x1004  loop: sys 3
    //   0x1008  beq r1, r2, done
    //   0x100C  sys 1
    //   0x1010  jmp loop
    //   0x1014  done: halt
    [Fact]
    public void Run_EchoProgram_CopiesInputToOutput()
    {
        BufferedSystemIO io = new BufferedSystemIO("echo me");

        Run(io, [],
            I(Opcode.Addi, rd: 2, rs: 0, imm: -1),
            Sys(Syscall.ReadChar),
            B(Opcode.Beq, rs: 1, rt: 2, offset: 3),
            Sys(Syscall.PrintChar),
            J(Opcode.Jmp, offset: -3),
            Halt());

        Assert.Equal("echo me", io.Output);
    }

    // SUMMARY:
    // Checks that a service number with nothing assigned throws an UnknownSyscall trap with
    // pc on the sys and no address. 5 is the first unassigned number, and 16 is in the
    // range the spec sets aside for display calls later.
    [Theory]
    [InlineData(5L)]
    [InlineData(16L)]
    [InlineData(99L)]
    [InlineData(0xFFFFL)]
    public void Sys_UnknownService_Traps(long service)
    {
        Machine machine = Load(new DecodedInstruction(Opcode.Sys, 0, 0, 0, service));

        VmTrapException trap = Assert.Throws<VmTrapException>(() => machine.Step());

        Assert.Equal(TrapType.UnknownSyscall, trap.Type);
        Assert.Equal(0x1000UL, trap.Pc);
        Assert.Null(trap.Address);
        Assert.Equal(0x1000UL, machine.Pc);
        Assert.False(machine.IsHalted);
    }

    // SUMMARY:
    // Checks that print string with a pointer into the null page traps with NullAccess,
    // because the bytes are read through Memory like any load, and prints nothing.
    [Fact]
    public void PrintString_PointerInNullPage_TrapsAndPrintsNothing()
    {
        BufferedSystemIO io = new BufferedSystemIO();
        Machine machine = Load(io, [], Sys(Syscall.PrintString));
        machine.SetRegister(1, 0x10);
        machine.SetRegister(2, 5);

        VmTrapException trap = Assert.Throws<VmTrapException>(() => machine.Step());

        Assert.Equal(TrapType.NullAccess, trap.Type);
        Assert.Equal(0x1000UL, trap.Pc);
        Assert.Equal(0x10UL, trap.Address);
        Assert.Equal("", io.Output);
    }

    // SUMMARY:
    // Checks a string that starts inside memory but runs past the end. It traps with
    // OutOfBounds at the first byte outside memory, and nothing is printed, not even the
    // bytes that were inside.
    [Fact]
    public void PrintString_RunsPastEndOfMemory_TrapsAndPrintsNothing()
    {
        BufferedSystemIO io = new BufferedSystemIO();
        Machine machine = Load(io, [], Sys(Syscall.PrintString));
        machine.SetRegister(1, MemorySize - 2);
        machine.SetRegister(2, 5);

        VmTrapException trap = Assert.Throws<VmTrapException>(() => machine.Step());

        Assert.Equal(TrapType.OutOfBounds, trap.Type);
        Assert.Equal((ulong)MemorySize, trap.Address);
        Assert.Equal("", io.Output);
    }

    // SUMMARY:
    // Checks that print string with a length of 0 prints nothing and doesn't trap.
    [Fact]
    public void PrintString_LengthZero_PrintsNothing()
    {
        BufferedSystemIO io = new BufferedSystemIO();
        Machine machine = Load(io, [], Sys(Syscall.PrintString));
        machine.SetRegister(1, 0x2000);
        machine.SetRegister(2, 0);

        machine.Step();

        Assert.Equal("", io.Output);
        Assert.Equal(0x1004UL, machine.Pc);
    }

    // SUMMARY:
    // Checks that a machine made without an io still runs system calls, using its default
    // BufferedSystemIO, so programs that print work in tests that don't care about output.
    [Fact]
    public void Machine_WithoutIo_UsesBufferedDefault()
    {
        Machine machine = Run(
            I(Opcode.Addi, rd: 1, rs: 0, imm: 'A'),
            Sys(Syscall.PrintChar),
            Halt());

        BufferedSystemIO io = Assert.IsType<BufferedSystemIO>(machine.IO);
        Assert.Equal("A", io.Output);
    }
}