using System.Buffers.Binary;
using System.Text;
using Stack64.Assembler;
using Stack64.Core.Isa;
using Stack64.VM;
using Stack64.VM.IO;
using static Stack64.Tests.VM.TestPrograms;

namespace Stack64.Tests.Assembler;

// SUMMARY:
// Round-trip tests: assemble, disassemble, then assemble the disassembly again, and the bytes
// must be identical. The text can differ (labels become addresses, li becomes movz/movk),
// but the machine code can't. This proves the assembler and disassembler agree.
public class RoundTripTests
{
    // SUMMARY:
    // Disassembles a binary into plain assembly text by taking the listing and dropping its
    // address and hex columns (docs/assembly.md §12 says the rest is valid assembler input).
    private static string Disassemble(byte[] binary)
    {
        StringBuilder text = new StringBuilder();
        foreach (string line in Disassembler.DisassembleListing(binary, 0x1000).Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            text.Append(line.Split("  ", 3)[2].Trim()).Append('\n');
        }
        return text.ToString();
    }

    // SUMMARY:
    // Assembles text that should have no errors.
    private static byte[] Assemble(string source)
    {
        AssemblyResult result = ProgramAssembler.Assemble(source);
        Assert.Empty(result.Diagnostics);
        return result.Binary;
    }

    // SUMMARY:
    // Checks source → bytes → text → bytes gives the same bytes, and that disassembling the
    // second binary gives the same text again. Returns the bytes.
    private static byte[] RoundTrip(string source)
    {
        byte[] first = Assemble(source);
        string text = Disassemble(first);
        byte[] second = Assemble(text);

        Assert.Equal(first, second);
        Assert.Equal(text, Disassemble(second));
        return first;
    }

    // SUMMARY:
    // Runs a binary to halt and returns what it printed.
    private static string RunAndCapture(byte[] binary)
    {
        BufferedSystemIO io = new BufferedSystemIO();
        Machine machine = new Machine(MemorySize, io);
        machine.LoadProgram(binary);
        Assert.Equal(StopReason.Halted, machine.Run(StepLimit).Reason);
        return io.Output;
    }

    // SUMMARY:
    // Makes one sample instruction for an opcode, with fields that exercise its shape
    // (negative offsets, a movk shift, sp/lr names, a backward branch).
    private static DecodedInstruction Sample(OpcodeInfo info)
    {
        switch (info.OperandShape)
        {
            case OperandShape.RdRsRt:
                return new DecodedInstruction(info.Opcode, 1, 2, 13, 0);
            case OperandShape.RdRsImm:
                return new DecodedInstruction(info.Opcode, 4, 5, 0, 63);
            case OperandShape.RdImmShift:
                return new DecodedInstruction(info.Opcode, 6, 2, 0, 0xBEEF);
            case OperandShape.RdMem:
                return new DecodedInstruction(info.Opcode, 14, 15, 0, -16);
            case OperandShape.RsRtLabel:
                return new DecodedInstruction(info.Opcode, 0, 7, 8, -3);
            case OperandShape.Label:
                return new DecodedInstruction(info.Opcode, 0, 0, 0, 5);
            case OperandShape.Rs:
                return new DecodedInstruction(info.Opcode, 0, 9, 0, 0);
            case OperandShape.Imm:
                return new DecodedInstruction(info.Opcode, 0, 0, 0, 4);
            default:
                return new DecodedInstruction(info.Opcode, 0, 0, 0, 0);
        }
    }

    // SUMMARY:
    // Checks one sample of every opcode in OpcodeTable: encode → disassemble → assemble gives
    // the same bytes. New opcodes are covered automatically.
    [Fact]
    public void RoundTrip_EveryOpcode()
    {
        byte[] binary = new byte[OpcodeTable.All.Count * 4];
        for (int i = 0; i < OpcodeTable.All.Count; i++)
        {
            uint word = InstructionEncoder.Encode(Sample(OpcodeTable.All[i]));
            BinaryPrimitives.WriteUInt32LittleEndian(binary.AsSpan(i * 4), word);
        }

        string text = Disassemble(binary);

        Assert.Equal(binary, Assemble(text));
        Assert.Equal(OpcodeTable.All.Count, text.Split('\n', StringSplitOptions.RemoveEmptyEntries).Length);
    }

