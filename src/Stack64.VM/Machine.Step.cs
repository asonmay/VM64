using System;

using Stack64.Core.Isa;
using Stack64.VM.Traps;

namespace Stack64.VM;

public partial class Machine
{
    // SUMMARY:
    // Runs exactly one instruction: fetches the word at Pc, decodes it, hands it to the
    // execute method for its opcode group, then moves Pc to the next instruction.
    // nextPc starts as Pc + 4 and Pc only changes on the last line, so branches and jumps
    // can replace nextPc while Pc still means "the instruction running now".
    // Throws VmTrapException, with Pc filled in, if the instruction traps (see docs/isa.md §6).
    // Pc is left pointing at the instruction that trapped.
    // After halt, Pc stays on the halt instruction.
    // Throws InvalidOperationException if the machine has already halted.
    public void Step()
    {
        if(IsHalted)
        {
            throw new InvalidOperationException("Machine is halted, cannot step.");
        }

        ulong nextPc = Pc + 4;
        try
        {
            uint word = Memory.FetchInstruction(Pc);
            DecodedInstruction instruction;
            if(!InstructionDecoder.TryDecode(word, out instruction))
            {
                throw new VmTrapException(TrapType.IllegalInstruction, null, null);
            }

            OpcodeGroup opcodeGroup = OpcodeExtensions.GetGroup(instruction.Opcode);
            switch(opcodeGroup)
            {
                case OpcodeGroup.AluR:
                    ExecuteAluR(instruction, ref nextPc);
                    break;
                case OpcodeGroup.AluI:
                    ExecuteAluI(instruction, ref nextPc);
                    break;
                case OpcodeGroup.Branch:
                    ExecuteBranch(instruction, ref nextPc);
                    break;
                case OpcodeGroup.Jump:
                    ExecuteJump(instruction, ref nextPc);
                    break;
                case OpcodeGroup.System:
                    ExecuteSystem(instruction, ref nextPc);
                    break;
                case OpcodeGroup.Memory:
                    ExecuteMemory(instruction, ref nextPc);
                    break;
                default:
                    throw new InvalidOperationException("Unhandled opcode group.");
            }

            Pc = nextPc;
        }
        catch(VmTrapException e)
        {
            throw e.WithPc(Pc);
        }
    }

    // SUMMARY:
    // Runs instructions until the program halts, traps, or has run maxSteps instructions,
    // and returns what happened instead of throwing. The step limit keeps a program with an
    // infinite loop from running forever.
    // Steps in the result counts the instructions that finished, so one that trapped is
    // not counted. Only VmTrapException is caught, so a bug in the VM itself still throws.
    public RunResult Run(long maxSteps)
    {
        long steps = 0;
        try
        {
            while(!IsHalted && steps < maxSteps)
            {
                Step();
                steps++;
            }
        }
        catch(VmTrapException e)
        {
            return new RunResult(StopReason.Trapped, steps, ExitCode, e);
        }

        if(IsHalted)
        {
            return new RunResult(StopReason.Halted, steps, ExitCode, null);
        }
        return new RunResult(StopReason.StepLimit, steps, ExitCode, null);
    }
}
