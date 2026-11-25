using System.Text;

namespace Stack64.VM.IO;

// SUMMARY:
// An ISystemIO that keeps everything in memory, for tests and as the Machine's default.
// Output is collected so a test can check exactly what a program printed, and input is
// read one character at a time from a string given up front.
public class BufferedSystemIO : ISystemIO
{
    private readonly StringBuilder OutputBuilder = new();
    private readonly string Input;
    private int InputPosition;

    public string Output => OutputBuilder.ToString();

    // SUMMARY:
    // Creates the IO with the text that ReadChar will return, one character per call.
    // With no input given, ReadChar returns -1 right away.
    public BufferedSystemIO(string input = "")
    {
        Input = input;
    }

    // SUMMARY:
    // Adds the text to the end of Output.
    public void Write(string text)
    {
        OutputBuilder.Append(text);
    }

    // SUMMARY:
    // Returns the next character of the input string, or -1 once all of it has been read.
    public int ReadChar()
    {
        if(InputPosition >= Input.Length)
        {
            return -1;
        }
        return Input[InputPosition++];
    }
}