    // SUMMARY:
    // Checks negative immediates, every movz shift, and the largest offsets round-trip.
    [Fact]
    public void RoundTrip_EdgeValues()
    {
        RoundTrip(
            "addi r1, r0, -32768\n" +
            "andi r2, r2, 32767\n" +
            "movz r3, 0xFFFF, 0\n" +
            "movk r3, 0x0, 16\n" +
            "movk r3, 0x1, 32\n" +
            "movk r3, 0x8000, 48\n" +
            "ld8 r4, [r5-32768]\n" +
            "st8 r4, [r5+32767]\n" +
            "sys 65535\n" +
            "beq r0, r0, 0x1000\n");
    }

    // SUMMARY:
    // Checks a data word that happens to decode as a jump far below address 0 still
    // round-trips. The disassembler prints the wrapped 64-bit target, and the assembler's
    // offset math wraps back to the same offset.
    [Fact]
    public void RoundTrip_DataThatLooksLikeAFarJump()
    {
        byte[] binary = RoundTrip(".word 0x50800000\n.word 0x40008000\n");

        Assert.Equal("jmp 0xFFFFFFFFFE001000\nbeq r0, r0, 0xFFFFFFFFFFFE1004\n", Disassemble(binary));
    }

    // SUMMARY:
    // Checks the countdown loop round-trips and the reassembled binary still prints 10 to 1.
    [Fact]
    public void RoundTrip_Countdown()
    {
        byte[] binary = RoundTrip(
            "        li   r10, 10\n" +
            "loop:   mov  r1, r10\n" +
            "        sys  2\n" +
            "        li   r1, '\\n'\n" +
            "        sys  1\n" +
            "        subi r10, r10, 1\n" +
            "        bnez r10, loop\n" +
            "        halt\n");

        Assert.Equal("10\n9\n8\n7\n6\n5\n4\n3\n2\n1\n", RunAndCapture(Assemble(Disassemble(binary))));
    }

    // SUMMARY:
    // Checks recursive factorial (calls, the stack, li, ret) round-trips and still prints 10!.
    [Fact]
    public void RoundTrip_RecursiveFactorial()
    {
        byte[] binary = RoundTrip(
            "main:\n" +
            "    li   r1, 10\n" +
            "    call fact\n" +
            "    sys  2\n" +
            "    halt\n" +
            "fact:\n" +
            "    addi sp, sp, -16\n" +
            "    st64 lr, [sp+8]\n" +
            "    st64 r10, [sp]\n" +
            "    mov  r10, r1\n" +
            "    li   r1, 1\n" +
            "    beqz r10, fact_done\n" +
            "    subi r1, r10, 1\n" +
            "    call fact\n" +
            "    mul  r1, r1, r10\n" +
            "fact_done:\n" +
            "    ld64 r10, [sp+0]\n" +
            "    ld64 lr, [sp+8]\n" +
            "    addi sp, sp, 16\n" +
            "    ret\n");

        Assert.Equal("3628800", RunAndCapture(Assemble(Disassemble(binary))));
    }

    // SUMMARY:
    // Checks hello world round-trips with its string data: whole words come back as .word and
    // the 2 leftover bytes as .byte, and the reassembled program still prints.
    [Fact]
    public void RoundTrip_HelloWorldWithData()
    {
        byte[] binary = RoundTrip(
            "main:\n" +
            "    li   r1, message\n" +
            "    li   r2, 14\n" +
            "    sys  4\n" +
            "    halt\n" +
            "message:\n" +
            "    .ascii \"Hello, world!\\n\"\n");
        string text = Disassemble(binary);

        Assert.Contains(".word 0x6C6C6548", text);
        Assert.EndsWith(".byte 0x21, 0xA\n", text);
        Assert.Equal("Hello, world!\n", RunAndCapture(Assemble(text)));
    }

    // SUMMARY:
    // Checks the array-sum program round-trips, including alignment padding and a .quad table
    // with a negative value, and still prints 95.
    [Fact]
    public void RoundTrip_ArraySumWithData()
    {
        byte[] binary = RoundTrip(
            "main:\n" +
            "    li   r1, numbers\n" +
            "    li   r2, 5\n" +
            "    call sum\n" +
            "    sys  2\n" +
            "    halt\n" +
            "sum:\n" +
            "    mov  r7, r0\n" +
            "sum_loop:\n" +
            "    beqz r2, sum_done\n" +
            "    ld64 r8, [r1]\n" +
            "    add  r7, r7, r8\n" +
            "    addi r1, r1, 8\n" +
            "    subi r2, r2, 1\n" +
            "    jmp  sum_loop\n" +
            "sum_done:\n" +
            "    mov  r1, r7\n" +
            "    ret\n" +
            "    .align 8\n" +
            "numbers:\n" +
            "    .quad 10, 20, 30, 40, -5\n");

        Assert.Equal("95", RunAndCapture(Assemble(Disassemble(binary))));
    }
}
