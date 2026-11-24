using System.Runtime.CompilerServices;

// Hover payload parsing and hover-state bookkeeping are internal so they don't become public API,
// but the package's EditMode tests assembly needs to reach them.
[assembly: InternalsVisibleTo("OpenWebView.Editor.Tests")]
