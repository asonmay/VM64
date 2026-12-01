namespace Stack64.Cli;

// SUMMARY:
// The arguments after the command name, split into positional arguments (like the file),
// options that take a value (like -o out.bin), and on/off flags (like --trace). Each command
// says which options and flags it allows, so a typo like --trce is an error.
public class ParsedArguments
{
    public List<string> Positional { get; } = new List<string>();
    public Dictionary<string, string> Options { get; } = new Dictionary<string, string>();
    public HashSet<string> Flags { get; } = new HashSet<string>();

    // SUMMARY:
    // Parses the arguments. Returns null after writing an error if an option is unknown or
    // is missing its value.
    public static ParsedArguments? Parse(string[] args, string[] valueOptions, string[] flagOptions, TextWriter errors)
    {
        ParsedArguments parsed = new ParsedArguments();
        for (int i = 0; i < args.Length; i++)
        {
            string arg = args[i];
            if (!arg.StartsWith('-'))
            {
                parsed.Positional.Add(arg);
            }
            else if (flagOptions.Contains(arg))
            {
                parsed.Flags.Add(arg);
            }
            else if (valueOptions.Contains(arg))
            {
                if (i + 1 >= args.Length)
                {
                    errors.WriteLine($"error: {arg} needs a value");
                    return null;
                }
                parsed.Options[arg] = args[i + 1];
                i++;
            }
            else
            {
                errors.WriteLine($"error: unknown option '{arg}'");
                return null;
            }
        }
        return parsed;
    }

    // SUMMARY:
    // Checks there's exactly one positional argument (the input file) and returns it, or
    // writes an error with the command's usage line and returns null.
    public string? SingleFile(string usage, TextWriter errors)
    {
        if (Positional.Count != 1)
        {
            errors.WriteLine($"usage: {usage}");
            return null;
        }
        return Positional[0];
    }
}
