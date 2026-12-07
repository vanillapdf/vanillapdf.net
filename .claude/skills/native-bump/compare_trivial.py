"""Compare native \\trivial tags with [SuppressGCTransition] marks.

Usage:
    python compare_trivial.py <native include dir> <.NET Interop dir>

Example:
    python .claude/skills/native-bump/compare_trivial.py ../vanillapdf/include src/vanillapdf.net/Interop

A function is trivial only when its own doc comment, the /** ... */ block directly
above the declaration, contains \\trivial. Functions documented with \\copydoc
(for example every *_Release, copied from IUnknown_Release) do not inherit the
tag, and they are not trivial: releasing can free a whole object graph.
"""

import glob
import os
import re
import sys

TRIVIAL_TAG = "\\trivial"
DECLARATION = re.compile(r"VANILLAPDF_API\s+\w+\s+CALLING_CONVENTION\s+(\w+)\(")
IMPORT = re.compile(r"((?:\s*\[[^\]]*\]\s*)+)\s*public static partial \w+ (\w+)\(")


def native_trivial(include_dir):
    trivial = set()
    for path in glob.glob(os.path.join(include_dir, "**", "*.h"), recursive=True):
        with open(path, encoding="utf-8", errors="replace") as f:
            text = f.read()

        for match in DECLARATION.finditer(text):
            comment_start = text.rfind("/**", 0, match.start())
            comment_end = text.rfind("*/", 0, match.start())
            if comment_start == -1 or comment_end < comment_start:
                continue

            # Only the comment directly above the declaration counts
            between = text[comment_end + 2:match.start()].strip()
            if between not in ("", "VANILLAPDF_DEPRECATED"):
                continue

            if TRIVIAL_TAG in text[comment_start:comment_end]:
                trivial.add(match.group(1))

    return trivial


def managed_imports(interop_dir):
    bound = set()
    marked = set()
    for path in glob.glob(os.path.join(interop_dir, "*LibraryImport.cs")):
        with open(path, encoding="utf-8-sig") as f:
            text = f.read()

        for match in IMPORT.finditer(text):
            bound.add(match.group(2))
            if "SuppressGCTransition" in match.group(1):
                marked.add(match.group(2))

    return bound, marked


def main():
    if len(sys.argv) != 3:
        print(__doc__)
        return 2

    trivial = native_trivial(sys.argv[1])
    bound, marked = managed_imports(sys.argv[2])

    print(f"native trivial: {len(trivial)}, bound: {len(bound)}, marked: {len(marked)}")

    # Unsafe direction: the GC transition is suppressed for a function that may block or call back
    not_trivial = sorted(marked - trivial)
    print(f"\nMarked but not trivial ({len(not_trivial)}), remove the mark:")
    for name in not_trivial:
        print(f"  {name}")

    not_marked = sorted((trivial & bound) - marked)
    print(f"\nTrivial but not marked ({len(not_marked)}), can be marked:")
    for name in not_marked:
        print(f"  {name}")

    return 1 if not_trivial else 0


if __name__ == "__main__":
    sys.exit(main())
