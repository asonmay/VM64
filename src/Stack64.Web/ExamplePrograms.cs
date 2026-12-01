using System.Reflection;

namespace Stack64.Web;

// SUMMARY:
// The programs in the repo's examples/ folder, built into the app as embedded resources
// (see Stack64.Web.csproj), so the site always ships the same examples the tests check.
public static class ExamplePrograms
{
    private const string Prefix = "examples/";
    private const string Extension = ".s";

    // SUMMARY:
    // Returns every example's name without the folder or extension, like "hello", sorted.
    public static List<string> Names()
    {
        List<string> names = new List<string>();
        foreach (string resource in typeof(ExamplePrograms).Assembly.GetManifestResourceNames())
        {
            if (resource.StartsWith(Prefix) && resource.EndsWith(Extension))
            {
                names.Add(resource[Prefix.Length..^Extension.Length]);
            }
        }
        names.Sort();
        return names;
    }

    // SUMMARY:
    // Returns the source of the named example. Throws ArgumentException if there isn't one.
    public static string Read(string name)
    {
        Assembly assembly = typeof(ExamplePrograms).Assembly;
        using Stream? stream = assembly.GetManifestResourceStream(Prefix + name + Extension);
        if (stream == null)
        {
            throw new ArgumentException($"There is no example named '{name}'.");
        }
        using StreamReader reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
