#!/usr/bin/env bash
# Rollenporträts für die gedruckten Karten: Godot fotografiert jede Figur mit Kostüm nach build/portraits/.
# Danach nimmt tools/papierspiel.py die Bilder von selbst. Ohne Bildschirm (Cloud) läuft es über xvfb-run.
#   bash tools/portraits.sh
# Voraussetzung: einmal "godot --headless --path game --import" und "dotnet build game/KommstHierNichtRein.sln".
set -euo pipefail
root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
source "$root/tools/godot-finden.sh"
godot="$(godot_finden)"
start=()
if [ -z "${DISPLAY:-}" ] && command -v xvfb-run >/dev/null; then start=(xvfb-run -a -s "-screen 0 1280x720x24"); fi
mkdir -p "$root/build/portraits"
"${start[@]}" "$godot" --path "$root/game" --rendering-driver opengl3 -- --no-match --portraits="$root/build/portraits" "$@" 2>&1 | grep -a "PORTRAITS"
