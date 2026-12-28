#!/usr/bin/env bash
set -euo pipefail

get_rid() {
    local os=$(uname -s)
    local arch=$(uname -m)
    case "$os" in
        Linux)
            case "$arch" in
                x86_64) echo "linux-x64";;
                aarch64) echo "linux-arm64";;
                *) echo "Unsupported architecture $arch on Linux" >&2; return 1;;
            esac
            ;;
        Darwin)
            case "$arch" in
                x86_64) echo "osx-x64";;
                arm64) echo "osx-arm64";;
                *) echo "Unsupported architecture $arch on macOS" >&2; return 1;;
            esac
            ;;
        MINGW*|MSYS*|CYGWIN*|Windows_NT)
            case "$arch" in
                x86_64|amd64) echo "win-x64";;
                i686|i386) echo "win-x86";;
                aarch64|arm64) echo "win-arm64";;
                *) echo "Unsupported architecture $arch on Windows" >&2; return 1;;
            esac
            ;;
        *)
            echo "Unsupported OS $os" >&2
            return 1
            ;;
    esac
}

# Prefer an explicit RID (CI passes one via the matrix). GitHub's windows-11-arm
# runner ships an x64 Git whose `uname -m` reports x86_64, so uname-based
# detection would silently mistake win-arm64 for win-x64; it stays the fallback.
RID="${VANILLAPDF_RID:-$(get_rid)}"
SCRIPT_DIR=$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)
REPO_ROOT=$(dirname "$SCRIPT_DIR")
PROJECT="$REPO_ROOT/src/vanillapdf.net/vanillapdf.net.csproj"
OUTPUT_DIR=$(mktemp -d)

echo "Publishing $PROJECT for $RID..."

dotnet publish "$PROJECT" -c Release -f netstandard2.0 -r "$RID" -o "$OUTPUT_DIR" --no-self-contained --nologo

case "$RID" in
    win-*) NATIVE_LIBRARY="libvanillapdf.dll";;
    osx-*) NATIVE_LIBRARY="libvanillapdf.dylib";;
    *) NATIVE_LIBRARY="libvanillapdf.so";;
esac

# A publish for a runtime identifier places the matching binary into the output root
if [ ! -s "$OUTPUT_DIR/$NATIVE_LIBRARY" ]; then
    echo "Missing native library $OUTPUT_DIR/$NATIVE_LIBRARY" >&2
    exit 1
fi

# Binaries of other platforms must not be published along with it
if [ -d "$OUTPUT_DIR/runtimes" ]; then
    echo "Unexpected directory $OUTPUT_DIR/runtimes" >&2
    exit 1
fi

echo "dotnet publish produced the native library $OUTPUT_DIR/$NATIVE_LIBRARY"

rm -rf "$OUTPUT_DIR"
