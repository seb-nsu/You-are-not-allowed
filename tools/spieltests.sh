#!/usr/bin/env bash
# Headless-Spieltests (Muster aus Two behind the wheel): die Testskripte aus game/src/Testing/ der Reihe nach, jeweils mit
# Zeitlimit und Prüfung der OK-Zeile. Läuft gegen den Editor (godot --path game) oder gegen einen exportierten Build.
# Gegenstück für Windows: tools/spieltests.ps1. Die CI ruft dieses Skript für beide Fälle auf.
#
#   bash tools/spieltests.sh                                        # alle Tests mit Godot und game/
#   bash tools/spieltests.sh smoke menue                            # nur einzelne Tests
#   bash tools/spieltests.sh --exe build/linux/KommstHierNichtRein.x86_64  # gegen den exportierten Build
#   bash tools/spieltests.sh --exe build/linux/KommstHierNichtRein.x86_64 smoke
#
# Tests: smoke, netz (Host und Bots über ENet, 3 und 8 Spieler), chaos (Chaos-Bots über ENet, 6 Spieler, 10+ Runden, einmal sauber, einmal mit schlechter Leitung), ui (Partie gegen Bots nur über Knöpfe), leistung (läuft die Messung? Zahlen der Grafikkarte nur mit tools/leistung.py).
# Nur auf Wunsch: bewegung (Liste: rutschende, starre, schwebende, zitternde Figuren), steam (braucht den Steam-Client: Lobby anlegen und verlassen). Neue Tests unten in der case-Liste und in tools/spieltests.ps1 eintragen.
# Godot findet tools/godot-finden.sh (GODOT_BIN, GODOT wie in der CI, sonst "godot" im PATH). Logs landen in $SPIELTEST_LOGS (Standard spieltest-logs/).
# Voraussetzung mit Editor: einmal "godot --headless --path game --import" und "dotnet build game/KommstHierNichtRein.sln".
# Ein Build mit Testskripte=false enthält die Skripte nicht; dort schlägt jeder Test fehl.
set -uo pipefail
root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"

exe=""
tests=()
while [ $# -gt 0 ]; do
  case "$1" in
    --exe) exe="$2"; shift 2 ;;
    --exe=*) exe="${1#--exe=}"; shift ;;
    -h|--help) sed -n '2,15p' "${BASH_SOURCE[0]}"; exit 0 ;;
    *) tests+=("$1"); shift ;;
  esac
done
[ ${#tests[@]} -eq 0 ] && tests=(smoke netz chaos ui leistung)

if [ -n "$exe" ]; then
  [ -x "$exe" ] || { echo "Build nicht gefunden oder nicht ausführbar: $exe" >&2; exit 1; }
  run=("$exe" --headless)
else
  source "$root/tools/godot-finden.sh"
  GODOT_BIN="$(godot_finden)" || exit 1
  run=("$GODOT_BIN" --headless --path "$root/game")
  # Übersetzungen (*.translation) und Importe sind nicht eingecheckt: nach einem Pull neu erzeugen,
  # sonst zeigen neue Texte ihren Schlüssel (z. B. VOICE_PTT_TOGGLE).
  timeout 300 "$GODOT_BIN" --headless --path "$root/game" --import > /dev/null 2>&1 || true
fi

logs="${SPIELTEST_LOGS:-spieltest-logs}"
mkdir -p "$logs"
fehler=()

# einzeln <name> <sekunden> <muster> <argumente…>: ein Prozess, OK-Zeile muss im Log stehen.
einzeln() {
  local name="$1" limit="$2" muster="$3"; shift 3
  local log="$logs/$name.log"
  echo ">> $name"
  # Zeitlimit: Ohne gebaute C#-Assembly läuft kein Skript und Godot beendet sich nie.
  timeout "$limit" "${run[@]}" -- "$@" > "$log" 2>&1
  if grep -aq "$muster" "$log"; then
    grep -a "$muster" "$log" | tail -1
    # Das godot-ai-Addon streicht seinen Autoload beim Export selbst. Fehlt das, steht es hier.
    if [ -n "$exe" ] && grep -aq "Failed to instantiate an autoload" "$log"; then
      echo "   Autoload im Export kaputt"; fehler+=("$name")
    fi
  else
    tail -20 "$log"; fehler+=("$name")
  fi
}


for t in "${tests[@]}"; do
  case "$t" in
    smoke)        einzeln smoke 300 "SMOKE-TEST OK" --smoke-test ;;
    steam)        einzeln steam 60 "STEAM-TEST OK" --steam-test ;;
    netz)         einzeln netz-3 300 "NETZ-TEST OK" --net-test=3
                  einzeln netz-8 300 "NETZ-TEST OK" --net-test=8 ;;
    chaos)        einzeln chaos 300 "CHAOS-TEST OK" --test-lobby=6
                  einzeln chaos-leitung 300 "CHAOS-TEST OK" --test-lobby=5 --delay=80 --jitter=60 ;;
    leistung)     einzeln leistung 120 "SPIELTEST leistung OK" --spieltest=leistung --fall=plaedoyer --players=8 --seed=2 --sekunden=2 ;;
    bewegung)     einzeln bewegung 300 "SPIELTEST bewegung OK" --spieltest=bewegung --players=8 --seed=3 ;;
    ui)           einzeln ui-3 300 "UI-TEST OK" --ui-test --players=3 --seed=3
                  einzeln ui-8 300 "UI-TEST OK" --ui-test --players=8 --seed=3
                  einzeln ui-aufnahme 300 "AUFNAHME OK" --ui-test --players=4 --seed=5 --aufnahme --hochformat ;;
    *) echo "Unbekannter Test: $t" >&2; fehler+=("$t") ;;
  esac
done

if [ ${#fehler[@]} -gt 0 ]; then
  echo "SPIELTESTS FEHLER: ${fehler[*]} (Logs in $logs/)" >&2
  exit 1
fi
echo "SPIELTESTS OK: ${tests[*]}"
