using System.Buffers.Binary;
using Stack64.Core.Isa;
using Stack64.VM;
using Stack64.VM.Traps;

namespace Stack64.Tests.VM;

// SUMMARY:
// Tests for running ALU instructions through Machine.Step: the register forms (0x1_),
// the immediate forms (0x2_), movz, movk, writes to r0, and the divide-by-zero trap.
// The math itself is covered by AluTests. These check that the machine reads the right
// fields, writes the right register, and moves pc.
public class MachineAluTests
{
    private const int TestSize = 0x4000;
    private const ulong AllOnes = 0xFFFFFFFFFFFFFFFFUL;

    // SUMMARY:
    // Makes a machine with the given instructions encoded and loaded at 0x1000.
    private static Machine MachineWith(params DecodedInstruction[] instructions)
    {
        byte[] program = new byte[instructions.Length * 4];
        for (int i = 0; i < instructions.Length; i++)
        {
            uint word = InstructionEncoder.Encode(instructions[i]);
            BinaryPrimitives.WriteUInt32LittleEndian(program.AsSpan(i * 4), word);
        }

        Machine machine = new Machine(TestSize);
        machine.LoadProgram(program);
        return machine;
    }

    // SUMMARY:
    // Checks a three-instruction program end to end: addi r1, r0, 5 then add r2, r1, r1
    // then halt leaves 10 in r2.
    [Fact]
    public void Run_AddiThenAdd_GivesTen()
    {
        Machine machine = TestPrograms.Run(
            TestPrograms.I(Opcode.Addi, rd: 1, rs: 0, imm: 5),
            TestPrograms.R(Opcode.Add, rd: 2, rs: 1, rt: 1),
            TestPrograms.Halt());

        Assert.Equal(5UL, machine.GetRegister(1));
        Assert.Equal(10UL, machine.GetRegister(2));
        Assert.True(machine.IsHalted);
        Assert.Equal(0x1008UL, machine.Pc);
    }

    // SUMMARY:
    // Checks that nop (addi r0, r0, 0) changes no register and only moves pc.
    [Fact]
    public void Nop_ChangesNothingButPc()
    {
        Machine machine = TestPrograms.Load(TestPrograms.I(Opcode.Addi, rd: 0, rs: 0, imm: 0));
        for (int r = 1; r < 16; r++)
        {
            machine.SetRegister(r, (ulong)(r * 1000));
        }

        machine.Step();

        Assert.Equal(0UL, machine.GetRegister(0));
        for (int r = 1; r < 16; r++)
        {
            Assert.Equal((ulong)(r * 1000), machine.GetRegister(r));
        }
        Assert.Equal(0x1004UL, machine.Pc);
        Assert.False(machine.IsHalted);
    }

    // SUMMARY:
    // Checks that add does rd = rs + rt, leaves the source registers alone, and moves pc
    // to the next instruction.
    [Fact]
    public void Add_PutsSumInRd_AndAdvancesPc()
    {
        Machine machine = MachineWith(new DecodedInstruction(Opcode.Add, 3, 1, 2, 0));
        machine.SetRegister(1, 40);
        machine.SetRegister(2, 2);

        machine.Step();

        Assert.Equal(42UL, machine.GetRegister(3));
        Assert.Equal(40UL, machine.GetRegister(1));
        Assert.Equal(2UL, machine.GetRegister(2));
        Assert.Equal(0x1004UL, machine.Pc);
    }

