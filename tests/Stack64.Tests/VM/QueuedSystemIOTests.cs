using Stack64.VM.IO;

namespace Stack64.Tests.VM;

// SUMMARY:
// Tests for QueuedSystemIO.
public class QueuedSystemIOTests
{
    // SUMMARY:
    // Checks that reads return queued characters, then NoInputYet, then EndOfInput once closed.
    [Fact]
    public void ReadChar_QueueThenWaitThenEnd()
    {
        QueuedSystemIO io = new QueuedSystemIO();
        io.AddInput("hi");

        Assert.Equal('h', io.ReadChar());
        Assert.Equal('i', io.ReadChar());
        Assert.Equal(ISystemIO.NoInputYet, io.ReadChar());

        io.AddInput("!");
        io.CloseInput();
        Assert.Equal('!', io.ReadChar());
        Assert.Equal(ISystemIO.EndOfInput, io.ReadChar());
    }

    // SUMMARY:
    // Checks that TakeOutput returns only what was written since the last call.
    [Fact]
    public void TakeOutput_ReturnsNewOutputOnce()
    {
        QueuedSystemIO io = new QueuedSystemIO();

        io.Write("ab");
        io.Write("c");
        Assert.Equal("abc", io.TakeOutput());
        Assert.Equal("", io.TakeOutput());

        io.Write("d");
        Assert.Equal("d", io.TakeOutput());
    }
}
