# Coding Standards

Read during **review**, not implementation. Each rule names the failure it prevents.

## Tests cover the consumer, not the producer

A test for a new invariant exercises the path that **consumes** the invariant, not only the one that
produces it.

The failure this prevents: a texture allocated with a mip chain and covered through the allocator,
while the per-frame upload beside it (`LoadRawTextureData`, which demands data for every level) would
have failed on every frame on device. The allocator test passed and the app was broken.

## Device-only code gets a seam

Code inside `#if UNITY_ANDROID && !UNITY_EDITOR` that a change touches moves into an `internal`
helper, reachable from the test assembly via `InternalsVisibleTo`, so the EditMode suite can cover it
off-device.

Keep one `InternalsVisibleTo` declaration per assembly. If one exists, add to it; a second file
declaring the same friend assembly is legal but leaves two places to edit.

## A derived number lives in one place

A number with a derivation — a px-per-degree budget, a frame cost, a byte count — is stated once, in
the ADR that justifies it. Every other site (tooltip, README, issue, MR body) cites the ADR rather
than restating the arithmetic.

The failure this prevents: three copies that disagree with each other inside a single merge request.

## Vocabulary follows the glossary

Domain concepts use the `GLOSSARY.md` term, including in test names and commit messages. Its avoided
synonyms are drift, not style: "quad", "screen" and "canvas" for Panel, "cursor" and "gaze" for the
pointer. `docs/agents/domain.md` carries the rules.
