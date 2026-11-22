using System.Buffers.Binary;
using Stack64.Core.Isa;
using Stack64.VM;

namespace Stack64.Tests.VM;

// SUMMARY:
// Builds small machine-code programs for VM tests, so a test can list instructions by
// name instead of writing raw hex words. It stands in for the assembler until one exists.
//   R, I, B, J, Halt: make one instruction each
//   Load:       puts instructions in a new machine without running them
//   Run:        loads them, runs to halt, and returns the machine
// A test file can add "using static Stack64.Tests.VM.TestPrograms;" to call these
// without the class name.
public static class TestPrograms
{
    public const int MemorySize = 0x4000;
    public const long StepLimit = 10_000;

    // SUMMARY:
    // Makes a register-form instruction: opcode rd, rs, rt (like add r3, r1, r2).
    public static DecodedInstruction R(Opcode opcode, int rd, int rs, int rt)
    {
        return new DecodedInstruction(opcode, rd, rs, rt, 0);
    }

    // SUMMARY:
    // Makes an immediate-form instruction: opcode rd, rs, imm (like addi r1, r0, 5).
    // For movz and movk, rs is the shift field (0 to 3), not a register.
    public static DecodedInstruction I(Opcode opcode, int rd, int rs, long imm)
    {
        return new DecodedInstruction(opcode, rd, rs, 0, imm);
    }

    // SUMMARY:
    // Makes a branch instruction: opcode rs, rt, offset (like bne r1, r0, -2).
    // The offset counts instructions from the branch itself, so 0 is the branch, 1 is the
    // next instruction, and -1 is the one before it. A branch has no rd.
    public static DecodedInstruction B(Opcode opcode, int rs, int rt, long offset)
    {
        return new DecodedInstruction(opcode, 0, rs, rt, offset);
    }

    // SUMMARY:
    // Makes a jmp or call instruction: opcode offset (like call 4).
    // The offset counts instructions from the jump itself, the same way a branch offset
    // does. For jr and callr, use R with rd and rt as 0, because they take a register.
    public static DecodedInstruction J(Opcode opcode, long offset)
    {
        return new DecodedInstruction(opcode, 0, 0, 0, offset);
    }

    // SUMMARY:
    // Makes a halt instruction.
    public static DecodedInstruction Halt()
    {
        return new DecodedInstruction(Opcode.Halt, 0, 0, 0, 0);
    }

    // SUMMARY:
    // Returns a new machine with the instructions loaded at 0x1000 and nothing run yet.
    // Each instruction is encoded to its 32-bit word and written little-endian, 4 bytes
    // apart. Use this when a test needs to set registers first, step one instruction at a
    // time, or expects a trap.
    // Throws ArgumentOutOfRangeException from the encoder if an instruction has a field
    // that doesn't fit.
    public static Machine Load(params DecodedInstruction[] instructions)
    {
        byte[] program = new byte[instructions.Length * 4];
        for (int i = 0; i < instructions.Length; i++)
        {
            uint word = InstructionEncoder.Encode(instructions[i]);
            BinaryPrimitives.WriteUInt32LittleEndian(program.AsSpan(i * 4), word);
        }

        Machine machine = new Machine(MemorySize);
        machine.LoadProgram(program);
        return machine;
    }

    // SUMMARY:
    // Loads the instructions, runs them until the program halts, and returns the machine
    // so the test can check its registers and memory.
    // Fails the test if the program traps or is still running after StepLimit steps, so a
    // broken program is reported as what went wrong instead of as a wrong register value.
    public static Machine Run(params DecodedInstruction[] instructions)
    {
        Machine machine = Load(instructions);

        RunResult result = machine.Run(StepLimit);

        if (result.Reason == StopReason.Trapped)
        {
            Assert.Fail($"Test program trapped after {result.Steps} steps: {result.Trap?.Message}");
        }
        if (result.Reason != StopReason.Halted)
        {
            Assert.Fail($"Test program did not halt within {StepLimit} steps.");
        }
        return machine;
    }
}
