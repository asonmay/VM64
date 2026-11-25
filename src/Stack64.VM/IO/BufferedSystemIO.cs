using System.Text;

namespace Stack64.VM.IO;

// SUMMARY:
// An ISystemIO that collects output in a string and reads input from a string.
// Used by tests and as the Machine's default.
public class BufferedSystemIO : ISystemIO
{
    private readonly StringBuilder OutputBuilder = new();
    private readonly string Input;
    private int InputPosition;

    public string Output => OutputBuilder.ToString();

    // SUMMARY:
    // Creates the IO with the input text that ReadChar returns.
    public BufferedSystemIO(string input = "")
    {
        Input = input;
    }

    // SUMMARY:
    // Adds text to Output.
    public void Write(string text)
    {
        OutputBuilder.Append(text);
    }

    // SUMMARY:
    // Returns the next input character, or -1 at the end.
    public int ReadChar()
    {
        if(InputPosition >= Input.Length)
        {
            return -1;
        }
        return Input[InputPosition++];
    }
}