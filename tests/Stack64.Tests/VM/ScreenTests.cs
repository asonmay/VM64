using Stack64.Assembler;
using Stack64.Core;
using Stack64.Core.Isa;
using Stack64.VM;
using Stack64.VM.Devices;
using Stack64.VM.Traps;
using static Stack64.Tests.VM.TestPrograms;

namespace Stack64.Tests.VM;

// SUMMARY:
// Tests for the memory-mapped screen, through the machine's memory like a program sees it.
public class ScreenTests
{
    private const ulong WidthAddress = MachineConstants.ScreenAddress + Screen.WidthOffset;
    private const ulong HeightAddress = MachineConstants.ScreenAddress + Screen.HeightOffset;
    private const ulong PixelsAddress = MachineConstants.ScreenAddress + Screen.PixelsOffset;

    // SUMMARY:
    // Makes a machine with a screen of the given size.
    private static Machine MachineWithScreen(int width, int height)
    {
        return new Machine(MemorySize, null, new Screen(width, height));
    }

    // SUMMARY:
    // Checks that a machine gets a 128x128 screen by default.
    [Fact]
    public void NewMachine_HasDefaultScreen()
    {
        Machine machine = new Machine(MemorySize);

        Assert.Equal(128, machine.Screen.Width);
        Assert.Equal(128, machine.Screen.Height);
        Assert.Equal(128u, machine.Memory.ReadUInt32(WidthAddress));
        Assert.Equal(128u, machine.Memory.ReadUInt32(HeightAddress));
    }

    // SUMMARY:
    // Checks that other sizes show up in the width and height registers.
    [Theory]
    [InlineData(64, 64)]
    [InlineData(320, 200)]
    [InlineData(1, 1024)]
    public void SizeRegisters_MatchTheScreen(int width, int height)
    {
        Machine machine = MachineWithScreen(width, height);

        Assert.Equal((uint)width, machine.Memory.ReadUInt32(WidthAddress));
        Assert.Equal((uint)height, machine.Memory.ReadUInt32(HeightAddress));
        Assert.Equal((uint)width | ((ulong)(uint)height << 32), machine.Memory.ReadUInt64(WidthAddress));
    }

    // SUMMARY:
    // Checks that a bad screen size throws.
    [Theory]
    [InlineData(0, 10)]
    [InlineData(10, 0)]
    [InlineData(-1, 10)]
    [InlineData(1025, 10)]
    [InlineData(10, 1025)]
    public void NewScreen_BadSize_Throws(int width, int height)
    {
        Assert.Throws<ArgumentException>(() => new Screen(width, height));
    }

    // SUMMARY:
    // Checks that a stored byte becomes the pixel at y * width + x and reads back.
    [Fact]
    public void Store8_SetsPixelAtRowAndColumn()
    {
        Machine machine = MachineWithScreen(64, 32);
        ulong address = PixelsAddress + (ulong)(5 * 64 + 7);

        machine.Memory.WriteUInt8(address, 0xE0);

        Assert.Equal(0xE0, machine.Screen.GetPixel(7, 5));
        Assert.Equal(0xE0, machine.Memory.ReadUInt8(address));
        Assert.Equal(0, machine.Screen.GetPixel(6, 5));
    }

    // SUMMARY:
    // Checks that st64 writes 8 pixels little-endian, lowest byte first.
    [Fact]
    public void Store64_WritesEightPixelsLittleEndian()
    {
        Machine machine = MachineWithScreen(16, 16);

        machine.Memory.WriteUInt64(PixelsAddress + 8, 0x0807060504030201);

        for (int x = 0; x < 8; x++)
        {
            Assert.Equal(x + 1, machine.Screen.GetPixel(8 + x, 0));
        }
        Assert.Equal(0x0807060504030201UL, machine.Memory.ReadUInt64(PixelsAddress + 8));
        Assert.Equal(0x0403u, machine.Memory.ReadUInt16(PixelsAddress + 10));
    }

    // SUMMARY:
    // Checks that writes to the registers and the reserved area are ignored.
    [Fact]
    public void WritesBelowPixels_AreIgnored()
    {
        Machine machine = MachineWithScreen(64, 32);

        machine.Memory.WriteUInt32(WidthAddress, 999);
        machine.Memory.WriteUInt64(MachineConstants.ScreenAddress + 0x800, ulong.MaxValue);

        Assert.Equal(64u, machine.Memory.ReadUInt32(WidthAddress));
        Assert.Equal(0UL, machine.Memory.ReadUInt64(MachineConstants.ScreenAddress + 0x800));
        Assert.Equal(64, machine.Screen.Width);
    }

