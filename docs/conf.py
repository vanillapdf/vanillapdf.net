"""Sphinx configuration for the vanillapdf.net documentation.

Mirrors the documentation of the vanillapdf library and vanillapdf-cli, so all
projects share the same theme and look. The pages are Markdown, read by MyST.

The API reference under api/ is generated on every build: the library is
compiled and DefaultDocumentation turns the assembly and its XML documentation
comments into Markdown, one page per namespace and per type.
"""

import os
import re
import shutil
import subprocess

docs_dir = os.path.dirname(os.path.abspath(__file__))
repo_root = os.path.dirname(docs_dir)
project_file = os.path.join(repo_root, "src", "vanillapdf.net", "vanillapdf.net.csproj")

# -- Read version from the project file -----------------------------------

with open(project_file, encoding="utf-8") as f:
    _version_match = re.search(
        r"<VersionPrefix>(\d+)\.(\d+)\.(\d+)</VersionPrefix>", f.read()
    )

_major, _minor, _patch = _version_match.groups()

# -- Generate the API reference --------------------------------------------


def _find_dotnet():
    """Locate the dotnet executable.

    Read the Docs installs the SDK into ~/.dotnet (see .readthedocs.yaml),
    which is not on PATH for the Sphinx build step.
    """
    candidates = [
        os.path.join(os.environ.get("DOTNET_ROOT", ""), "dotnet"),
        os.path.join(os.path.expanduser("~"), ".dotnet", "dotnet"),
    ]
    for candidate in candidates:
        if os.path.isfile(candidate):
            return candidate
    found = shutil.which("dotnet")
    if found is None:
        raise RuntimeError("The .NET SDK is required to generate the API reference")
    return found


def _generate_api_reference():
    dotnet = _find_dotnet()
    build_dir = os.path.join(docs_dir, "_build", "assembly")
    api_dir = os.path.join(docs_dir, "api")

    # The netstandard2.0 build exposes the same public API as net10.0 and
    # needs no workload beyond the SDK.
    subprocess.run(
        [dotnet, "build", project_file,
         "--configuration", "Release",
         "--framework", "netstandard2.0",
         "--output", build_dir],
        cwd=repo_root, check=True,
    )

    subprocess.run([dotnet, "tool", "restore"], cwd=repo_root, check=True)

    shutil.rmtree(api_dir, ignore_errors=True)
    subprocess.run(
        [dotnet, "tool", "run", "defaultdocumentation", "--",
         "--LogLevel", "Warning",
         "--AssemblyFilePath", os.path.join(build_dir, "vanillapdf.net.dll"),
         "--OutputDirectoryPath", api_dir,
         "--AssemblyPageName", "index",
         "--GeneratedAccessModifiers", "Public,Protected,ProtectedInternal",
         "--GeneratedPages", "Namespaces,Types"],
        cwd=repo_root, check=True,
    )

    for name in os.listdir(api_dir):
        path = os.path.join(api_dir, name)
        with open(path, encoding="utf-8") as f:
            text = f.read()
        with open(path, "w", encoding="utf-8") as f:
            f.write(_convert_page(text))

    _add_api_toctrees(api_dir)


# Headings DefaultDocumentation writes at level 3 to group the members of a type
_MEMBER_SECTIONS = {
    "Constructors", "Events", "Fields", "Methods", "Operators", "Properties",
    "Explicit Interface Implementations",
}

_ANCHOR = re.compile(r"^<a name='([^']+)'></a>$")
# A link to a member of a generated page; links to external sites are left alone.
# Member ids contain parentheses, so the fragment ends at the link title, which
# DefaultDocumentation writes on every link.
_LINK_FRAGMENT = re.compile(r"(\]\((?!https?:)[^)#\s]*)#(\S+)(?= ')")
_HEADING = re.compile(r"^(#+) (.*)$")


def _label(anchor):
    """Turn a member id such as ``Ns.Type.Method(int).param`` into a Sphinx label."""
    # A finalizer differs from the constructor only by its tilde
    anchor = anchor.replace("~", "finalizer-")
    return "api-" + re.sub(r"[^0-9A-Za-z]+", "-", anchor).strip("-").lower()


