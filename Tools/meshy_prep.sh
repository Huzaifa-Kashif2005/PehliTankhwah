#!/bin/bash
# Remesh a generated character to 300k triangles (quads cannot get finger bones), then auto-rig it with fingers.
# Usage: Tools/meshy_prep.sh <Name> <text-to-3d task id> <height m>
cd "$(dirname "$0")/.."
N="$1"; T="$2"; H="$3"; n=$(echo "$N" | tr 'A-Z' 'a-z'); D="SourceArt/Meshy/$N"
mkdir -p "$D/remesh300" "$D/rig"
meshy remesh create --input-task-id "$T" --target-polycount 300000 --topology triangle --target-formats glb --target-formats fbx \
  --operation-id "$n-remesh-300k${VER:+-$VER}" --wait --timeout 2400 -o "$D/remesh300" --format json > "$D/remesh.log" 2>&1
R=$(meshy operations show "$n-remesh-300k${VER:+-$VER}" --format json | python -c "import sys,json;print(json.load(sys.stdin)['result']['operation']['task_id'] or '')")
[ -z "$R" ] && { echo "$N remesh failed"; exit 1; }
meshy rigging create --input-task-id "$R" --height-meters "$H" --include-fingers --animation-type biped \
  --operation-id "$n-rig-300k${VER:+-$VER}" --wait --timeout 2400 -o "$D/rig" --format json > "$D/rig.log" 2>&1
meshy operations show "$n-rig-300k${VER:+-$VER}" --format json | python -c "import sys,json;o=json.load(sys.stdin)['result']['operation'];print('$N rig', o['state'], o['task_id'], o['error'])"
ls "$D/rig"
