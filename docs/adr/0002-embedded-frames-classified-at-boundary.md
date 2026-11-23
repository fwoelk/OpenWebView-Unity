# Embedded frames are classified at their boundary, not introspected

A cross-origin `<iframe>` is unreachable from page script: a `mouseover` on the frame element tells you nothing about the video, form, or map inside it. Rather than report such a frame as `None` (honest but useless) or `Control` (useful but a lie), hover classification has a dedicated `Frame` kind meaning "an embedded document whose interior is not classified".

Full interior fidelity is possible by injecting the hook into every frame with `androidx.webkit`'s document-start script, which the embedder may do regardless of the page's same-origin policy. That is deliberately deferred to #2: it adds a dependency, needs innermost-frame arbitration, and is invisible to consumers when it lands, because the Unity-facing surface stays `(kind, url)`.

Consequences: hovering the interior of an embedded YouTube player or payment widget yields one `Frame` on entry and no further detail; the same opacity applies to closed shadow roots and unauthorised `<canvas>` content, which are the same class of problem and can reuse the kind if they ever need naming.