def _convert_page(text):
    """Adapt a generated page to what MyST expects.

    DefaultDocumentation targets GitHub-style Markdown, which differs in two ways:

    - Members are marked with raw ``<a name>`` anchors, which MyST cannot link
      to. They become MyST targets, and the links to them follow.
    - Headings skip levels: a page opens with level 4 and 3 breadcrumbs, the
      type is level 2 and its members are level 2 again under level 3 groups.
      They are renumbered to one level 1 title, level 2 member groups, level 3
      members and level 4 member details.
    """
    out = []
    breadcrumbs = []
    in_code = False
    seen_title = False
    seen_section = False
    seen_member = False

    for line in text.splitlines():
        if line.startswith("```"):
            in_code = not in_code
        if in_code:
            out.append(line)
            continue

        line = _LINK_FRAGMENT.sub(lambda m: m.group(1) + "#" + _label(m.group(2)), line)

        anchor = _ANCHOR.match(line)
        if anchor:
            out.append("({})=".format(_label(anchor.group(1))))
            continue

        heading = _HEADING.match(line)
        if heading is None:
            out.append(line)
            continue

        level, title = len(heading.group(1)), heading.group(2)
        if not seen_title and level > 2:
            breadcrumbs.append(title)
            continue

        if not seen_title:
            seen_title = True
            if breadcrumbs:
                out.append(" / ".join(breadcrumbs))
                out.append("")
            level = 1
        elif level == 3 and title in _MEMBER_SECTIONS:
            seen_section = True
            seen_member = False
            level = 2
        elif level == 2:
            seen_member = True
            level = 3
        elif not seen_section:
            # Remarks or type parameters of the type itself
            level = 2
        elif not seen_member:
            # Remarks of an enum value, which has an anchor but no heading
            level = 3
        else:
            level = 4

        out.append("#" * level + " " + title)

    return "\n".join(out) + "\n"


def _add_api_toctrees(api_dir):
    """Nest the generated pages in the navigation.

    DefaultDocumentation links the pages to each other but does not produce
    toctrees. Each page is attached to the page whose name is its longest
    dotted prefix: a namespace to the assembly index or to its parent
    namespace, and a type to its namespace or to its declaring type.
    """
    pages = sorted(name[:-3] for name in os.listdir(api_dir) if name.endswith(".md"))
    names = set(pages)

    children = {page: [] for page in pages}
    for page in pages:
        if page == "index":
            continue
        parent = "index"
        parts = page.split(".")
        for length in range(len(parts) - 1, 0, -1):
            prefix = ".".join(parts[:length])
            if prefix in names:
                parent = prefix
                break
        children[parent].append(page)

    for page, entries in children.items():
        if not entries:
            continue
        toctree = "\n```{toctree}\n:hidden:\n\n" + "\n".join(entries) + "\n```\n"
        with open(os.path.join(api_dir, page + ".md"), "a", encoding="utf-8") as f:
            f.write(toctree)


_generate_api_reference()

# -- Project information ---------------------------------------------------

project = "vanillapdf.net"
copyright = "2018-2026, Vanilla.PDF Labs s.r.o."
author = "Vanilla.PDF Labs s.r.o."
version = "{}.{}".format(_major, _minor)
release = "{}.{}.{}".format(_major, _minor, _patch)

# -- General configuration -------------------------------------------------

extensions = [
    "myst_parser",
    "sphinx_copybutton",
    "sphinxext.opengraph",
]

source_suffix = {
    ".md": "markdown",
}

exclude_patterns = ["_build"]

# Generate anchors for headings down to ### so links between guide sections resolve
myst_heading_anchors = 3

# -- Options for HTML output -----------------------------------------------

html_theme = "sphinx_rtd_theme"

html_static_path = ["_static"]
html_logo = "_static/logo.png"
html_favicon = "_static/favicon.ico"

html_theme_options = {
    "logo_only": False,
    "navigation_depth": 3,
}

html_context = {
    "display_github": True,
    "github_user": "vanillapdf",
    "github_repo": "vanillapdf.net",
    "github_version": "main",
    "conf_py_path": "/docs/",
}

# -- OpenGraph metadata (for link previews) --------------------------------

ogp_site_url = "https://vanillapdf.readthedocs.io/projects/net/"
ogp_site_name = "vanillapdf.net Documentation"
ogp_description_length = 200
