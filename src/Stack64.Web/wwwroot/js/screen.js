// SUMMARY:
// Browser side of the screen, keyboard, and debugger views, called from C# through [JSImport] (see
// ScreenInterop.cs). draw copies the machine's RGBA pixels onto a canvas, and the key
// functions report which keys are held on the focused canvas.

const heldKeys = new Set();
const tappedKeys = new Set();

// SUMMARY:
// Draws width x height RGBA pixels (a .NET MemoryView) onto the canvas with this id. The
// canvas is resized to the screen's size, and CSS scales it up.
export function draw(canvasId, width, height, rgba) {
    const canvas = document.getElementById(canvasId);
    if (!canvas) {
        return;
    }
    if (canvas.width !== width || canvas.height !== height) {
        canvas.width = width;
        canvas.height = height;
    }
    const pixels = new Uint8ClampedArray(rgba.slice().buffer);
    canvas.getContext("2d").putImageData(new ImageData(pixels, width, height), 0, 0);
}

// SUMMARY:
// Starts listening for keys on the canvas with this id. Only one-character keys count
// (letters, digits, symbols, space), lowercased. Keys stop counting as held when the
// canvas loses focus.
export function watchKeys(canvasId) {
    const canvas = document.getElementById(canvasId);
    if (!canvas || canvas.dataset.watching) {
        return;
    }
    canvas.dataset.watching = "true";
    canvas.addEventListener("keydown", event => {
        if (event.key.length !== 1 || event.ctrlKey || event.metaKey) {
            return;
        }
        event.preventDefault();
        heldKeys.add(event.key.toLowerCase());
        tappedKeys.add(event.key.toLowerCase());
    });
    canvas.addEventListener("keyup", event => {
        heldKeys.delete(event.key.toLowerCase());
    });
    canvas.addEventListener("blur", () => {
        heldKeys.clear();
    });
}

// SUMMARY:
// Moves keyboard focus to the canvas with this id, so keys go to the program right away.
export function focus(canvasId) {
    document.getElementById(canvasId)?.focus();
}

// SUMMARY:
// Returns every key held right now, plus any key tapped since the last call (so a quick
// tap between frames isn't lost), as one string.
export function takeKeys() {
    const keys = new Set([...heldKeys, ...tappedKeys]);
    tappedKeys.clear();
    return [...keys].join("");
}

// SUMMARY:
// Scrolls the container so the row with this id is visible, centering it only when it
// was out of view. The container must be position: relative so offsetTop is measured
// from it.
export function scrollRowIntoView(containerId, rowId) {
    const container = document.getElementById(containerId);
    const row = document.getElementById(rowId);
    if (!container || !row) {
        return;
    }
    const top = row.offsetTop;
    const bottom = top + row.offsetHeight;
    if (top < container.scrollTop || bottom > container.scrollTop + container.clientHeight) {
        container.scrollTop = top - container.clientHeight / 2;
    }
}

// SUMMARY:
// Keeps the line-number gutter scrolled with the editor. Safe to call more than once.
export function syncScroll(sourceId, gutterId) {
    const source = document.getElementById(sourceId);
    const gutter = document.getElementById(gutterId);
    if (!source || !gutter || source.dataset.syncing) {
        return;
    }
    source.dataset.syncing = "true";
    source.addEventListener("scroll", () => {
        gutter.scrollTop = source.scrollTop;
    });
}

// SUMMARY:
// Saves text as a file in the browser's downloads.
export function downloadText(fileName, text) {
    const url = URL.createObjectURL(new Blob([text], { type: "text/plain" }));
    const link = document.createElement("a");
    link.href = url;
    link.download = fileName;
    link.click();
    URL.revokeObjectURL(url);
}

// SUMMARY:
// Scrolls the element with this id to the bottom, like a terminal following its output.
export function scrollToBottom(elementId) {
    const element = document.getElementById(elementId);
    if (element) {
        element.scrollTop = element.scrollHeight;
    }
}