    // SUMMARY:
    // Checks that each register-form opcode runs its own ALU operation with rs as the
    // left value and rt as the right value. The values are picked so swapping the two,
    // or running a neighboring operation, gives a different answer.
    [Theory]
    [InlineData(Opcode.Add, 7UL, 3UL, 10UL)]
    [InlineData(Opcode.Sub, 7UL, 3UL, 4UL)]
    [InlineData(Opcode.Sub, 3UL, 7UL, 0xFFFFFFFFFFFFFFFCUL)]
    [InlineData(Opcode.And, 0b1100UL, 0b1010UL, 0b1000UL)]
    [InlineData(Opcode.Or, 0b1100UL, 0b1010UL, 0b1110UL)]
    [InlineData(Opcode.Xor, 0b1100UL, 0b1010UL, 0b0110UL)]
    [InlineData(Opcode.Sll, 1UL, 4UL, 16UL)]
    [InlineData(Opcode.Srl, 0x8000000000000000UL, 63UL, 1UL)]
    [InlineData(Opcode.Sra, 0x8000000000000000UL, 63UL, 0xFFFFFFFFFFFFFFFFUL)]
    [InlineData(Opcode.Slt, 0xFFFFFFFFFFFFFFFFUL, 1UL, 1UL)]
    [InlineData(Opcode.Sltu, 0xFFFFFFFFFFFFFFFFUL, 1UL, 0UL)]
    [InlineData(Opcode.Mul, 6UL, 7UL, 42UL)]
    [InlineData(Opcode.Div, 0xFFFFFFFFFFFFFFF9UL, 2UL, 0xFFFFFFFFFFFFFFFDUL)]
    [InlineData(Opcode.Divu, 0xFFFFFFFFFFFFFFF9UL, 2UL, 0x7FFFFFFFFFFFFFFCUL)]
    [InlineData(Opcode.Rem, 0xFFFFFFFFFFFFFFF9UL, 2UL, 0xFFFFFFFFFFFFFFFFUL)]
    [InlineData(Opcode.Remu, 0xFFFFFFFFFFFFFFF9UL, 2UL, 1UL)]
    public void RegisterForm_RunsItsOperation(Opcode opcode, ulong a, ulong b, ulong expected)
    {
        Machine machine = MachineWith(new DecodedInstruction(opcode, 3, 1, 2, 0));
        machine.SetRegister(1, a);
        machine.SetRegister(2, b);

        machine.Step();

        Assert.Equal(expected, machine.GetRegister(3));
    }

    // SUMMARY:
    // Checks that rd can be the same register as a source: add r1, r1, r1 doubles r1.
    [Fact]
    public void Add_WithRdSameAsSources_UsesOldValue()
    {
        Machine machine = MachineWith(new DecodedInstruction(Opcode.Add, 1, 1, 1, 0));
        machine.SetRegister(1, 21);

        machine.Step();

        Assert.Equal(42UL, machine.GetRegister(1));
    }

    // SUMMARY:
    // Checks that addi with a negative immediate subtracts, which proves the immediate
    // is sign-extended to 64 bits.
    [Fact]
    public void Addi_WithNegativeImmediate_Subtracts()
    {
        Machine machine = MachineWith(new DecodedInstruction(Opcode.Addi, 2, 1, 0, -1));
        machine.SetRegister(1, 10);

        machine.Step();

        Assert.Equal(9UL, machine.GetRegister(2));
        Assert.Equal(0x1004UL, machine.Pc);
    }

    // SUMMARY:
    // Checks that addi from r0 loads the immediate, the way li does for small values,
    // and that a negative one fills the upper bits with 1s.
    [Theory]
    [InlineData(5L, 5UL)]
    [InlineData(32767L, 32767UL)]
    [InlineData(-1L, 0xFFFFFFFFFFFFFFFFUL)]
    [InlineData(-32768L, 0xFFFFFFFFFFFF8000UL)]
    public void Addi_FromR0_LoadsSignExtendedImmediate(long imm, ulong expected)
    {
        Machine machine = MachineWith(new DecodedInstruction(Opcode.Addi, 1, 0, 0, imm));

        machine.Step();

        Assert.Equal(expected, machine.GetRegister(1));
    }

    // SUMMARY:
    // Checks that each immediate-form opcode runs its own ALU operation with rs as the
    // left value and the sign-extended immediate as the right value. andi with -1 keeps
    // every bit, xori with -1 flips every bit, and sltiu compares against the
    // sign-extended immediate as an unsigned number.
    [Theory]
    [InlineData(Opcode.Addi, 7UL, 3L, 10UL)]
    [InlineData(Opcode.Andi, 0x123456789ABCDEF0UL, -1L, 0x123456789ABCDEF0UL)]
    [InlineData(Opcode.Andi, 0x123456789ABCDEF0UL, 0xFFL, 0xF0UL)]
    [InlineData(Opcode.Ori, 0xF0UL, 0x0FL, 0xFFUL)]
    [InlineData(Opcode.Ori, 0UL, -32768L, 0xFFFFFFFFFFFF8000UL)]
    [InlineData(Opcode.Xori, 0x00000000FFFFFFFFUL, -1L, 0xFFFFFFFF00000000UL)]
    [InlineData(Opcode.Slli, 1UL, 4L, 16UL)]
    [InlineData(Opcode.Slli, 1UL, 63L, 0x8000000000000000UL)]
    [InlineData(Opcode.Srli, 0x8000000000000000UL, 63L, 1UL)]
    [InlineData(Opcode.Srai, 0x8000000000000000UL, 63L, 0xFFFFFFFFFFFFFFFFUL)]
    [InlineData(Opcode.Slti, 0xFFFFFFFFFFFFFFFEUL, -1L, 1UL)]
    [InlineData(Opcode.Slti, 5UL, -1L, 0UL)]
    [InlineData(Opcode.Sltiu, 5UL, -1L, 1UL)]
    [InlineData(Opcode.Sltiu, 5UL, 3L, 0UL)]
    public void ImmediateForm_RunsItsOperation(Opcode opcode, ulong a, long imm, ulong expected)
    {
        Machine machine = MachineWith(new DecodedInstruction(opcode, 2, 1, 0, imm));
        machine.SetRegister(1, a);

        machine.Step();

        Assert.Equal(expected, machine.GetRegister(2));
    }

