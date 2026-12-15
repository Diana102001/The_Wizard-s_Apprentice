#!/usr/bin/env bash
# Copies the Alchemy Lab props into your Unity 6 project (macOS / Linux / Git Bash).
# Usage: ./copy_alchemy_lab.sh /path/to/VRAlchemyLab /path/to/YourUnityProject
set -e
LAB="$1"; PROJECT="$2"
[ -d "$LAB/Assets/Graph" ] || { echo "Not the VRAlchemyLab folder: $LAB"; exit 1; }
probe=$(ls "$LAB/Assets/Graph/Textures/"*.tga | head -1)
[ "$(wc -c <"$probe")" -gt 1000 ] || { echo "Textures are Git LFS pointers: run 'git lfs install && git lfs pull' in $LAB"; exit 1; }
DST="$PROJECT/Assets/AlchemyLab"
for f in Graph/Meshes Graph/Textures Graph/Materials Graph/Prefabs Graph/Animation Audio; do
  [ -d "$LAB/Assets/$f" ] || continue
  mkdir -p "$DST/$f"
  tar -C "$LAB/Assets/$f" --exclude='./Shaders' --exclude='./Shaders.meta' --exclude='./CustomRenderTexture' \
      --exclude='./CustomRenderTexture.meta' --exclude='./ControllerLeft.prefab*' --exclude='./ControllerRight.prefab*' -cf - . \
    | tar -C "$DST/$f" -xf -
  echo "copied $f"
done
echo "Done. In Unity: Tools > Wizard's Apprentice > Alchemy Lab > 1. Convert HDRP materials to URP"
