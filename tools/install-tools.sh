#!/usr/bin/env bash
# Installiert die Hilfswerkzeuge des Projekts nach tools/bin/ (Linux, Cloud und CI).
# Gegenstück für Windows: tools/install-tools.ps1. Mehrfach ausführbar, lädt nur Fehlendes.
#
#   bash tools/install-tools.sh
#
# Derzeit: gltfpack (meshoptimizer) zum Verkleinern von Meshy-/Blockbench-Exporten und
# humanizer-de (Sprachprüfung der Kartentexte, siehe tools/karten_sprache.py).
# godot-ai liegt fertig unter game/addons/, gdUnit4Net kommt per NuGet beim Build.
set -euo pipefail

GLTFPACK_VERSION="${GLTFPACK_VERSION:-1.3}"
HUMANIZER_DE_VERSION="5.28.4"
HUMANIZER_DE_SHA256="8fccdafa139c4e4cdaa3392fa7bba00ed0395ea813b4c42b1d5174f7fde69f91"

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
bin="$root/tools/bin"
mkdir -p "$bin"

have_version() { [ -x "$bin/gltfpack" ] && "$bin/gltfpack" -v 2>/dev/null | grep -q "gltfpack $GLTFPACK_VERSION"; }

if have_version; then
  echo ">> gltfpack $GLTFPACK_VERSION ist schon da"
else
  echo ">> gltfpack $GLTFPACK_VERSION herunterladen"
  tmp="$(mktemp -d)"
  curl -sSL --fail -o "$tmp/gltfpack.zip" \
    "https://github.com/zeux/meshoptimizer/releases/download/v${GLTFPACK_VERSION}/gltfpack-ubuntu.zip"
  unzip -q -o "$tmp/gltfpack.zip" -d "$tmp"
  install -m 755 "$tmp/gltfpack" "$bin/gltfpack"
  rm -rf "$tmp"
fi

hdir="$bin/humanizer-de"
if [ -f "$hdir/.version" ] && [ "$(cat "$hdir/.version")" = "$HUMANIZER_DE_VERSION" ]; then
  echo ">> humanizer-de $HUMANIZER_DE_VERSION ist schon da"
else
  echo ">> humanizer-de $HUMANIZER_DE_VERSION herunterladen"
  tmp="$(mktemp -d)"
  curl -sSL --fail -o "$tmp/humanizer-de.zip" \
    "https://github.com/marmbiz/humanizer-de/releases/download/v${HUMANIZER_DE_VERSION}/humanizer-de.zip"
  echo "$HUMANIZER_DE_SHA256  $tmp/humanizer-de.zip" | sha256sum -c --quiet -
  unzip -q -o "$tmp/humanizer-de.zip" -d "$tmp/x"
  src="$tmp/x"; [ -d "$src/scripts" ] || src="$(dirname "$(find "$tmp/x" -type d -name scripts | head -1)")"
  rm -rf "$hdir" && mkdir -p "$hdir" && cp -r "$src"/. "$hdir"/
  echo "$HUMANIZER_DE_VERSION" > "$hdir/.version"
  rm -rf "$tmp"
fi

echo ">> Fertig: $("$bin/gltfpack" -v 2>&1 | head -1), humanizer-de $(cat "$hdir/.version")"
