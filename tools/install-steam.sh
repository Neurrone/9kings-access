#!/bin/sh
# Install the mod into Steam's copy of 9 Kings, so launching from Steam loads it.
#   tools/install-steam.sh [--debug] [--module-only] ["/path/to/9 Kings"]
# The game folder defaults to Steam's default library. It copies the loader (vendor/bepinex), the
# mod and the launcher (macos/) beside 9Kings.app, then prints the launch option and puts it on the
# clipboard. Running it again updates the loader and the mod; BepInEx/config is kept.
#
# Default: the Release build (dotnet build -c Release), no dev server.
# --debug: the Debug build (dotnet build) with the dev server on and speech NOT muted, for testing
#   while the owner plays. --module-only copies only the module and assets and is safe while the
#   game runs; then POST /reload swaps it in.
set -eu
here=$(cd "$(dirname "$0")" && pwd)
repo=$(cd "$here/.." && pwd)

die() { echo "error: $*" >&2; exit 1; }

config=Release
module_only=0
game_dir="$HOME/Library/Application Support/Steam/steamapps/common/9 Kings"
for arg in "$@"; do
  case $arg in
    --debug) config=Debug ;;
    --module-only) module_only=1 ;;
    -*) die "unknown option $arg" ;;
    *) game_dir=$arg ;;
  esac
done
[ -d "$game_dir/9Kings.app" ] || die "9 Kings was not found at: $game_dir"
game_dir=$(cd "$game_dir" && pwd -P)

stage="$repo/build/$config"
[ -f "$stage/NineKingsAccess.dll" ] && [ -f "$stage/module/NineKingsAccess.Module.dll" ] \
  || die "no $config build in $stage: run dotnet build$( [ "$config" = Release ] && echo ' -c Release') first"

plugin="$game_dir/BepInEx/plugins/NineKingsAccess"
if [ "$module_only" = 1 ]; then
  [ -f "$plugin/NineKingsAccess.dll" ] || die "the mod is not installed: run a full install first"
  # The module must match the installed host: a Debug module calls dev-server code a Release host
  # doesn't have, and speech breaks. The dev-server marker says which build is installed.
  if [ -f "$plugin/dev-server" ]; then installed=Debug; else installed=Release; fi
  [ "$installed" = "$config" ] || die "a $installed build is installed; install the $config build in full first"
  cp -f "$stage/module/NineKingsAccess.Module.dll" "$plugin/module/"
  rsync -a --delete "$repo/assets/" "$plugin/assets/"
  echo "installed the $config module and assets into $plugin"
  exit 0
fi
if pgrep -f "$game_dir/9Kings.app/Contents/MacOS/" >/dev/null 2>&1; then die "the game is running: quit it first, or use --module-only"; fi

zip="$repo/vendor/bepinex/BepInEx_macos_universal_5.4.23.6.zip"
tmp=$(mktemp -d)
trap 'rm -rf "$tmp"' EXIT
unzip -q "$zip" -d "$tmp/bepinex"

# The loader and the mod are replaced whole so nothing of an older version lingers.
rm -rf "$game_dir/BepInEx/core" "$game_dir/BepInEx/plugins/NineKingsAccess" "$game_dir/NineKingsAccess.app"
mkdir -p "$game_dir/BepInEx"
cp -R "$tmp/bepinex/BepInEx/core" "$game_dir/BepInEx/"
cp -f "$tmp/bepinex/libdoorstop.dylib" "$tmp/bepinex/.doorstop_version" "$game_dir/"

mkdir -p "$plugin/module" "$plugin/Native"
cp -f "$stage/NineKingsAccess.dll" "$plugin/"
cp -f "$stage/module/NineKingsAccess.Module.dll" "$plugin/module/"
cp -f "$repo/vendor/macos/libloadstar.dylib" "$repo/vendor/macos/libprism.dylib" "$plugin/Native/"
cp -R "$repo/assets" "$plugin/assets"
# The dev server only in a Debug install. Never the mute marker: the owner plays with speech.
if [ "$config" = Debug ]; then
  cp -f "$repo/vendor/Mono.CSharp.dll" "$plugin/"
  : > "$plugin/dev-server"
fi

cp -f "$repo/macos/run-modded.sh" "$game_dir/"
cp -R "$repo/macos/NineKingsAccess.app" "$game_dir/"
chmod 755 "$game_dir/run-modded.sh" "$game_dir/NineKingsAccess.app/Contents/MacOS/run-modded"
xattr -dr com.apple.quarantine "$game_dir/NineKingsAccess.app" "$game_dir/libdoorstop.dylib" "$plugin" 2>/dev/null || true

launch_option="\"$game_dir/NineKingsAccess.app\" %command%"
printf '%s' "$launch_option" | pbcopy 2>/dev/null || true
echo "Installed $config into $game_dir"
echo "Steam launch option (on the clipboard):"
echo "$launch_option"
