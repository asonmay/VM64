using System.Runtime.InteropServices;
using Stack64.Core;

namespace Stack64.VM.Devices;

// SUMMARY:
// The memory-mapped screen at MachineConstants.ScreenAddress (see docs/isa.md §8): a
// one-byte-per-pixel RGB332 framebuffer plus read-only width and height registers.
// The size is set when it's made, so hosts can pick any size up to MaxScreenSide.
// - Pixels: the framebuffer, row by row, for hosts to draw.
// - WidthOffset, HeightOffset, PixelsOffset: where each part sits, from ScreenAddress.
public class Screen : IMemoryDevice
{
    public const ulong WidthOffset = 0x0;
    public const ulong HeightOffset = 0x4;
    public const ulong PixelsOffset = 0x1000;

    private static readonly uint[] RgbaTable = BuildRgbaTable();

    private readonly byte[] PixelBytes;

    public int Width { get; }
    public int Height { get; }
    public ReadOnlySpan<byte> Pixels => PixelBytes;
    public ulong BaseAddress => MachineConstants.ScreenAddress;
    public ulong Size => PixelsOffset + (ulong)PixelBytes.Length;

    public Screen(int width = MachineConstants.DefaultScreenWidth, int height = MachineConstants.DefaultScreenHeight)
    {
        if (width < 1 || height < 1 || width > MachineConstants.MaxScreenSide || height > MachineConstants.MaxScreenSide)
        {
            throw new ArgumentException($"Screen width and height must be 1 to {MachineConstants.MaxScreenSide}.");
        }
        Width = width;
        Height = height;
        PixelBytes = new byte[width * height];
    }

    // SUMMARY:
    // Returns the color of the pixel at (x, y).
    public byte GetPixel(int x, int y)
    {
        return PixelBytes[y * Width + x];
    }

    // SUMMARY:
    // Returns the byte at offset: a pixel, a byte of the width or height, or 0 for the
    // reserved area.
    public byte Read(ulong offset)
    {
        if (offset >= PixelsOffset)
        {
            return PixelBytes[offset - PixelsOffset];
        }
        if (offset >= WidthOffset && offset < WidthOffset + 4)
        {
            return (byte)(Width >> (int)(8 * (offset - WidthOffset)));
        }
        if (offset >= HeightOffset && offset < HeightOffset + 4)
        {
            return (byte)(Height >> (int)(8 * (offset - HeightOffset)));
        }
        return 0;
    }

    // SUMMARY:
    // Sets a pixel. Writes below PixelsOffset (the read-only registers) are ignored.
    public void Write(ulong offset, byte value)
    {
        if (offset >= PixelsOffset)
        {
            PixelBytes[offset - PixelsOffset] = value;
        }
    }

    // SUMMARY:
    // Turns an RGB332 color (rrrgggbb) into 8-bit red, green, and blue, stretching each
    // part so its largest value becomes 255.
    public static (byte Red, byte Green, byte Blue) ToRgb(byte color)
    {
        int red = (color >> 5) & 0x7;
        int green = (color >> 2) & 0x7;
        int blue = color & 0x3;
        return ((byte)(red * 255 / 7), (byte)(green * 255 / 7), (byte)(blue * 255 / 3));
    }

    // SUMMARY:
    // Fills rgba with 4 bytes (red, green, blue, 255) per pixel, the layout a browser canvas
    // uses. Each pixel is one lookup in a table of all 256 colors, written as one 4-byte
    // value, since this runs every frame. Throws ArgumentException if rgba isn't exactly
    // 4 bytes per pixel.
    public void CopyRgbaTo(Span<byte> rgba)
    {
        if (rgba.Length != PixelBytes.Length * 4)
        {
            throw new ArgumentException("The RGBA buffer must be 4 bytes per pixel.");
        }
        Span<uint> words = MemoryMarshal.Cast<byte, uint>(rgba);
        for (int i = 0; i < PixelBytes.Length; i++)
        {
            words[i] = RgbaTable[PixelBytes[i]];
        }
    }

    // SUMMARY:
    // Builds the RGBA value of every RGB332 color, packed so that writing it as a
    // little-endian uint puts red, green, blue, 255 in memory in that order.
    private static uint[] BuildRgbaTable()
    {
        uint[] table = new uint[256];
        for (int color = 0; color < 256; color++)
        {
            (byte red, byte green, byte blue) = ToRgb((byte)color);
            table[color] = red | ((uint)green << 8) | ((uint)blue << 16) | (255u << 24);
        }
        return table;
    }
}
