using System;

using Stack64.Core;
using Stack64.Core.Isa;
using Stack64.VM.Traps;

namespace Stack64.VM;

public partial class Machine
{
    // SUMMARY:
    // Runs one instruction: fetch, decode, execute, then move Pc to nextPc. Jumps change
    // nextPc while Pc still points at the running instruction.
    // BeforeStep fires after the fetch and before the instruction runs.
    // A trap is rethrown with its Pc set, and Pc stays on the instruction that trapped.
    // Clears IsWaitingForInput and HasYielded first, so they describe only this step.
    // Throws InvalidOperationException if the machine has already halted.
    public void Step()
    {
        if(IsHalted)
        {
            throw new InvalidOperationException("Machine is halted, cannot step.");
        }
        IsWaitingForInput = false;
        HasYielded = false;

        ulong nextPc = Pc + MachineConstants.InstructionSize;
        try
        {
            uint word = Memory.FetchInstruction(Pc);
            BeforeStep?.Invoke(Pc, word);
            DecodedInstruction instruction;
            if(!InstructionDecoder.TryDecode(word, out instruction))
            {
                throw new VmTrapException(TrapType.IllegalInstruction, null, null);
            }

            OpcodeGroup opcodeGroup = instruction.Opcode.GetGroup();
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
    // Runs until the program halts, traps, yields with a frame syscall, waits for input, or
    // reaches maxSteps, and returns what happened instead of throwing. Only traps are
    // caught, so VM bugs still throw. A read char that has to wait didn't finish, so it
    // isn't counted in Steps; it runs again on the next Run.
    public RunResult Run(long maxSteps)
    {
        long steps = 0;
        try
        {
            while(!IsHalted && steps < maxSteps)
            {
                Step();
                if(IsWaitingForInput)
                {
                    return new RunResult(StopReason.WaitingForInput, steps, ExitCode, null);
                }
                steps++;
                if(HasYielded)
                {
                    return new RunResult(StopReason.Yielded, steps, ExitCode, null);
                }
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
