#!/bin/sh
# Stop the rig's game. Never touches the owner's own copy.
#   tools/rig/stop.sh <rig path>
set -e
here=$(cd "$(dirname "$0")" && pwd)
. "$here/common.sh"

rig=$(rig_path "${1:-}")
pids=$(rig_pids "$rig")
[ -n "$pids" ] || { echo "rig not running"; exit 0; }
kill $pids
i=0
while [ $i -lt 10 ] && rig_running "$rig"; do sleep 1; i=$((i + 1)); done
if rig_running "$rig"; then kill -9 $(rig_pids "$rig"); fi
echo "rig stopped"
