#!/bin/bash
# Builds Loadstar for the Mac game and stages it, with Prism, into vendor/macos/.
# The game's Mac build is universal (it runs natively on Apple Silicon), so Loadstar is built for
# both arm64 and x86_64 and joined with lipo. Prism is a universal dylib. The staged
# libloadstar.dylib gets the bare install name "libloadstar.dylib" so Mono's DllImport("loadstar")
# resolves to the copy src/MacNative.cs preloads by absolute path.
#
#   scripts/macos/build-loadstar.sh [path/to/libprism.dylib]
#
# The source is external/loadstar (gitignored): a clone of Loadstar on the branch that loads every
# Prism plugin under ~/Library/Application Support/*/prism/. PRISM_DYLIB (or the argument) names a
# universal libprism.dylib, 0.18.2 or later; without either, the staged one is kept.
set -euo pipefail
repo="$(cd "$(dirname "$0")/../.." && pwd)"
src="$repo/external/loadstar"
out="$repo/vendor/macos"
mkdir -p "$out"

[ -d "$src" ] || { echo "no Loadstar source at $src" >&2; exit 1; }
for target in aarch64-apple-darwin x86_64-apple-darwin; do
    (cd "$src" && cargo build --release --target "$target" -p loadstar-ffi)
done
lipo -create \
    "$src/target/aarch64-apple-darwin/release/libloadstar.dylib" \
    "$src/target/x86_64-apple-darwin/release/libloadstar.dylib" \
    -output "$out/libloadstar.dylib"
install_name_tool -id libloadstar.dylib "$out/libloadstar.dylib"
codesign --force --sign - "$out/libloadstar.dylib"

prism="${1:-${PRISM_DYLIB:-}}"
if [ -n "$prism" ]; then
    cp "$prism" "$out/libprism.dylib"
fi
if [ ! -f "$out/libprism.dylib" ]; then
    echo "no libprism.dylib staged: pass one or set PRISM_DYLIB" >&2
    exit 1
fi
echo "staged into $out:"
file "$out/libloadstar.dylib" "$out/libprism.dylib"