    // SUMMARY:
    // Checks that the last pixel works and anything past it traps.
    [Fact]
    public void AccessPastLastPixel_TrapsOutOfBounds()
    {
        Machine machine = MachineWithScreen(3, 3);
        ulong lastPixel = PixelsAddress + 8;

        machine.Memory.WriteUInt8(lastPixel, 0xFF);
        VmTrapException pastEnd = Assert.Throws<VmTrapException>(() => machine.Memory.ReadUInt8(lastPixel + 1));
        VmTrapException straddles = Assert.Throws<VmTrapException>(() => machine.Memory.ReadUInt64(lastPixel));

        Assert.Equal(0xFF, machine.Screen.GetPixel(2, 2));
        Assert.Equal(TrapType.OutOfBounds, pastEnd.Type);
        Assert.Equal(lastPixel + 1, pastEnd.Address);
        Assert.Equal(TrapType.OutOfBounds, straddles.Type);
    }

    // SUMMARY:
    // Checks that the screen follows the same alignment rule as RAM.
    [Fact]
    public void MisalignedScreenAccess_Traps()
    {
        Machine machine = new Machine(MemorySize);

        VmTrapException trap = Assert.Throws<VmTrapException>(() => machine.Memory.WriteUInt32(PixelsAddress + 2, 0));

        Assert.Equal(TrapType.MisalignedAccess, trap.Type);
        Assert.Equal(PixelsAddress + 2, trap.Address);
    }

    // SUMMARY:
    // Checks that addresses between the end of RAM and the screen still trap.
    [Theory]
    [InlineData((ulong)MemorySize)]
    [InlineData(MachineConstants.ScreenAddress - 8)]
    public void GapBetweenRamAndScreen_TrapsOutOfBounds(ulong address)
    {
        Machine machine = new Machine(MemorySize);

        VmTrapException trap = Assert.Throws<VmTrapException>(() => machine.Memory.ReadUInt64(address));

        Assert.Equal(TrapType.OutOfBounds, trap.Type);
    }

    // SUMMARY:
    // Checks that jumping into the screen traps instead of running pixels as code.
    [Fact]
    public void JumpIntoScreen_TrapsOnFetch()
    {
        Machine machine = Load(R(Opcode.Jr, rd: 0, rs: 1, rt: 0));
        machine.SetRegister(1, PixelsAddress);
        machine.Step();

        VmTrapException trap = Assert.Throws<VmTrapException>(() => machine.Step());

        Assert.Equal(TrapType.OutOfBounds, trap.Type);
        Assert.Equal(PixelsAddress, trap.Pc);
    }

    // SUMMARY:
    // Checks the RGB332 conversion for the corners of the color cube.
    [Theory]
    [InlineData(0x00, 0, 0, 0)]
    [InlineData(0xFF, 255, 255, 255)]
    [InlineData(0xE0, 255, 0, 0)]
    [InlineData(0x1C, 0, 255, 0)]
    [InlineData(0x03, 0, 0, 255)]
    [InlineData(0xFC, 255, 255, 0)]
    [InlineData(0x49, 72, 72, 85)]
    public void ToRgb_StretchesEachChannel(byte color, int red, int green, int blue)
    {
        Assert.Equal(((byte)red, (byte)green, (byte)blue), Screen.ToRgb(color));
    }

    // SUMMARY:
    // Checks that CopyRgbaTo writes red, green, blue, 255 per pixel in order.
    [Fact]
    public void CopyRgbaTo_WritesFourBytesPerPixel()
    {
        Machine machine = MachineWithScreen(2, 1);
        machine.Memory.WriteUInt8(PixelsAddress, 0xE0);
        machine.Memory.WriteUInt8(PixelsAddress + 1, 0x03);
        byte[] rgba = new byte[8];

        machine.Screen.CopyRgbaTo(rgba);

        Assert.Equal(new byte[] { 255, 0, 0, 255, 0, 0, 255, 255 }, rgba);
        Assert.Throws<ArgumentException>(() => machine.Screen.CopyRgbaTo(new byte[7]));
    }

    // SUMMARY:
    // Checks an assembled program that reads the screen size and draws the diagonal, so it
    // works at any size.
    [Theory]
    [InlineData(128, 128)]
    [InlineData(16, 8)]
    public void AssembledProgram_DrawsDiagonalAtAnySize(int width, int height)
    {
        string source =
            "      li   r1, 0xF0000000\n" +
            "      ld32u r2, [r1+0]\n" +
            "      ld32u r3, [r1+4]\n" +
            "      li   r4, 0xF0001000\n" +
            "      li   r5, 0\n" +
            "      li   r6, 0x1C\n" +
            "loop: bge  r5, r3, done\n" +
            "      bge  r5, r2, done\n" +
            "      st8  r6, [r4+0]\n" +
            "      add  r4, r4, r2\n" +
            "      addi r4, r4, 1\n" +
            "      addi r5, r5, 1\n" +
            "      jmp  loop\n" +
            "done: halt\n";
        AssemblyResult result = ProgramAssembler.Assemble(source);
        Assert.Empty(result.Diagnostics);
        Machine machine = MachineWithScreen(width, height);
        machine.LoadProgram(result.Binary);

        Assert.Equal(StopReason.Halted, machine.Run(StepLimit).Reason);

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                byte expected = x == y ? (byte)0x1C : (byte)0;
                Assert.Equal(expected, machine.Screen.GetPixel(x, y));
            }
        }
    }
}
