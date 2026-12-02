# vanillapdf.net

**The official .NET binding for the Vanilla.PDF library.**

vanillapdf.net exposes a cross-platform API to **create, inspect, edit and
digitally sign** PDF documents from any .NET Standard 2.0+ application,
through a thin P/Invoke layer over the native
[Vanilla.PDF](https://vanillapdf.readthedocs.io/) C++17 library.

---

## Highlights

- **Cross-platform:** Windows, Linux and macOS (x86, x64, ARM64) through the
  native runtime bundled in the NuGet package.
- **Broad framework support:** targets .NET Standard 2.0 and .NET 10.0, so it
  runs on .NET Framework 4.6.1+, .NET Core, .NET 5+ and Mono.
- **AOT and trimming:** `LibraryImport`-based interop, with the AOT and trim
  analyzers enabled on .NET 10+.
- **Digital signatures:** sign with PKCS#12 keys (CMS/PKCS#7) and verify
  signatures against a trusted certificate store.
- **Encryption:** open and save documents protected with password- or
  certificate-based encryption (AES / RC4).
- **Full PDF model:** from low-level syntax (objects, xref, streams, filters) to
  a high-level semantic model (pages, annotations, AcroForm fields, outlines,
  destinations, fonts).

Vanilla.PDF is a document **structure** toolkit. It does not rasterize or
render pages, perform text layout, or display PDFs on screen.

## Quick start

```csharp
using vanillapdf.net.PdfSemantics;
using vanillapdf.net.PdfSyntax;

using var file = PdfFile.Open("input.pdf");
file.Initialize();

using var document = PdfDocument.OpenFile(file);
using var catalog = document.GetCatalog();
using var pages = catalog.GetPages();

Console.WriteLine($"Pages: {pages?.GetPageCount() ?? 0}");
```

Every object the library returns owns a native handle and implements
`IDisposable`, so dispose it when you are done. A `using` declaration is the
easiest way.

```{toctree}
:maxdepth: 2
:caption: Getting started

installation
```

```{toctree}
:maxdepth: 1
:caption: Reference

api/index
```
