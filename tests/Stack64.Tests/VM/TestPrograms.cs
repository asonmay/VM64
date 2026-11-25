using System.Buffers.Binary;
using Stack64.Core;
using Stack64.Core.Isa;
using Stack64.VM;
using Stack64.VM.IO;

namespace Stack64.Tests.VM;

// SUMMARY:
// Helpers that build and run small programs for VM tests, until the assembler exists.
public static class TestPrograms
{
    public const int MemorySize = 0x4000;
    public const long StepLimit = 10_000;

    // SUMMARY:
    // Makes an R-type instruction, like add r3, r1, r2.
    public static DecodedInstruction R(Opcode opcode, int rd, int rs, int rt)
    {
        return new DecodedInstruction(opcode, rd, rs, rt, 0);
    }

    // SUMMARY:
    // Makes an I-type instruction, like addi r1, r0, 5. For movz/movk, rs is the shift.
    public static DecodedInstruction I(Opcode opcode, int rd, int rs, long imm)
    {
        return new DecodedInstruction(opcode, rd, rs, 0, imm);
    }

    // SUMMARY:
    // Makes a branch, like bne r1, r0, -2. The offset counts instructions from the branch.
    public static DecodedInstruction B(Opcode opcode, int rs, int rt, long offset)
    {
        return new DecodedInstruction(opcode, 0, rs, rt, offset);
    }

    // SUMMARY:
    // Makes a jmp or call. For jr and callr, use R.
    public static DecodedInstruction J(Opcode opcode, long offset)
    {
        return new DecodedInstruction(opcode, 0, 0, 0, offset);
    }

    // SUMMARY:
    // Makes a halt.
    public static DecodedInstruction Halt()
    {
        return new DecodedInstruction(Opcode.Halt, 0, 0, 0, 0);
    }

    // SUMMARY:
    // Makes a sys for the given service.
    public static DecodedInstruction Sys(Syscall service)
    {
        return new DecodedInstruction(Opcode.Sys, 0, 0, 0, (long)service);
    }

    // SUMMARY:
    // Returns where data bytes land after this many instructions.
    public static ulong DataAddress(int instructionCount)
    {
        return MachineConstants.LoadAddress + (ulong)(instructionCount * 4);
    }

    // SUMMARY:
    // Returns a new machine with the instructions loaded and nothing run.
    public static Machine Load(params DecodedInstruction[] instructions)
    {
        return Load(null, [], instructions);
    }

    // SUMMARY:
    // Like Load, with an io and data bytes placed after the code.
    public static Machine Load(ISystemIO? io, byte[] data, params DecodedInstruction[] instructions)
    {
        int codeSize = instructions.Length * 4;
        byte[] program = new byte[codeSize + data.Length];
        for (int i = 0; i < instructions.Length; i++)
        {
            uint word = InstructionEncoder.Encode(instructions[i]);
            BinaryPrimitives.WriteUInt32LittleEndian(program.AsSpan(i * 4), word);
        }
        data.CopyTo(program, codeSize);

        Machine machine = new Machine(MemorySize, io);
        machine.LoadProgram(program);
        return machine;
    }

    // SUMMARY:
    // Loads and runs the instructions, failing the test if they trap or don't halt.
    public static Machine Run(params DecodedInstruction[] instructions)
    {
        return Run(null, [], instructions);
    }

    // SUMMARY:
    // Like Run, with an io and data bytes placed after the code.
    public static Machine Run(ISystemIO? io, byte[] data, params DecodedInstruction[] instructions)
    {
        Machine machine = Load(io, data, instructions);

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
