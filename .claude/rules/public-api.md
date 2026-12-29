---
paths:
  - "src/vanillapdf.net/**"
---

# Public API

The library is published on NuGet, so its public API stays compatible. Breaking it
needs an explicit decision. A native change is never a reason on its own.

## Never change an existing public signature

When the native library deprecates a function and adds a replacement:

1. Keep the existing member, still calling the deprecated native function.
2. Mark it `[Obsolete("<why it is deprecated>. Use <NewMember> instead.")]`.
3. Add a new member, named after the native replacement. Examples:
   - `Annotation_GetContentsString` → `PdfAnnotation.ContentsString`
   - `FreeTextAnnotation_GetDefaultAppearanceString` → `PdfFreeTextAnnotation.DefaultAppearanceString`
   - the `Rectangle_*Real` functions → `PdfRectangle.LowerLeftXReal` and the other `*Real` coordinates

Give the new member a **new name**, not an overload. With an overload, existing callers
pass a derived type (for example `PdfLiteralStringObject`), which still binds to the
obsolete overload without any warning.

## Behaviour changes from native

- If a native fix changes behaviour that a **deprecated** member documents, keep that
  behaviour in managed code. Example: the obsolete Int64 `PdfRectangle` getters truncate
  the `*Real` value, because native no longer reads a fractional real as an integer.
- Otherwise follow native, and list the change under breaking changes in the release
  notes. Example: `PdfIntegerObject.IntegerValue` throws `PdfConversionException` for a
  fractional real.

## Invalid indices: two layers

Collection classes have two kinds of index-based members, and each follows its own
contract:

- **.NET interface members** (`int` index: `this[int]`, `Insert(int, …)`, `RemoveAt`,
  the `IReadOnlyList<T>` indexer) check the index in managed code (`0 <= index < Count`,
  `<= Count` for `Insert`) before calling native, and throw
  `ArgumentOutOfRangeException`. Code that only sees `IList<T>` or `IReadOnlyList<T>`
  relies on that. Don't translate a native error into it instead.
- **Members that mirror the C API** (`UInt64` index: `At`, `GetValue`, `SetValue`,
  `Insert(UInt64, …)`, `Remove(UInt64)`) pass the index to native unchecked. The error
  surfaces as `PdfOutOfRangeException`, like any other native error. Don't add a managed
  size check there: it costs an extra native call on hot paths and can't replace
  native's own check.

Document the exception on both sides: `<exception cref="ArgumentOutOfRangeException">`
on the interface members, and `<exception cref="PdfOutOfRangeException">` on the
C API members (or say when a member returns `false` instead, like
`PdfArrayObject.Remove(UInt64)`).

## Parameters

- No default parameter values (`= null` or anything else). Every parameter is required.
  When some callers genuinely need to omit data, add a separate overload without those
  parameters.
- Don't pass `null` literals at call sites. Pass a meaningful value, or call the overload.

## New public surface

- A helper written for tests or for the library's own use becomes public API only after
  explicit approval.
- Document every public member with XML comments. For an optional entry, say what is
  returned when it is missing (usually `null`).
