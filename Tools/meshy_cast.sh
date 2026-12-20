#!/bin/bash
# Generates one cast member with Meshy. Usage: Tools/meshy_cast.sh <Name> "<prompt>"
# Files land in SourceArt/Meshy/<Name>. Needs: npm i -g @meshy-ai/cli, then meshy auth login.
cd "$(dirname "$0")/.."
N="$1"; P="$2"; mkdir -p "SourceArt/Meshy/$N"
meshy text-to-3d create --prompt "$P" --ai-model meshy-7.5 --geometry-resolution 2k --pose-mode a-pose \
  --texture-model meshy-7 --texture-resolution 4k --enable-pbr --auto-size --origin-at bottom \
  --target-formats glb --target-formats fbx --operation-id "$(echo "$N" | tr "A-Z" "a-z")-${VER:-v1}" \
  --wait --timeout 3000 -o "SourceArt/Meshy/$N" --format json
