#!/bin/sh
# Starts 9 Kings with BepInEx and the mod, natively on Apple Silicon. Point Steam at the app bundle
# beside this script: right-click the game, Properties, General, Launch Options:
#
#   "/path/to/9 Kings/NineKingsAccess.app" %command%
#
# The loader (libdoorstop.dylib and BepInEx/) sits beside 9Kings.app.
#
# Why a script and a bundle:
#
# - Steam on macOS does not run launch options through a shell, so Doorstop's DYLD_* and DOORSTOP_*
#   variables can only be set by a program it starts. %command% expands to the game's .app bundle.
# - Steam on Apple Silicon starts a script launch option as x86_64, under Rosetta. An app bundle is
#   opened through LaunchServices instead, natively, so the launch option names NineKingsAccess.app,
#   which only runs this script with --open.
# - The bundle must not exec the game itself: a process LaunchServices started as one bundle that
#   then becomes another never gets keyboard focus. open(1) starts the game's own bundle as the arm64
#   slice, with the loader's variables (open --env) and every Steam* variable so the Steam API finds
#   its app id and user, and waits for the game to quit so Steam shows it as running.
#
# Without the loader the game starts unmodded.
set -eu

a="/$0"; a=${a%/*}; a=${a#/}; a=${a:-.}; game_dir=$(cd "$a" || exit 1; pwd -P)

launch=exec
if [ "${1:-}" = "--open" ]; then
    launch=open
    shift
fi
executable="${1:-}"
[ $# -gt 0 ] && shift
if [ -z "$executable" ]; then
    executable="$game_dir/9Kings.app"
fi
case "$executable" in
    *.app)
        inner="$(defaults read "$executable/Contents/Info" CFBundleExecutable)"
        executable="$executable/Contents/MacOS/$inner"
    ;;
esac
if [ ! -x "$executable" ]; then
    echo "game binary not found: $executable" >&2
    exit 1
fi
app="$(cd "$(dirname "$executable")/../.." && pwd -P)"
arch=arm64
if [ "$(sysctl -n hw.optional.arm64 2>/dev/null || echo 0)" != 1 ]; then arch=x86_64; fi

target="$game_dir/BepInEx/core/BepInEx.Preloader.dll"
doorstop="$game_dir/libdoorstop.dylib"

cd "$game_dir"
if [ ! -f "$target" ] || [ ! -f "$doorstop" ]; then
    echo "the loader is not installed beside 9Kings.app; starting the game without the mod" >&2
    if [ "$launch" = open ]; then exec open -W "$app"; fi
    exec "$executable" "$@"
fi

# Steam injects its overlay through DYLD_INSERT_LIBRARIES too (STEAM_DYLD_INSERT_LIBRARIES when it
# hands the launch to a program); keep it behind Doorstop.
inherited="${DYLD_INSERT_LIBRARIES:-${STEAM_DYLD_INSERT_LIBRARIES:-}}"
insert="$doorstop${inherited:+:$inherited}"
library_path="$game_dir${DYLD_LIBRARY_PATH:+:$DYLD_LIBRARY_PATH}"

if [ "$launch" = open ]; then
    set -- --arch "$arch" \
        --env DOORSTOP_ENABLED=1 --env "DOORSTOP_TARGET_ASSEMBLY=$target" \
        --env DOORSTOP_IGNORE_DISABLED_ENV=0 \
        --env "DYLD_INSERT_LIBRARIES=$insert" --env "DYLD_LIBRARY_PATH=$library_path"
    for name in $(env | sed -n 's/^\(Steam[A-Za-z0-9_]*\)=.*/\1/p; s/^\(NINEKINGSACCESS_[A-Za-z0-9_]*\)=.*/\1/p'); do
        set -- "$@" --env "$name=$(printenv "$name")"
    done
    exec open -W "$@" "$app"
fi

export DOORSTOP_ENABLED=1
export DOORSTOP_TARGET_ASSEMBLY="$target"
export DOORSTOP_IGNORE_DISABLED_ENV=0
exec arch "-$arch" -e DYLD_INSERT_LIBRARIES="$insert" -e DYLD_LIBRARY_PATH="$library_path" "$executable" "$@"
