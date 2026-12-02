namespace Stack64.Web;

// SUMMARY:
// One row of the machine code view: a 4-byte word (or the 1 to 3 bytes left at the end)
// with its address, raw hex, disassembly, and the labels that point at it.
public class ListingRow
{
    public ulong Address { get; }
    public string Hex { get; }
    public string Text { get; }
    public string Labels { get; }

    public ListingRow(ulong address, string hex, string text, string labels)
    {
        Address = address;
        Hex = hex;
        Text = text;
        Labels = labels;
    }
}