    // SUMMARY:
    // Checks that an instruction whose rd is r0 still runs and moves pc, but r0 stays 0.
    [Theory]
    [InlineData(Opcode.Add)]
    [InlineData(Opcode.Addi)]
    [InlineData(Opcode.Movz)]
    [InlineData(Opcode.Movk)]
    public void WriteToR0_IsIgnored(Opcode opcode)
    {
        DecodedInstruction instruction = opcode == Opcode.Add
            ? new DecodedInstruction(opcode, 0, 1, 1, 0)
            : new DecodedInstruction(opcode, 0, 1, 0, 123);
        Machine machine = MachineWith(instruction);
        machine.SetRegister(1, 99);

        machine.Step();

        Assert.Equal(0UL, machine.GetRegister(0));
        Assert.Equal(0x1004UL, machine.Pc);
    }

    // SUMMARY:
    // Checks that movz puts the immediate at each of the four shift positions and zeroes
    // every other bit, even when the register held all 1s before.
    [Theory]
    [InlineData(0, 0x000000000000ABCDUL)]
    [InlineData(1, 0x00000000ABCD0000UL)]
    [InlineData(2, 0x0000ABCD00000000UL)]
    [InlineData(3, 0xABCD000000000000UL)]
    public void Movz_PlacesImmediateAndClearsOtherBits(int shiftField, ulong expected)
    {
        Machine machine = MachineWith(new DecodedInstruction(Opcode.Movz, 1, shiftField, 0, 0xABCD));
        machine.SetRegister(1, AllOnes);

        machine.Step();

        Assert.Equal(expected, machine.GetRegister(1));
        Assert.Equal(0x1004UL, machine.Pc);
    }

    // SUMMARY:
    // Checks that movz treats its immediate as unsigned: 0xFFFF loads as 65535, not -1.
    [Fact]
    public void Movz_ImmediateIsNotSignExtended()
    {
        Machine machine = MachineWith(new DecodedInstruction(Opcode.Movz, 1, 0, 0, 0xFFFF));

        machine.Step();

        Assert.Equal(0xFFFFUL, machine.GetRegister(1));
    }

    // SUMMARY:
    // Checks that movz does not read the register whose number matches the shift field.
    // The shift field is 1 here, and r1 holds a value that must not affect the result.
    [Fact]
    public void Movz_ShiftFieldIsNotReadAsARegister()
    {
        Machine machine = MachineWith(new DecodedInstruction(Opcode.Movz, 2, 1, 0, 1));
        machine.SetRegister(1, 0x7777);

        machine.Step();

        Assert.Equal(0x10000UL, machine.GetRegister(2));
        Assert.Equal(0x7777UL, machine.GetRegister(1));
    }

    // SUMMARY:
    // Checks that movk replaces only the 16 bits at its shift position. Starting from all
    // 1s, only that piece changes.
    [Theory]
    [InlineData(0, 0xFFFFFFFFFFFF1234UL)]
    [InlineData(1, 0xFFFFFFFF1234FFFFUL)]
    [InlineData(2, 0xFFFF1234FFFFFFFFUL)]
    [InlineData(3, 0x1234FFFFFFFFFFFFUL)]
    public void Movk_ReplacesOnlyItsSixteenBits(int shiftField, ulong expected)
    {
        Machine machine = MachineWith(new DecodedInstruction(Opcode.Movk, 1, shiftField, 0, 0x1234));
        machine.SetRegister(1, AllOnes);

        machine.Step();

        Assert.Equal(expected, machine.GetRegister(1));
        Assert.Equal(0x1004UL, machine.Pc);
    }

