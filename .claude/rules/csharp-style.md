---
paths:
  - "src/**/*.cs"
---

# C# style

- Opening braces `{` go on the same line for `for`, `foreach`, `if`/`else`, and `using`
  statements. Type and member declarations put the brace on its own line.
- Prefer `using` declarations (without braces) when possible to simplify control flow.
  This applies in tests, samples and benchmarks. The library also compiles for
  netstandard2.0, whose language version has no `using` declarations, so the library
  uses `using (...) { }` blocks.
  ```csharp
  // Preferred
  using var file = PdfFile.Open("input.pdf");
  using var document = PdfDocument.OpenFile(file);

  // Avoid when using declaration works
  using (var file = PdfFile.Open("input.pdf")) {
      // ...
  }
  ```
- **Lambda functions**: keep lambdas to 3 lines or fewer. Never write an inline lambda
  with multiple parameters; extract it to a named method instead.
- **Braces for control statements**: always use braces for multi-line blocks. The
  single-line form (without braces) is used only for 3+ sequential conditions, where
  extra lines would reduce readability:
  ```csharp
  // Standard - always use braces
  if (condition) {
      return null;
  }

  // Single-line only for 3+ sequential conditions
  if (conditionA) return null;
  if (conditionB) return null;
  if (conditionC) return null;
  ```
- Properties that wrap native calls delegate to private methods
  (see `.claude/rules/native-interop.md`).
- No default parameter values (see `.claude/rules/public-api.md`).
