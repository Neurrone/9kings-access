# Shared by the rig scripts. Source it; do not run it.
# The rig is a private copy of the game (default ~/9kings-rig.noindex), so nothing here may ever point
# into Steam's own folders.

STEAM_ROOT="$HOME/Library/Application Support/Steam"
DEV_PORT="${NINEKINGSACCESS_DEV_PORT:-8774}"
DEV_URL="http://127.0.0.1:$DEV_PORT"

die() { echo "error: $*" >&2; exit 1; }

# rig_path <arg>: print the absolute rig path, refusing anything under Steam's folder.
rig_path() {
  [ -n "${1:-}" ] || die "give the rig path, for example: $0 ~/9kings-rig.noindex"
  [ -d "$1" ] || die "no such folder: $1"
  rig=$(cd "$1" && pwd -P)
  steam=$(cd "$STEAM_ROOT" 2>/dev/null && pwd -P || echo "$STEAM_ROOT")
  case "$rig/" in
    "$steam"/*|*/steamapps/*|*/Steam/*) die "refusing a path under Steam's folder: $rig" ;;
  esac
  [ -d "$rig/game/9Kings.app" ] || die "$rig/game is not a copy of the game"
  [ -f "$rig/game/run_bepinex.sh" ] || die "$rig/game has no BepInEx"
  printf '%s\n' "$rig"
}

rig_plugin_dir() { printf '%s\n' "$1/game/BepInEx/plugins/NineKingsAccess"; }

# The rig's game process, if any. The owner's real game never matches the rig's path.
rig_pids() { pgrep -f "$1/game/9Kings.app/Contents/MacOS/9Kings" 2>/dev/null || true; }

rig_running() { [ -n "$(rig_pids "$1")" ]; }

# dev_up <rig>: the dev server answers AND it is this rig's game.
dev_up() {
  curl -s -m 2 "$DEV_URL/health" 2>/dev/null | grep '^plugin folder: ' | grep -qF "$1/game/"
}
