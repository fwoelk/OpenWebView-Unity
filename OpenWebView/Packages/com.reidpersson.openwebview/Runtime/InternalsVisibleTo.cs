using System.Runtime.CompilerServices;

// The EditMode tests observe the frame-upload seam directly: the capture path it guards only exists
// on an Android device, so there is no other way to cover it off-device.
[assembly: InternalsVisibleTo("OpenWebView.Editor.Tests")]
