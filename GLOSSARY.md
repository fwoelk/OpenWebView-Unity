# OpenWebView

A live Android WebView rendered onto a world-space texture for Unity XR, driven by an XR pointer ray instead of a mouse.

## Language

**Panel**:
The world-space surface that renders the WebView and receives the XR pointer's hits.
_Avoid_: screen, quad, display, canvas

**Pointer Hover**:
The panel receiving a pointer position with no button pressed, as distinct from a click, drag, or scroll.
_Avoid_: cursor, aim, gaze

**Hovered Element**:
The single page element currently under the pointer, resolved from the deepest match to the nearest meaningful ancestor.
_Avoid_: hovered node, hover target, element under cursor

**Hover Kind**:
The classification of a hovered element into one of Link, Control, Editable Field, Frame, or None.
_Avoid_: element type, hover type, hit result

**Hover State**:
The currently reported hover, a (Hover Kind, url) pair held by the panel; a hover is only reported when it differs from this.
_Avoid_: last hover, current hover, hover cache

**Link**:
A hovered element that navigates to another URL when activated.
_Avoid_: anchor, hyperlink, a-tag

**Control**:
A hovered element that performs an action in place when activated, without navigating.
_Avoid_: button, widget, clickable, interactive element

**Editable Field**:
A hovered element that accepts text entry.
_Avoid_: input, text box, text field

**Frame**:
A hovered embedded document presented as a single element, whose interior is not classified.
_Avoid_: iframe, embed, subdocument

**None**:
The absence of a hovered element, or a hovered element that is not actionable.
_Avoid_: empty, null, blank
