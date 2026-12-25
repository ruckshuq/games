#!/usr/bin/bash
# Runs inside the installer's own copy of MSYS2.  build.sh <folder with source, rom.z64 and the .py files>
export OS=Windows_NT MSYSTEM=MINGW64 PATH=/mingw64/bin:/usr/bin LC_ALL=C.UTF-8
set -e -o pipefail
W="$(cd "$1" && pwd)"; export TMP="$W/tmp" TEMP="$W/tmp" TMPDIR="$W/tmp"; cd "$W/src"
cp "$W/rom.z64" baserom.us.z64
echo "@Adding the changes"; python3 -I "$W/apply_patch.py" "$W/game.patch" .
chmod +x extract_assets.py 2>/dev/null || true
echo "@Building the helper tools"; make -C tools -j1   # its own rules only work one at a time
echo "@Taking the art and music from your ROM"; python3 ./extract_assets.py us
if grep -q mods_button levels/menu/leveldata.c; then python3 -I "$W/make_button.py"; fi
echo "@Building the game"; make -j"$(nproc)" VERSION=us BETTERCAMERA=1
cp build/us_pc/sm64.us.f3dex2e.exe "$W/game.exe"
echo "@Done"
