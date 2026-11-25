using System.Text;

using Stack64.Core.Isa;
using Stack64.VM;
using Stack64.VM.IO;
using Stack64.VM.Traps;
using static Stack64.Tests.VM.TestPrograms;

namespace Stack64.Tests.VM;

// SUMMARY:
// Tests for running sys through the machine.
public class MachineSyscallTests
{
    // SUMMARY:
    // Checks that hello world prints with sys 4.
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
    // Checks that print integer prints signed values.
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
    // Checks that print integer handles the 64-bit extremes.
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
    // Checks that print char prints only the low byte.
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
    // Checks that several prints append in order.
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
    // Checks that exit halts with r1 as the exit code.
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
    // Checks that a negative exit code is reported as negative.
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
    // Checks that read char returns each character, then -1.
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
    // Checks a program that echoes its input.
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
    // Checks that an unassigned service number traps.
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
    // Checks that print string with a null pointer traps and prints nothing.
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
    // Checks that a string running past memory traps and prints nothing.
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
    // Checks that print string with length 0 prints nothing.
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
    // Checks that a machine without an io uses a BufferedSystemIO.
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