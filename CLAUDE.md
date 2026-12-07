# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

This is the official .NET binding for the [Vanilla.PDF](https://github.com/vanillapdf/vanillapdf) C++17 library. It provides a high-performance API for creating, inspecting, editing, and signing PDF documents via P/Invoke interop with native libraries.

## Build and Test Commands

```bash
# Restore dependencies
dotnet restore

# Build the solution
dotnet build src/vanillapdf.net.sln

# Run all tests
dotnet test src/vanillapdf.net.sln

# Run tests with Release configuration (used in CI)
dotnet test src/vanillapdf.net.sln --configuration Release

# Run a single test by name
dotnet test src/vanillapdf.net.sln --filter "FullyQualifiedName~TestMethodName"

# Verify native library publishing (cross-platform script)
./scripts/test_dotnet_publish.sh
```

## Architecture

### Native Interop Layer

The library wraps a native C++17 library (`vanillapdf` NuGet package) using P/Invoke. Key components:

- **`Interop/NativeMethods.*.cs`**: Centralized P/Invoke declarations using `DllImport` (for .NET Standard 2.0) and `LibraryImport` (for .NET 7+). The library is AOT-compatible on modern .NET.
- **`Utils/SafeHandles/`**: SafeHandle wrappers for native pointers, ensuring proper cleanup.
- **`Utils/ObjectDiagnostics.cs`**: Native-backed counters for live/peak/total object counts.
- **`Utils/LibraryInstance.cs`**: Library-level diagnostics, including the active SafeHandle count.

### Object Hierarchy

Managed objects are standalone classes that implement `IDisposable` and hold an internal `PdfXxxSafeHandle`. There is no common base class: `Dispose()` disposes the handle, and the SafeHandle's `ReleaseHandle` calls the native release function. Every object handed back by the native layer owns a handle and must be disposed to free it.

Reference counting lives in the native library, not in managed code — there is no managed `PdfUnknown`/`AddRef`/`Release` (removed in #69). A derived object obtained from a getter (e.g. `catalog.GetPages()`) owns its own handle and must be disposed independently of its parent.

### Namespace Organization

- **`vanillapdf.net.PdfSyntax`**: Low-level PDF structure (`PdfFile`, `PdfObject`, `PdfDictionaryObject`, `PdfArrayObject`, etc.). Use `PdfFile.Open()` to open files and `Initialize()` to parse xref tables.
- **`vanillapdf.net.PdfSemantics`**: High-level PDF model (`PdfDocument`, `PdfCatalog`, `PdfPage`, `PdfAnnotation`, etc.). Built on top of syntax layer.
- **`vanillapdf.net.PdfContents`**: Content stream parsing (`PdfContentParser`, `PdfContentInstruction`, text/font operations).
- **`vanillapdf.net.PdfUtils`**: Utilities including streams (`PdfInputStream`, `PdfOutputStream`), buffers, signing keys, and logging.

### Typical Usage Pattern

```csharp
using var file = PdfFile.Open("input.pdf");
file.Initialize();  // Required: parses cross-reference tables
using var document = PdfDocument.OpenFile(file);
using var catalog = document.GetCatalog();
```

### Test Project

Tests use NUnit (`vanillapdf.net.nunit` project). Test resources are in `src/vanillapdf.net.nunit/Resources/`.

## Target Frameworks

- Main library: .NET Standard 2.0 and .NET 10.0 (multi-targeting)
- Test project: .NET 10.0 and .NET 11.0

## Rules and skills

Detailed rules live in `.claude/rules/`. Files with `paths:` frontmatter load only when
working on matching files.

- [`public-api.md`](.claude/rules/public-api.md): compatibility, deprecating with `[Obsolete]` instead of changing signatures, parameters
- [`native-interop.md`](.claude/rules/native-interop.md): P/Invoke declarations, wrapping native calls, error codes, optional getters
- [`csharp-style.md`](.claude/rules/csharp-style.md): braces, `using` declarations, lambdas
- [`testing.md`](.claude/rules/testing.md): what to assert, test inputs, helpers, deprecated members
- [`workflow.md`](.claude/rules/workflow.md): branch naming, review flow, public text, release notes

Skills in `.claude/skills/`:

- [`native-bump`](.claude/skills/native-bump/SKILL.md): review a new native vanillapdf release and update the binding
