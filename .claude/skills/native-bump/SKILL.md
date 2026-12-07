---
name: native-bump
description: Review a new release of the native vanillapdf library and prepare the .NET binding update - bump the NuGet dependency, adapt to changed behaviour and error codes, and bind the new C API. Use when a new native version (alpha, beta, rc or stable) is published, or when asked to bump vanillapdf.
---

# Native bump

Bumps the `vanillapdf` NuGet dependency to a new native release and brings the
binding up to date. Work through the steps in order. Present the review (step 2)
for approval before changing code, unless the request already asked for the code
changes.

The native sources are in `vanillapdf/vanillapdf`. A local clone (usually the sibling
directory `../vanillapdf`) makes the diffs below cheap. Run `git fetch --tags` there
first. In the commands, `$OLD` and `$NEW` are the release tags, for example
`v2.4.0-alpha.1` and `v2.4.0-alpha.2`.

## 1. Read the release

```bash
gh release view $NEW -R vanillapdf/vanillapdf --json body --jq .body
```

Note the breaking changes, deprecations, new C API functions, bug fixes that change
observable behaviour, and known limitations.

## 2. Review the C API change

Work from the header diff, not only the release notes. The notes summarize; the headers
are the contract.

```bash
cd ../vanillapdf
git diff --stat $OLD $NEW -- include/
# Added, removed and deprecated declarations
git diff -U0 $OLD $NEW -- include/ \
  | grep -E '^[-+].*(VANILLAPDF_API|DEPRECATED|ERROR_)' | grep -v '^[-+]\s*\*'
# C API functions that now return a different error code directly
git diff -U30 $OLD $NEW -- src/vanillapdf/implementation \
  | awk '/CALLING_CONVENTION [A-Za-z_]+\(/{match($0,/CALLING_CONVENTION [A-Za-z_]+/); fn=substr($0,RSTART+19,RLENGTH-19)}
         /^[+].*VANILLAPDF_ERROR_/{print fn": "$0}' | sort -u
```

Check each of these:

- **New error codes** (`include/vanillapdf/c_values.h`). The numeric value comes from
  `ExceptionBase::Type` in `src/vanillapdf/utils/exceptions.h`. Each code needs a
  constant, a `GetValueName` case, an exception class and a `GetException` mapping
  (see `.claude/rules/native-interop.md`). Without them, .NET throws "Unknown return
  value".
- **Changed return codes.** Search .NET for code that branches on the old code, for
  example `ERROR_OBJECT_MISSING` → `false`/`null`. Functions that now throw a different
  native exception change their code too: grep `src/vanillapdf` for the new exception
  type (for example `OutOfRangeException`).
- **Deprecations** (`VANILLAPDF_DEPRECATED`). If .NET binds the deprecated function,
  keep the existing member, mark it `[Obsolete]`, and add a new member for the
  replacement (`.claude/rules/public-api.md`). Never change the existing signature.
- **New functions.** Decide what to bind. Ask before binding a whole new area.
  Bind fixes for limitations that are tracked in issues or branches.
- **Behaviour changes.** A changed behaviour that a deprecated .NET member documents
  is kept in managed code. Other changes follow native and go into the release notes.
- **`\trivial` tags.** Check that every `[SuppressGCTransition]` import in the
  LibraryImport files names a function that native tags `\trivial`, using the script in
  this skill. Extract the headers of the exact release tag, so they match the package:

  ```bash
  mkdir -p <scratch folder>
  git -C ../vanillapdf archive $NEW include | tar -x -C <scratch folder>
  python .claude/skills/native-bump/check_trivial_marks.py \
      --native-include <scratch folder>/include --interop src/vanillapdf.net/Interop
  ```

  Exit code 1 lists the marks to remove: suppressing the GC transition for a call that
  can block or call back is unsafe. Exit code 2 means a path is wrong.

  Don't grep for `\trivial` and take the next declaration. That attributes tags to the
  wrong functions. A tag counts only in the declaration's own doc comment. Functions
  documented with `\copydoc` (every `*_Release`, copied from `IUnknown_Release`) are
  not trivial.

- **Gated work.** List open branches and PRs waiting for a native fix this release
  ships (`gh pr list`, and `git branch -r` for unpublished branches). They are
  follow-ups, not part of the bump.

Present: what must change for the bump to work, what new API to bind, what stays
unbound and why, and which follow-ups the release unblocks.

## 3. Check open PRs

`gh pr list --state open --json number,title,headRefName,mergeable,files`. Report PRs
that overlap the files the bump touches, or that change the same behaviour. Merging is
the user's decision.

## 4. Implement

On a new branch off `origin/main`, named `feature/bump-vanillapdf-<version>`:

1. Change `<PackageReference Include="vanillapdf" Version="..."/>` in
   `src/vanillapdf.net/vanillapdf.net.csproj`.
2. Error codes and changed return codes.
3. Deprecations: `[Obsolete]` on the existing member, plus the new member.
4. New bindings: interop in both the `DllImport` and `LibraryImport` files, safe
   handles, wrapper classes, XML docs.
5. Tests (`.claude/rules/testing.md`):
   - new members, including hexadecimal and edge cases;
   - an `[Obsolete]` test covering the deprecated members;
   - existing tests whose expected exception type or value changed because of native.

## 5. Verify

```bash
dotnet build src/vanillapdf.net.sln -c Debug
dotnet build src/vanillapdf.net.sln -c Release
```

Run the tests for net10.0 and net11.0 in both configurations, and check that they
actually ran (the reported count is not zero). The build must stay free of warnings,
including `CS0618` in tests.

Confirm that restore picked up the new native version
(`grep 'vanillapdf/' src/vanillapdf.net/obj/project.assets.json`).

## 6. Report

Leave the changes uncommitted for review. Report:

- what changed in the binding;
- behaviour changes callers will notice, which go into the release notes;
- failures that came from intended native changes, and how the tests were adapted;
- follow-up branches or PRs this release unblocks.