    // SUMMARY:
    // Checks that movk with an immediate of 0 clears its 16 bits and keeps the rest.
    [Fact]
    public void Movk_WithZeroImmediate_ClearsItsSixteenBits()
    {
        Machine machine = MachineWith(new DecodedInstruction(Opcode.Movk, 1, 1, 0, 0));
        machine.SetRegister(1, 0x1111222233334444UL);

        machine.Step();

        Assert.Equal(0x1111222200004444UL, machine.GetRegister(1));
    }

    // SUMMARY:
    // Checks that one movz followed by three movk builds a full 64-bit constant, which
    // is how the li pseudo-instruction loads large values.
    [Fact]
    public void MovzThenThreeMovk_BuildsFull64BitConstant()
    {
        Machine machine = MachineWith(
            new DecodedInstruction(Opcode.Movz, 1, 0, 0, 0xDEF0),
            new DecodedInstruction(Opcode.Movk, 1, 1, 0, 0x9ABC),
            new DecodedInstruction(Opcode.Movk, 1, 2, 0, 0x5678),
            new DecodedInstruction(Opcode.Movk, 1, 3, 0, 0x1234));
        machine.SetRegister(1, AllOnes);

        RunResult result = machine.Run(100);

        Assert.Equal(StopReason.Halted, result.Reason);
        Assert.Equal(5L, result.Steps);
        Assert.Equal(0x123456789ABCDEF0UL, machine.GetRegister(1));
    }

    // SUMMARY:
    // Checks that a small program runs its instructions in order, each one seeing the
    // results of the ones before it: (5 + 7) * 4 - 6 = 42.
    [Fact]
    public void Run_SmallProgram_ComputesExpectedResult()
    {
        Machine machine = MachineWith(
            new DecodedInstruction(Opcode.Addi, 1, 0, 0, 5),
            new DecodedInstruction(Opcode.Addi, 2, 0, 0, 7),
            new DecodedInstruction(Opcode.Add, 3, 1, 2, 0),
            new DecodedInstruction(Opcode.Slli, 3, 3, 0, 2),
            new DecodedInstruction(Opcode.Addi, 3, 3, 0, -6));

        RunResult result = machine.Run(100);

        Assert.Equal(StopReason.Halted, result.Reason);
        Assert.Equal(6L, result.Steps);
        Assert.Equal(42UL, machine.GetRegister(3));
    }

    // SUMMARY:
    // Checks that dividing by zero through Step throws a DivideByZero trap with the pc
    // of the instruction, leaves pc on it, and does not change rd.
    [Theory]
    [InlineData(Opcode.Div)]
    [InlineData(Opcode.Divu)]
    [InlineData(Opcode.Rem)]
    [InlineData(Opcode.Remu)]
    public void DivideByZero_ThrowsTrapWithPc_AndLeavesRdAlone(Opcode opcode)
    {
        Machine machine = MachineWith(
            new DecodedInstruction(Opcode.Addi, 1, 0, 0, 10),
            new DecodedInstruction(opcode, 3, 1, 2, 0));
        machine.SetRegister(3, 77);
        machine.Step();

        VmTrapException trap = Assert.Throws<VmTrapException>(() => machine.Step());

        Assert.Equal(TrapType.DivideByZero, trap.Type);
        Assert.Equal(0x1004UL, trap.Pc);
        Assert.Null(trap.Address);
        Assert.Equal(0x1004UL, machine.Pc);
        Assert.Equal(77UL, machine.GetRegister(3));
    }

    // SUMMARY:
    // Checks that Run reports a divide by zero as a Trapped result, counting only the
    // instructions that finished before it.
    [Fact]
    public void Run_DivideByZero_StopsWithTrap()
    {
        Machine machine = MachineWith(
            new DecodedInstruction(Opcode.Addi, 1, 0, 0, 10),
            new DecodedInstruction(Opcode.Div, 3, 1, 0, 0));

        RunResult result = machine.Run(100);

        Assert.Equal(StopReason.Trapped, result.Reason);
        Assert.Equal(1L, result.Steps);
        Assert.NotNull(result.Trap);
        Assert.Equal(TrapType.DivideByZero, result.Trap.Type);
        Assert.Equal(0x1004UL, result.Trap.Pc);
    }
}
