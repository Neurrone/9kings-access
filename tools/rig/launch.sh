#!/bin/sh
# Start the rig's game with BepInEx and wait for the dev server.
#   tools/rig/launch.sh <rig path>
# Steam must be running: the game attaches to it as the owner's account.
set -e
here=$(cd "$(dirname "$0")" && pwd)
. "$here/common.sh"

rig=$(rig_path "${1:-}")

if rig_running "$rig"; then die "the rig game is already running"; fi
if pgrep -f "steamapps/common/9 Kings/9Kings.app/Contents/MacOS/9Kings" >/dev/null 2>&1; then
  die "the owner's own copy of the game is running: both attach to Steam as the same game"
fi

mkdir -p "$rig/logs"
cd "$rig/game"
nohup ./run_bepinex.sh -logFile "$rig/logs/player.log" > "$rig/logs/launch.log" 2>&1 &

i=0
while [ $i -lt 60 ]; do
  if dev_up "$rig"; then echo "rig up; dev server on $DEV_URL"; exit 0; fi
  if ! rig_running "$rig" && [ $i -gt 5 ]; then die "the game exited; see $rig/logs/launch.log and $rig/game/BepInEx/LogOutput.log"; fi
  sleep 1
  i=$((i + 1))
done
die "the dev server did not answer within 60 seconds; see $rig/game/BepInEx/LogOutput.log"
