using System.Runtime.InteropServices.JavaScript;
using System.Runtime.Versioning;

namespace Stack64.Web;

// SUMMARY:
// The C# side of wwwroot/js/screen.js (screen, keys, editor, and file helpers). [JSImport] passes the pixel span to JavaScript as a
// view of .NET memory, so a frame isn't copied into a string or JSON on the way.
[SupportedOSPlatform("browser")]
public static partial class ScreenInterop
{
    private const string ModuleName = "screen";

    // SUMMARY:
    // Loads screen.js. Call once before the other methods. The path is relative to the
    // _framework folder the .NET runtime is loaded from.
    public static Task LoadAsync()
    {
        return JSHost.ImportAsync(ModuleName, "../js/screen.js");
    }

    // SUMMARY:
    // Draws RGBA pixels onto the canvas with this id.
    [JSImport("draw", ModuleName)]
    public static partial void Draw(string canvasId, int width, int height, [JSMarshalAs<JSType.MemoryView>] Span<byte> rgba);

    // SUMMARY:
    // Starts listening for keys on the canvas with this id.
    [JSImport("watchKeys", ModuleName)]
    public static partial void WatchKeys(string canvasId);

    // SUMMARY:
    // Moves keyboard focus to the canvas with this id.
    [JSImport("focus", ModuleName)]
    public static partial void Focus(string canvasId);

    // SUMMARY:
    // Returns the keys held now or tapped since the last call.
    [JSImport("takeKeys", ModuleName)]
    public static partial string TakeKeys();

    // SUMMARY:
    // Scrolls a container so the row with this id is visible.
    [JSImport("scrollRowIntoView", ModuleName)]
    public static partial void ScrollRowIntoView(string containerId, string rowId);

    // SUMMARY:
    // Keeps the line-number gutter scrolled with the editor.
    [JSImport("syncScroll", ModuleName)]
    public static partial void SyncScroll(string sourceId, string gutterId);

    // SUMMARY:
    // Saves text as a file in the browser's downloads.
    [JSImport("downloadText", ModuleName)]
    public static partial void DownloadText(string fileName, string text);

    // SUMMARY:
    // Scrolls the element with this id to the bottom.
    [JSImport("scrollToBottom", ModuleName)]
    public static partial void ScrollToBottom(string elementId);
}
