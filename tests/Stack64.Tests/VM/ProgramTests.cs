using Stack64.Core;
using Stack64.Core.Isa;
using Stack64.VM;
using Stack64.VM.IO;
using static Stack64.Tests.VM.TestPrograms;

namespace Stack64.Tests.VM;

// SUMMARY:
// Integration tests: whole hand-encoded programs run start to finish. Each lists its
// assembly, and every offset is (target - instruction address) / 4.
public class ProgramTests
{
    private const int Lr = MachineConstants.LinkRegister;
    private const int Sp = MachineConstants.StackPointer;

    // SUMMARY:
    // Countdown: prints 10 down to 1.
    //   0x1000        addi r10, r0, 10
    //   0x1004  loop: add  r1, r10, r0
    //   0x1008        sys  2                 (print integer)
    //   0x100C        addi r1, r0, 10        ('\n')
    //   0x1010        sys  1                 (print char)
    //   0x1014        addi r10, r10, -1
    //   0x1018        bne  r10, r0, loop     (0x1004 - 0x1018) / 4 = -5
    //   0x101C        halt
    [Fact]
    public void Run_Countdown_PrintsTenToOne()
    {
        BufferedSystemIO io = new();

        Machine machine = Run(io, [],
            I(Opcode.Addi, rd: 10, rs: 0, imm: 10),
            R(Opcode.Add, rd: 1, rs: 10, rt: 0),
            Sys(Syscall.PrintInt),
            I(Opcode.Addi, rd: 1, rs: 0, imm: '\n'),
            Sys(Syscall.PrintChar),
            I(Opcode.Addi, rd: 10, rs: 10, imm: -1),
            B(Opcode.Bne, rs: 10, rt: 0, offset: -5),
            Halt());

        Assert.Equal("10\n9\n8\n7\n6\n5\n4\n3\n2\n1\n", io.Output);
        Assert.Equal(0UL, machine.GetRegister(10));
        Assert.Equal(0x101CUL, machine.Pc);
    }

    // SUMMARY:
    // Fibonacci: prints the first 20 Fibonacci numbers.
    //   0x1000        addi r10, r0, 0
    //   0x1004        addi r11, r0, 1
    //   0x1008        addi r12, r0, 20
    //   0x100C  loop: add  r1, r10, r0
    //   0x1010        sys  2                 (print integer)
    //   0x1014        addi r1, r0, 10        ('\n')
    //   0x1018        sys  1                 (print char)
    //   0x101C        add  r7, r10, r11      (next = a + b)
    //   0x1020        add  r10, r11, r0      (a = b)
    //   0x1024        add  r11, r7, r0       (b = next)
    //   0x1028        addi r12, r12, -1
    //   0x102C        bne  r12, r0, loop     (0x100C - 0x102C) / 4 = -8
    //   0x1030        halt
    [Fact]
    public void Run_Fibonacci_PrintsFirstTwentyNumbers()
    {
        BufferedSystemIO io = new();
        string expected =
            "0\n1\n1\n2\n3\n5\n8\n13\n21\n34\n55\n89\n144\n233\n377\n610\n987\n1597\n2584\n4181\n";

        Machine machine = Run(io, [],
            I(Opcode.Addi, rd: 10, rs: 0, imm: 0),
            I(Opcode.Addi, rd: 11, rs: 0, imm: 1),
            I(Opcode.Addi, rd: 12, rs: 0, imm: 20),
            R(Opcode.Add, rd: 1, rs: 10, rt: 0),
            Sys(Syscall.PrintInt),
            I(Opcode.Addi, rd: 1, rs: 0, imm: '\n'),
            Sys(Syscall.PrintChar),
            R(Opcode.Add, rd: 7, rs: 10, rt: 11),
            R(Opcode.Add, rd: 10, rs: 11, rt: 0),
            R(Opcode.Add, rd: 11, rs: 7, rt: 0),
            I(Opcode.Addi, rd: 12, rs: 12, imm: -1),
            B(Opcode.Bne, rs: 12, rt: 0, offset: -8),
            Halt());

        Assert.Equal(expected, io.Output);
        Assert.Equal(0x1030UL, machine.Pc);
    }

    // SUMMARY:
    // Recursive factorial: prints n!, saving lr and n (in r10) on the stack.
    //   main:
    //   0x1000        addi r1, r0, n
    //   0x1004        call fact              (0x1010 - 0x1004) / 4 = 3
    //   0x1008        sys  2                 (print integer)
    //   0x100C        halt
    //   fact:
    //   0x1010        addi r7, r0, 2
    //   0x1014        blt  r1, r7, base      (0x1044 - 0x1014) / 4 = 12
    //   0x1018        addi sp, sp, -16
    //   0x101C        st64 lr, [sp+8]
    //   0x1020        st64 r10, [sp+0]
    //   0x1024        add  r10, r1, r0       (keep n)
    //   0x1028        addi r1, r1, -1
    //   0x102C        call fact              (0x1010 - 0x102C) / 4 = -7
    //   0x1030        mul  r1, r10, r1       (n * fact(n - 1))
    //   0x1034        ld64 r10, [sp+0]
    //   0x1038        ld64 lr, [sp+8]
    //   0x103C        addi sp, sp, 16
    //   0x1040        ret                    (jr lr)
    //   0x1044  base: addi r1, r0, 1
    //   0x1048        ret                    (jr lr)
    [Theory]
    [InlineData(10L, 3628800L)]
    [InlineData(5L, 120L)]
    [InlineData(1L, 1L)]
    [InlineData(0L, 1L)]
    [InlineData(20L, 2432902008176640000L)]
    public void Run_RecursiveFactorial_ReturnsNFactorial(long n, long expected)
    {
        BufferedSystemIO io = new();

        Machine machine = Run(io, [],
            I(Opcode.Addi, rd: 1, rs: 0, imm: n),
            J(Opcode.Call, offset: 3),
            Sys(Syscall.PrintInt),
            Halt(),
            I(Opcode.Addi, rd: 7, rs: 0, imm: 2),
            B(Opcode.Blt, rs: 1, rt: 7, offset: 12),
            I(Opcode.Addi, rd: Sp, rs: Sp, imm: -16),
            I(Opcode.St64, rd: Lr, rs: Sp, imm: 8),
            I(Opcode.St64, rd: 10, rs: Sp, imm: 0),
            R(Opcode.Add, rd: 10, rs: 1, rt: 0),
            I(Opcode.Addi, rd: 1, rs: 1, imm: -1),
            J(Opcode.Call, offset: -7),
            R(Opcode.Mul, rd: 1, rs: 10, rt: 1),
            I(Opcode.Ld64, rd: 10, rs: Sp, imm: 0),
            I(Opcode.Ld64, rd: Lr, rs: Sp, imm: 8),
            I(Opcode.Addi, rd: Sp, rs: Sp, imm: 16),
            R(Opcode.Jr, rd: 0, rs: Lr, rt: 0),
            I(Opcode.Addi, rd: 1, rs: 0, imm: 1),
            R(Opcode.Jr, rd: 0, rs: Lr, rt: 0));

        Assert.Equal(expected.ToString(), io.Output);
        Assert.Equal((ulong)expected, machine.GetRegister(1));
        Assert.Equal((ulong)MemorySize, machine.GetRegister(Sp));
        Assert.Equal(0UL, machine.GetRegister(10));
        Assert.Equal(0x100CUL, machine.Pc);
    }
}
