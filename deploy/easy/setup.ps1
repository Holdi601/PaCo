# PaCo – Einrichtung des Servers unter Windows mit Docker Desktop. Start: Doppelklick auf setup.cmd.
# Kann jederzeit erneut ausgeführt werden (z. B. für Updates): vorhandene Einstellungen und Schlüssel bleiben erhalten.
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
[Console]::OutputEncoding = [Text.Encoding]::UTF8

function Say($text = '') { Write-Host $text }
function Step($text) { Write-Host ''; Write-Host "== $text ==" -ForegroundColor Cyan }
function Ask($question, $default) {
    $hint = if ($default) { " [$default]" } else { '' }
    $a = Read-Host "$question$hint"
    if ([string]::IsNullOrWhiteSpace($a)) { $default } else { $a.Trim() }
}
function New-Secret([int]$bytes) {
    $b = New-Object byte[] $bytes
    [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($b)
    [Convert]::ToBase64String($b)
}
$envFile = Join-Path $PSScriptRoot '.env'
$cfg = [ordered]@{ PACO_DOMAIN = ''; DUCKDNS_TOKEN = ''; PACO_ADMIN = ''; PACO_PORT = '8790'; PACO_NTFY_PORT = '8792'; PACO_TZ = 'Europe/Berlin'
                   PACO_VERSION = 'latest'; PACO_MASTER_KEY = ''; PACO_NTFY_TOKEN = '' }
if (Test-Path $envFile) {
    Get-Content $envFile | Where-Object { $_ -match '^\s*([A-Z_]+)=(.*)$' } | ForEach-Object { $cfg[$matches[1]] = $matches[2] }
}
function Save-Env {
    $lines = @('# PaCo – erzeugt von setup.ps1. ENTHÄLT GEHEIME SCHLÜSSEL: nicht weitergeben, Kopie im Passwort-Manager aufbewahren.')
    $lines += $cfg.GetEnumerator() | ForEach-Object { "$($_.Key)=$($_.Value)" }
    [IO.File]::WriteAllLines($envFile, $lines, (New-Object Text.UTF8Encoding $false))
}
function Compose { docker compose @args; if ($LASTEXITCODE -ne 0) { throw "docker compose $($args -join ' ') ist fehlgeschlagen" } }

Step 'Docker prüfen'
docker version --format '{{.Server.Version}}' *> $null
if ($LASTEXITCODE -ne 0) {
    Say 'Docker Desktop läuft nicht oder ist nicht installiert.'
    Say '1. Docker Desktop installieren: https://www.docker.com/products/docker-desktop/ (für Familien kostenlos)'
    Say '2. Docker Desktop starten und warten, bis unten links „Engine running“ steht'
    Say '3. setup.cmd noch einmal starten'
    Start-Process 'https://www.docker.com/products/docker-desktop/'
    exit 1
}
Say 'Docker läuft.'

Step 'Adresse im Internet (DuckDNS, kostenlos)'
Say 'Damit die PCs der Kinder den Server auch unterwegs erreichen, braucht er eine feste Adresse.'
Say '  1. https://www.duckdns.org öffnen und anmelden (z. B. mit einem Google- oder GitHub-Konto)'
Say '  2. Unter „domains“ einen Namen eintragen, z. B. familie-mueller-paco, und „add domain“ klicken'
Say '  3. Den „token“ oben auf der Seite kopieren'
Say 'Du nutzt DuckDNS schon für Home Assistant? Dann nimm denselben Token und lege nur einen ZWEITEN Namen für PaCo an.'
if (-not $cfg.PACO_DOMAIN) { Start-Process 'https://www.duckdns.org' }
while ($true) {
    $domain = (Ask 'DuckDNS-Name' ($cfg.PACO_DOMAIN -replace '\.duckdns\.org$', '')).ToLowerInvariant() -replace '\.duckdns\.org$', ''
    $token = Ask 'DuckDNS-Token' $cfg.DUCKDNS_TOKEN
    if ($domain -notmatch '^[a-z0-9-]+$' -or $token -notmatch '^[0-9a-f-]{36}$') { Say 'Name (nur a–z, 0–9, -) oder Token (36 Zeichen) sieht nicht richtig aus.'; continue }
    try { $r = (Invoke-WebRequest -UseBasicParsing -TimeoutSec 20 "https://www.duckdns.org/update?domains=$domain&token=$token").Content } catch { $r = 'keine Verbindung' }
    if ($r -eq 'OK') { break }
    Say "DuckDNS antwortet „$r“: Name oder Token stimmt nicht (der Name muss in deinem DuckDNS-Konto angelegt sein)."
}
$cfg.PACO_DOMAIN = "$domain.duckdns.org"; $cfg.DUCKDNS_TOKEN = $token
Say "OK – die Adresse ist $($cfg.PACO_DOMAIN)."

Step 'Dein Zugang'
while ($cfg.PACO_ADMIN -notmatch '^[^@\s]+@[^@\s]+\.[^@\s]+$') { $cfg.PACO_ADMIN = Ask 'Deine E-Mail-Adresse (zum Anmelden auf der PaCo-Seite)' $cfg.PACO_ADMIN }
if (-not $cfg.PACO_MASTER_KEY) { $cfg.PACO_MASTER_KEY = New-Secret 32 }
Save-Env

Step 'Router: Ports freigeben (UPnP)'
$ports = @([int]$cfg.PACO_PORT, [int]$cfg.PACO_NTFY_PORT)
& "$PSScriptRoot\upnp.ps1" -Ports $ports
if ($LASTEXITCODE -eq 0) {
    try {
        # Routers forget the forwarding after a restart – renew it every hour while this PC is on.
        $action = New-ScheduledTaskAction -Execute 'powershell.exe' -Argument "-NoProfile -WindowStyle Hidden -ExecutionPolicy Bypass -File `"$PSScriptRoot\upnp.ps1`" -Quiet -Ports $($ports -join ',')"
        $trigger = New-ScheduledTaskTrigger -Once -At (Get-Date).AddMinutes(5) -RepetitionInterval (New-TimeSpan -Hours 1)
        Register-ScheduledTask -TaskName 'PaCo Portfreigabe' -Action $action -Trigger $trigger -Force | Out-Null
        Say 'Die Freigabe wird stündlich erneuert (Aufgabenplanung: „PaCo Portfreigabe“).'
    } catch { Say 'Hinweis: Die stündliche Erneuerung konnte nicht eingerichtet werden – nach einem Router-Neustart setup.cmd erneut starten.' }
} else {
    Say "Ohne UPnP: Im Router die TCP-Ports $($ports -join ' und ') an diesen PC weiterleiten (Anleitung in LIESMICH.md)."
    if ((Ask 'Trotzdem weitermachen? (j/n)' 'j') -ne 'j') { exit 1 }
}

Step 'PaCo herunterladen und starten'
Say 'Beim ersten Mal holt PaCo ein Zertifikat für die Adresse – das dauert 2–5 Minuten.'
Compose pull --quiet --ignore-pull-failures
try { Compose up -d } catch {
    Say 'Start fehlgeschlagen. Die letzten Meldungen:'
    docker compose logs --tail 30 duckdns
    exit 1
}

Step 'Push-Benachrichtigungen einrichten'
if (-not $cfg.PACO_NTFY_TOKEN) {
    $pw = New-Secret 24
    docker compose exec -T -e "NTFY_PASSWORD=$pw" ntfy ntfy user add --role=admin paco *> $null
    $out = docker compose exec -T ntfy ntfy token add paco 2>&1 | Out-String
    if ($out -match '(tk_[A-Za-z0-9]+)') {
        $cfg.PACO_NTFY_TOKEN = $matches[1]; Save-Env
        Compose up -d paco
        Say 'Push ist eingerichtet.'
    } else { Say 'Push konnte nicht eingerichtet werden – setup.cmd später erneut starten.' }
} else { Say 'Push war schon eingerichtet.' }

Step 'Dein Konto anlegen'
$loginPw = $null
for ($i = 0; $i -lt 6 -and -not $loginPw; $i++) {
    Start-Sleep -Seconds 10
    $out = docker compose exec -T paco dotnet PaCo.Server.dll admin-create $cfg.PACO_ADMIN 2>&1 | Out-String
    if ($out -match 'Vorläufiges Passwort:\s*(\S+)') { $loginPw = $matches[1] }
    elseif ($out -match 'existiert bereits') { $loginPw = '(unverändert – dein bisheriges Passwort)'; }
}

$url = "https://$($cfg.PACO_DOMAIN):$($cfg.PACO_PORT)"
Step 'Fertig'
Say "PaCo-Seite:  $url"
Say "Anmelden:    $($cfg.PACO_ADMIN)"
if ($loginPw) { Say "Passwort:    $loginPw" } else { Say 'Konto noch nicht angelegt – setup.cmd in ein paar Minuten erneut starten.' }
Say ''
Say 'Beim ersten Anmelden wählst du ein eigenes Passwort und richtest eine Authenticator-App ein.'
Say 'WICHTIG: Die Datei .env in diesem Ordner enthält den Hauptschlüssel. Kopiere ihren Inhalt in deinen'
Say '         Passwort-Manager – ohne ihn sind die gespeicherten Daten nach einer Neuinstallation verloren.'
Say 'Dieser PC muss eingeschaltet bleiben (Energieoptionen: kein Ruhezustand), Docker Desktop startet mit Windows.'
Say 'Test von außen: am Handy WLAN aus und die PaCo-Seite öffnen – sie muss mit Schloss-Symbol erscheinen.'
Start-Process $url
