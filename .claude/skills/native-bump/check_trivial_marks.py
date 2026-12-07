#!/usr/bin/env python3
"""Check that [SuppressGCTransition] is used only on trivial native functions.

The binding may suppress the GC transition only for functions that the native
library tags \\trivial: short calls that never block, call back or set the last
error. Suppressing it for any other function is unsafe, so every
[SuppressGCTransition] import must name a trivial function.

The script reads the native C API headers, collects the functions tagged
\\trivial, and reports every marked import in the *LibraryImport.cs files that is
not among them.

Parsing rules for the native headers:
  - A tag counts only in the /** ... */ comment directly above the declaration
    (an optional VANILLAPDF_DEPRECATED may sit in between).
  - \\copydoc does not carry the tag over. Every *_Release function copies the
    documentation of IUnknown_Release and is not trivial.

Usage:
  git -C <native repo> archive <release tag> include | tar -x -C <folder>
  python check_trivial_marks.py --native-include <folder>/include --interop src/vanillapdf.net/Interop

Requires Python 3.9 or later. No third-party packages.

Exit codes:
  0  every marked function is trivial
  1  at least one marked function is not trivial
  2  invalid input (missing folder, no headers or imports found, bad arguments)
"""

from __future__ import annotations

import argparse
import re
import sys
from dataclasses import dataclass
from pathlib import Path

TRIVIAL_TAG = "\\trivial"
DEPRECATED_MACRO = "VANILLAPDF_DEPRECATED"
SUPPRESS_ATTRIBUTE = "SuppressGCTransition"

NATIVE_DECLARATION = re.compile(r"VANILLAPDF_API\s+\w+\s+CALLING_CONVENTION\s+(\w+)\s*\(")
MANAGED_IMPORT = re.compile(r"((?:\s*\[[^\]]*\]\s*)+)\s*public\s+static\s+partial\s+\w+\s+(\w+)\s*\(")

EXIT_OK = 0
EXIT_UNSAFE = 1
EXIT_INVALID_INPUT = 2


class InputError(Exception):
    """The input folders do not contain what the check needs."""


@dataclass(frozen=True)
class NativeApi:
    """Functions declared in the native C API headers."""

    declared: frozenset[str]
    trivial: frozenset[str]


@dataclass(frozen=True)
class ManagedImports:
    """Native functions imported by the binding's LibraryImport files."""

    imported: frozenset[str]
    marked: frozenset[str]


@dataclass(frozen=True)
class UnsafeMark:
    """A [SuppressGCTransition] import that names a function which is not trivial."""

    function: str
    reason: str


def read_native_api(include_dir: Path) -> NativeApi:
    """Collect the declared C API functions and the ones tagged \\trivial."""
    headers = sorted(include_dir.rglob("*.h"))
    if not headers:
        raise InputError(f"no C headers found under {include_dir}")

    declared: set[str] = set()
    trivial: set[str] = set()
    for header in headers:
        text = header.read_text(encoding="utf-8", errors="replace")
        for match in NATIVE_DECLARATION.finditer(text):
            name = match.group(1)
            declared.add(name)

            comment = own_doc_comment(text, match.start())
            if comment is not None and TRIVIAL_TAG in comment:
                trivial.add(name)

    if not declared:
        raise InputError(f"no C API declarations found in the headers under {include_dir}")

    return NativeApi(frozenset(declared), frozenset(trivial))


def own_doc_comment(text: str, declaration_start: int) -> str | None:
    """Return the doc comment directly above a declaration, or None if it has none."""
    comment_start = text.rfind("/**", 0, declaration_start)
    comment_end = text.rfind("*/", 0, declaration_start)
    if comment_start == -1 or comment_end < comment_start:
        return None

    # Anything else between the comment and the declaration means the comment
    # belongs to something earlier in the file
    between = text[comment_end + len("*/"):declaration_start].strip()
    if between not in ("", DEPRECATED_MACRO):
        return None

    return text[comment_start:comment_end]


def read_managed_imports(interop_dir: Path) -> ManagedImports:
    """Collect the imported native functions and the ones marked [SuppressGCTransition]."""
    sources = sorted(interop_dir.glob("*LibraryImport.cs"))
    if not sources:
        raise InputError(f"no *LibraryImport.cs files found in {interop_dir}")

    imported: set[str] = set()
    marked: set[str] = set()
    for source in sources:
        text = source.read_text(encoding="utf-8-sig")
        for match in MANAGED_IMPORT.finditer(text):
            attributes, name = match.group(1), match.group(2)
            imported.add(name)
            if SUPPRESS_ATTRIBUTE in attributes:
                marked.add(name)

    if not imported:
        raise InputError(f"no LibraryImport declarations found in {interop_dir}")

    return ManagedImports(frozenset(imported), frozenset(marked))


def find_unsafe_marks(native: NativeApi, managed: ManagedImports) -> list[UnsafeMark]:
    """Return the marked imports that are not trivial, sorted by function name."""
    unsafe: list[UnsafeMark] = []
    for name in sorted(managed.marked - native.trivial):
        if name in native.declared:
            reason = "not tagged \\trivial in the native headers"
        else:
            reason = "not declared in the native headers"
        unsafe.append(UnsafeMark(name, reason))

    return unsafe


def report(native: NativeApi, managed: ManagedImports, unsafe: list[UnsafeMark]) -> None:
    """Print the counts and every unsafe mark."""
    print(f"Native API:  {len(native.declared)} functions, {len(native.trivial)} tagged \\trivial")
    print(f"Binding:     {len(managed.imported)} imports, {len(managed.marked)} marked [{SUPPRESS_ATTRIBUTE}]")
    print()

    if not unsafe:
        print(f"OK: every [{SUPPRESS_ATTRIBUTE}] import is a trivial function.")
        return

    print(f"UNSAFE: remove [{SUPPRESS_ATTRIBUTE}] from {len(unsafe)} import(s):")
    width = max(len(mark.function) for mark in unsafe)
    for mark in unsafe:
        print(f"  {mark.function:<{width}}  {mark.reason}")


def parse_arguments(argv: list[str] | None) -> argparse.Namespace:
    parser = argparse.ArgumentParser(
        description="Check that [SuppressGCTransition] is used only on functions the native library tags \\trivial.",
        epilog="Exit codes: 0 = all marks are safe, 1 = unsafe marks found, 2 = invalid input.",
    )
    parser.add_argument(
        "--native-include",
        type=Path,
        required=True,
        help="include folder of the native vanillapdf sources at the release being bound",
    )
    parser.add_argument(
        "--interop",
        type=Path,
        required=True,
        help="folder with the binding's NativeMethods.*.LibraryImport.cs files",
    )
    return parser.parse_args(argv)


def main(argv: list[str] | None = None) -> int:
    arguments = parse_arguments(argv)

    try:
        for folder in (arguments.native_include, arguments.interop):
            if not folder.is_dir():
                raise InputError(f"folder does not exist: {folder}")

        native = read_native_api(arguments.native_include)
        managed = read_managed_imports(arguments.interop)
    except InputError as error:
        print(f"error: {error}", file=sys.stderr)
        return EXIT_INVALID_INPUT

    unsafe = find_unsafe_marks(native, managed)
    report(native, managed, unsafe)
    return EXIT_UNSAFE if unsafe else EXIT_OK


if __name__ == "__main__":
    sys.exit(main())
