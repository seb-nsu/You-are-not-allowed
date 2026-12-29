#!/usr/bin/env bash
# Sucht mit Gitleaks in der ganzen Git-Historie nach Schlüsseln, Tokens und Passwörtern.
#
#   bash tools/ci/gitleaks.sh
#
# Meldet je Fund nur Regel, Datei und Commit, nie den Wert (das Repo und die CI-Logs sind öffentlich).
# Bei einem Fund: Schlüssel beim Anbieter sperren und tauschen, die Historie bleibt, wie sie ist.
# Fehlalarm: ausgegebenen Fingerabdruck in .gitleaksignore eintragen, mit Begründung als Kommentar.
#
# Neue Version: VERSION und SHA256 (aus gitleaks_<Version>_checksums.txt des Releases) zusammen ändern.
# Dependabot kennt diese Stelle nicht.
set -euo pipefail

VERSION="8.30.1"
SHA256="551f6fc83ea457d62a0d98237cbad105af8d557003051f41f3e7ca7b3f2470eb"  # linux_x64

cd "${GITLEAKS_REPO:-$(dirname "${BASH_SOURCE[0]}")/../..}"

if [ "$(git rev-parse --is-shallow-repository)" != "false" ]; then
  echo "Fehler: flacher Klon, die Historie fehlt (in der CI fetch-depth: 0 setzen)." >&2
  exit 3
fi

tmp="$(mktemp -d)"
trap 'rm -rf "$tmp"' EXIT
curl -sSL --fail --retry 3 -o "$tmp/gitleaks.tar.gz" \
  "https://github.com/gitleaks/gitleaks/releases/download/v${VERSION}/gitleaks_${VERSION}_linux_x64.tar.gz"
echo "$SHA256  $tmp/gitleaks.tar.gz" | sha256sum -c --quiet -
tar -xzf "$tmp/gitleaks.tar.gz" -C "$tmp" gitleaks

echo ">> Gitleaks $VERSION, $(git rev-list --all --count) Commits"
code=0
"$tmp/gitleaks" git --no-banner --no-color --redact=100 --log-opts="--all" --exit-code 2 \
  --report-format json --report-path "$tmp/bericht.json" . || code=$?

case "$code" in
  0) echo ">> Keine Funde" ;;
  2)
    echo ">> Funde (Wert absichtlich nicht gezeigt):"
    python3 - "$tmp/bericht.json" <<'PY'
import json, sys
for f in json.load(open(sys.argv[1], encoding="utf-8")):
    print(f"  Regel {f['RuleID']} | Datei {f['File']} | Commit {f['Commit']} | Fingerabdruck {f['Fingerprint']}")
PY
    exit 1 ;;
  *) echo "Fehler: Gitleaks ist mit Code $code abgebrochen, die Prüfung zählt nicht." >&2; exit "$code" ;;
esac
