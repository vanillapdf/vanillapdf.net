---
paths:
  - "src/vanillapdf.net.nunit/**"
---

# Tests

Tests use NUnit (`src/vanillapdf.net.nunit`) with `ClassicAssert` and `Assert.Throws`.

## What to assert

- Assert explicitly what the test is about: values that were read back, the type of a
  converted object, an exact exception type.
- The exception **type** is the contract. Don't assert exception message text.
- Don't write tests around global counters (live handle or object counts before and
  after). They check side effects indirectly.
- For changes to handle ownership, lifetime or interop, propose the test approach (what
  will be asserted) before writing the tests. Sensitive lifetime changes need:
  - concurrent first use (threads released together by a `Barrier`);
  - `Assert.Throws<ObjectDisposedException>` after `Dispose`;
  - finalizer paths (`GC.Collect()` + `GC.WaitForPendingFinalizers()`).

## Test inputs

- Don't build raw PDF text by hand (offsets, xref rows, trailers). Start from a file in
  `Resources/` and change it through the library API. For example, edit a dictionary
  reached through `file.XrefChain` → trailer → `/Root`. Alternatively, add a small
  dedicated resource file.
- Objects such as dictionaries or arrays can be built in memory through the API, for
  example `PdfAction.CreateFromDictionary`.
- `minimalist.pdf` has no page tree `/Kids`, so `GetPage` fails on it. For tests that
  need a page, use `19005-1_FAQ.PDF`.
- Resources must be licensed for redistribution. pdf.js test fixtures are not allowed.

## Helpers

- Put helpers that several tests can reuse in `TestExtensions.cs`, as extension methods
  (`SaveToMemory`, `OpenInitialized`, `GetPage`, `AddAnnotation`, `CreateRectangle`).
- No single-purpose wrapper classes that hold a stream, file and document together.
  `using var` in the test handles lifetimes.
- Don't call helpers defined in another test class. A small private helper inside one
  test class is fine.
- Prefer BCL helpers (for example `Convert.ToHexString`) to hand-written ones.

## Deprecated members

Tests that cover an `[Obsolete]` member carry the attribute themselves. This keeps the
build free of warnings and marks the test for removal together with the member:

```csharp
[Test]
[Obsolete("Covers the deprecated literal string accessors until they are removed.")]
public void TestDeprecatedLiteralStringAccessors()
```

Everything else uses the replacement members.

## Running

Run both test target frameworks (net10.0 and net11.0) in Debug and Release. CI runs
Release, and some checks (`Debug.Assert`) run only in Debug.
