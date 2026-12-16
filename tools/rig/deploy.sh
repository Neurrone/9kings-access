#!/bin/sh
# Copy the built mod into the rig. A build never does this itself.
#   tools/rig/deploy.sh <rig path> [--module-only]
# Build first: dotnet build. Then, with the game running, a module-only deploy followed by
#   curl -X POST --data '' http://127.0.0.1:8774/reload
# swaps the new module in without a restart. A full deploy needs the game stopped.
# Every deploy writes the markers that switch the dev server on and mute speech and game audio
# from the first frame. The rig never talks over the owner's screen reader.
set -e
here=$(cd "$(dirname "$0")" && pwd)
. "$here/common.sh"
repo=$(cd "$here/../.." && pwd)

rig=$(rig_path "${1:-}")
shift
config=Debug
module_only=0
for arg in "$@"; do
  case $arg in
    --module-only) module_only=1 ;;
    *) die "unknown option $arg" ;;
  esac
done

stage="$repo/build/$config"
[ -f "$stage/NineKingsAccess.dll" ] && [ -f "$stage/module/NineKingsAccess.Module.dll" ] \
  || die "nothing staged in $stage: run dotnet build first"

dest=$(rig_plugin_dir "$rig")
mkdir -p "$dest/module"

# The module is loaded from bytes and never locked: always safe to overwrite.
cp -f "$stage/module/NineKingsAccess.Module.dll" "$dest/module/"
if [ -f "$stage/module/NineKingsAccess.Module.pdb" ]; then cp -f "$stage/module/NineKingsAccess.Module.pdb" "$dest/module/"; fi

# Assets: the string tables.
rsync -a --delete "$repo/assets/" "$dest/assets/"

if [ "$module_only" = 0 ]; then
  if rig_running "$rig"; then die "the rig game is running: stop it first, or use --module-only"; fi
  cp -f "$stage/NineKingsAccess.dll" "$dest/"
  mkdir -p "$dest/Native"
  cp -f "$repo/vendor/macos/libloadstar.dylib" "$repo/vendor/macos/libprism.dylib" "$dest/Native/"
  if [ "$config" = Debug ]; then cp -f "$repo/vendor/Mono.CSharp.dll" "$dest/"; fi
fi

# Only debug builds go to the rig: a release build has no mute and no dev server.
if [ "$config" = Debug ]; then
  : > "$dest/dev-server"
  : > "$dest/dev-mute"
fi

echo "deployed $config to $dest$( [ "$module_only" = 1 ] && echo ' (module and assets only)')"
