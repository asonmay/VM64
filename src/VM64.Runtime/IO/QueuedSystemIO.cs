using System.Text;

namespace VM64.Runtime.IO;

// SUMMARY:
// An ISystemIO for hosts where input arrives while the program runs, like the web UI.
// Reading with an empty queue returns NoInputYet, so the machine pauses instead of
// blocking, until the host adds input or closes it.
// - AddInput: queues typed characters.
// - CloseInput: no more input will come, so reads return EndOfInput once the queue is empty.
// - TakeOutput: returns the output written since the last call, for the host to show.
public class QueuedSystemIO : ISystemIO
{
    private readonly Queue<char> Input = new();
    private readonly StringBuilder PendingOutput = new();
    private bool IsInputClosed;

    // SUMMARY:
    // Adds text to the end of the input queue.
    public void AddInput(string text)
    {
        foreach (char c in text)
        {
            Input.Enqueue(c);
        }
    }

    // SUMMARY:
    // Marks the end of input.
    public void CloseInput()
    {
        IsInputClosed = true;
    }

    // SUMMARY:
    // Returns the output written since the last call and clears it.
    public string TakeOutput()
    {
        string text = PendingOutput.ToString();
        PendingOutput.Clear();
        return text;
    }

    // SUMMARY:
    // Adds text to the pending output.
    public void Write(string text)
    {
        PendingOutput.Append(text);
    }

    // SUMMARY:
    // Returns the next queued character, EndOfInput if input is closed and empty, or
    // NoInputYet if it's empty but more may come.
    public int ReadChar()
    {
        if (Input.Count > 0)
        {
            return Input.Dequeue();
        }
        if (IsInputClosed)
        {
            return ISystemIO.EndOfInput;
        }
        return ISystemIO.NoInputYet;
    }
}
