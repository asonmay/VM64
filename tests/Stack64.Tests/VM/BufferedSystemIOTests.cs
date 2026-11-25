using Stack64.VM.IO;

namespace Stack64.Tests.VM;

// SUMMARY:
// Tests for BufferedSystemIO on its own, without a machine: that writes collect in Output
// and that reads walk through the input string and then return -1.
public class BufferedSystemIOTests
{
    // SUMMARY:
    // Checks that Output starts empty and each Write adds to the end of it.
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
    // Checks that ReadChar returns each input character in order, then -1, and keeps
    // returning -1 after that.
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
    // Checks that with no input given, the first ReadChar already returns -1.
    [Fact]
    public void ReadChar_NoInput_ReturnsMinusOne()
    {
        BufferedSystemIO io = new BufferedSystemIO();

        Assert.Equal(-1, io.ReadChar());
    }
}