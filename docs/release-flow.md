# Annotation-based release flow

The authoritative procedure, setup and recovery guidance are in [RELEASE.md](../RELEASE.md).
The old change-type classification/changelog-generation pipeline has been removed.
Product-only PR labels remain for tool scope, not release-note generation. Its note
files are preserved in [the frozen archive](archive/release-notes/README.md).

Each new annotated `core-v*`, `metadata-v*` or `permissions-v*` tag routes to one
package. The build job resolves the tag's exact commit and reads its annotation as
Markdown data. Product-scoped build properties use that same file for NuGet notes.
Windows solution build/tests and selected package/symbol packing remain intact.

CLI streams install their local package and capture public help using FlightControl's
pinned, public HTTPS helper. The build artifacts contain packages, symbols, tag
identity, annotation notes and (for CLIs) help. Nothing updates tracked history.

The sole write-enabled job revalidates the original tag object and artifacts, pushes
one NuGet package/symbol pair, then creates one published GitHub Release with the
annotation as its body and all existing package assets plus CLI help. FlightControl
handles documentation independently. A duplicate release is never overwritten.

Offline checks live in `scripts/release/Test-Release.ps1`; they do not replace a
Windows test-repository release and feed/FlightControl integration checks.
