---
paths:
  - "src/vanillapdf.net/**"
---

# Native interop

## Declarations

- Declare every native function in both partial files of its area:
  - `Interop/NativeMethods.<Area>.DllImport.cs`, used by netstandard2.0
  - `Interop/NativeMethods.<Area>.LibraryImport.cs`, used by .NET 7+ and AOT-compatible

  Keep the two files in the same order.
- `boolean_type` is marshalled as `[MarshalAs(UnmanagedType.I1)] out bool`, `real_type`
  as `double`, `size_type` as `UIntPtr`.
- A new handle type needs a `Pdf<Name>SafeHandle` in `Utils/SafeHandles/`. Its
  `ReleaseHandle` calls the native `<Name>_Release`.
- Add `[SuppressGCTransition]` (LibraryImport only) only when the native header tags the
  function `\trivial`.

## Wrapping calls

- Properties call private `GetX()` / `SetX(value)` methods. Never put interop code inside
  an accessor:

  ```csharp
  public PdfStringObject Title
  {
      get { return GetTitle(); }
      set { SetTitle(value); }
  }
  ```

- On failure, throw `PdfErrors.GetLastErrorException(result)`. The exception type comes
  from the return code; the last error only supplies the message. Trivial functions
  (`[SuppressGCTransition]`) never set the last error, so throw
  `PdfErrors.GetErrorException(result)` for them.
- Optional entries: a getter returning an object maps `ERROR_OBJECT_MISSING` to `null`.
  Native scalar getters return `ERROR_OBJECT_MISSING` when the entry is absent, even
  where the header describes a spec default. Bind them as `T? GetX()` + `SetX(T)`
  methods, not properties, until native decides vanillapdf/vanillapdf#666.
- An index or page number out of range is `ERROR_OUT_OF_RANGE`, not
  `ERROR_OBJECT_MISSING`. A method that returns `false` for a missing index, such as
  `PdfArrayObject.Remove`, maps `ERROR_OUT_OF_RANGE`.

## Error codes

A new native `VANILLAPDF_ERROR_*` code needs all three of:

1. a constant in `PdfUtils/PdfReturnValues.cs`, with the native numeric value from
   `ExceptionBase::Type`, plus a case in `GetValueName`;
2. an exception class in `PdfUtils/PdfUnmanagedExceptions.cs` (private constructor,
   internal static `Create`);
3. a mapping in `PdfUnmanagedException.GetException`.

An unmapped code surfaces as `PdfManagedException("Unknown return value")`.

## Strings from native buffers

Native buffers created from text no longer end in `\0` (2.4.0-alpha.2), but older
versions appended one. Keep the existing `TrimEnd('\0')` calls.

## Language version

netstandard2.0 compiles with an older C# version than net10.0. Use only language
features available to both targets in the library, for example no `using` declarations
(`using var`). Tests are not limited.
