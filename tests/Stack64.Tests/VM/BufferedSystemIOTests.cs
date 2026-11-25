using Stack64.VM.IO;

namespace Stack64.Tests.VM;

// SUMMARY:
// Tests for BufferedSystemIO on its own.
public class BufferedSystemIOTests
{
    // SUMMARY:
    // Checks that each Write adds to Output.
    [Fact]
    public void Write_AppendsToOutput()
    {
        BufferedSystemIO io = new BufferedSystemIO();
        Assert.Equal("", io.Output);

        io.Write("Hello");
        io.Write(", ");
        io.Write("World!");

        Assert.Equal("Hello, World!", io.Output);
    }

    // SUMMARY:
    // Checks that ReadChar returns each character, then -1 forever.
    [Fact]
    public void ReadChar_ReturnsEachCharThenMinusOneForever()
    {
        BufferedSystemIO io = new BufferedSystemIO("ab");

        Assert.Equal('a', io.ReadChar());
        Assert.Equal('b', io.ReadChar());
        Assert.Equal(-1, io.ReadChar());
        Assert.Equal(-1, io.ReadChar());
    }

    // SUMMARY:
    // Checks that ReadChar returns -1 right away with no input.
    [Fact]
    public void ReadChar_NoInput_ReturnsMinusOne()
    {
        BufferedSystemIO io = new BufferedSystemIO();

        Assert.Equal(-1, io.ReadChar());
    }
}