# Headless-Spieltests (Muster aus Two behind the wheel): die Testskripte aus game\src\Testing\ der Reihe nach, jeweils mit
# Zeitlimit und Prüfung der OK-Zeile. Läuft gegen den Editor (Godot mit --path game) oder gegen einen exportierten Build.
# Gegenstück für Linux/Cloud und CI: tools/spieltests.sh.
#
#   powershell -ExecutionPolicy Bypass -File tools\spieltests.ps1                     # alle Tests mit Godot und game\
#   powershell -ExecutionPolicy Bypass -File tools\spieltests.ps1 smoke menue         # nur einzelne Tests
#   powershell -ExecutionPolicy Bypass -File tools\spieltests.ps1 -Exe build\windows\KommstHierNichtRein.console.exe
#
# Tests: smoke, netz (Host und Bots über ENet, 3 und 8 Spieler), chaos (Chaos-Bots über ENet, 6 Spieler, 10+ Runden, einmal sauber, einmal mit schlechter Leitung), ui (Partie gegen Bots nur über Knöpfe), leistung (läuft die Messung? Zahlen der Grafikkarte nur mit tools\leistung.py).
# Nur auf Wunsch: bewegung (Liste: rutschende, starre, schwebende, zitternde Figuren), steam (braucht den Steam-Client: Lobby anlegen und verlassen). Neue Tests unten im switch und in tools/spieltests.sh eintragen.
# Godot findet tools\godot-finden.ps1: GODOT_BIN (nur .NET-Fassung) oder die Fassung laut .godot-version in der Spiele-Basis.
# Logs landen in $env:SPIELTEST_LOGS (Standard spieltest-logs\).
# Voraussetzung mit Editor: einmal "--import" und "dotnet build game\KommstHierNichtRein.sln".
# PositionalBinding aus: sonst landet "smoke" in -Exe statt in der Testliste.
[CmdletBinding(PositionalBinding = $false)]
param(
    [string]$Exe = '',
    [Parameter(ValueFromRemainingArguments = $true)][string[]]$Tests
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
if (-not $Tests -or $Tests.Count -eq 0) {
    $Tests = @('smoke', 'netz', 'chaos', 'ui', 'leistung')
}

if ($Exe) {
    if (-not (Test-Path $Exe)) { Write-Error "Build nicht gefunden: $Exe"; exit 1 }
    $prog = (Resolve-Path $Exe).Path
    $basis = @('--headless')
} else {
    . (Join-Path $PSScriptRoot 'godot-finden.ps1')
    $prog = Find-Godot -Konsole
    $basis = @('--headless', '--path', (Join-Path $root 'game'))
    # Übersetzungen (*.translation) und Importe sind nicht eingecheckt: nach einem Pull neu erzeugen,
    # sonst zeigen neue Texte ihren Schlüssel (z. B. VOICE_PTT_TOGGLE).
    & $prog --headless --path (Join-Path $root 'game') --import *> $null
}

$logs = if ($env:SPIELTEST_LOGS) { $env:SPIELTEST_LOGS } else { 'spieltest-logs' }
New-Item -ItemType Directory -Force -Path $logs | Out-Null
$fehler = New-Object System.Collections.Generic.List[string]

# Startet einen Prozess mit Zeitlimit; stdout und stderr landen in $log.
function Start-Lauf([string[]]$argumente, [string]$log) {
    $alle = $basis + @('--') + $argumente
    return Start-Process -FilePath $prog -ArgumentList $alle -NoNewWindow -PassThru `
        -RedirectStandardOutput $log -RedirectStandardError "$log.err"
}

function Warte([System.Diagnostics.Process]$p, [int]$sekunden) {
    if (-not $p.WaitForExit($sekunden * 1000)) { $p.Kill(); Write-Host "   Zeitlimit $sekunden s überschritten" }
}

function Log-Text([string]$log) {
    $text = ''
    foreach ($f in @($log, "$log.err")) { if (Test-Path $f) { $text += (Get-Content $f -Raw) } }
    return $text
}

function Einzeln([string]$name, [int]$limit, [string]$muster, [string[]]$argumente) {
    Write-Host ">> $name"
    $log = Join-Path $logs "$name.log"
    $p = Start-Lauf $argumente $log
    Warte $p $limit
    $text = Log-Text $log
    $zeile = ($text -split "`n") | Where-Object { $_ -match $muster } | Select-Object -Last 1
    if ($zeile) {
        Write-Host $zeile
        if ($Exe -and $text -match 'Failed to instantiate an autoload') { Write-Host '   Autoload im Export kaputt'; $fehler.Add($name) }
    } else {
        ($text -split "`n") | Select-Object -Last 20 | Write-Host
        $fehler.Add($name)
    }
}


foreach ($t in $Tests) {
    switch ($t) {
        'smoke'        { Einzeln 'smoke' 300 'SMOKE-TEST OK' @('--smoke-test') }
        'ui'           { Einzeln 'ui-3' 300 'UI-TEST OK' @('--ui-test', '--players=3', '--seed=3'); Einzeln 'ui-8' 300 'UI-TEST OK' @('--ui-test', '--players=8', '--seed=3'); Einzeln 'ui-aufnahme' 300 'AUFNAHME OK' @('--ui-test', '--players=4', '--seed=5', '--aufnahme', '--hochformat') }
        'leistung'     { Einzeln 'leistung' 120 'SPIELTEST leistung OK' @('--spieltest=leistung', '--fall=plaedoyer', '--players=8', '--seed=2', '--sekunden=2') }
        'bewegung'     { Einzeln 'bewegung' 300 'SPIELTEST bewegung OK' @('--spieltest=bewegung', '--players=8', '--seed=3') }
        'steam'        { Einzeln 'steam' 60 'STEAM-TEST OK' @('--steam-test') }
        'chaos'        { Einzeln 'chaos' 300 'CHAOS-TEST OK' @('--test-lobby=6'); Einzeln 'chaos-leitung' 300 'CHAOS-TEST OK' @('--test-lobby=5', '--delay=80', '--jitter=60') }
        'netz'         { Einzeln 'netz-3' 300 'NETZ-TEST OK' @('--net-test=3'); Einzeln 'netz-8' 300 'NETZ-TEST OK' @('--net-test=8') }
        default        { Write-Host "Unbekannter Test: $t"; $fehler.Add($t) }
    }
}

if ($fehler.Count -gt 0) {
    Write-Host "SPIELTESTS FEHLER: $($fehler -join ' ') (Logs in $logs\)"
    exit 1
}
Write-Host "SPIELTESTS OK: $($Tests -join ' ')"
