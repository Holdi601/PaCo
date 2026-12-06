<#
.SYNOPSIS
    Sets up PaCo on the child's Android phone via USB – without a factory reset.

.DESCRIPTION
    Run on a Windows PC with the phone connected by USB (USB debugging switched on in the phone's developer options).
    Android only allows this while NO account (Google, Samsung, …) is on the phone – remove them first, they can be
    added again right afterwards.

    Steps: get Android's "adb" tool (official Google download, if not installed), download PaCo-Kind.apk from your
    PaCo server, install it, allow usage access, notification access and the PaCo accessibility service (keyword
    alarms), make PaCo the device owner. PaCo then opens on the phone with the
    server address and pairing code filled in – tap "Verbinden".

    Download it from the PaCo website (Geräte → Handy des Kindes hinzufügen → Einrichtungs-Code erstellen): server
    address and pairing code are then already filled in. Otherwise the script asks for them.

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File PaCo-Handy-USB.ps1
#>
param(
    # Filled in when the script is downloaded from the PaCo website.
    [string]$Server = '__PACO_SERVER__',
    [string]$Code = '__PACO_CODE__'
)

$ErrorActionPreference = 'Stop'
if ($Server -like '__PACO*') { $Server = Read-Host 'Adresse des PaCo-Servers (https://…)' }
if ($Code -like '__PACO*') { $Code = Read-Host 'Kopplungscode von der PaCo-Website' }
$Package = 'app.paco.child'
$Server = $Server.Trim().TrimEnd('/')
if ($Server -notmatch '^https://') { throw 'Die Serveradresse muss mit https:// beginnen.' }

function Find-Adb {
    $cmd = Get-Command adb -ErrorAction SilentlyContinue
    if ($cmd) { return $cmd.Source }
    foreach ($p in @("$env:LOCALAPPDATA\Android\Sdk\platform-tools\adb.exe", "$env:LOCALAPPDATA\PaCo\platform-tools\adb.exe")) {
        if (Test-Path $p) { return $p }
    }
    Write-Host 'Lade Android-Werkzeuge (adb) von Google …'
    $dir = "$env:LOCALAPPDATA\PaCo"
    New-Item -ItemType Directory -Force $dir | Out-Null
    $zip = Join-Path $dir 'platform-tools.zip'
    Invoke-WebRequest -UseBasicParsing 'https://dl.google.com/android/repository/platform-tools-latest-windows.zip' -OutFile $zip
    Expand-Archive $zip -DestinationPath $dir -Force
    Remove-Item $zip
    $adb = Join-Path $dir 'platform-tools\adb.exe'
    $s = Get-AuthenticodeSignature $adb
    if ($s.Status -ne 'Valid' -or $s.SignerCertificate.Subject -notmatch 'Google') {
        Remove-Item -Recurse -Force (Join-Path $dir 'platform-tools')
        throw 'adb.exe ist nicht von Google signiert – abgebrochen.'
    }
    return $adb
}

function Invoke-Adb {
    param([Parameter(ValueFromRemainingArguments = $true)][string[]]$Rest)
    $out = & $script:Adb @Rest 2>&1 | Out-String
    if ($LASTEXITCODE -ne 0) { throw "adb $($Rest -join ' '): $out" }
    return $out
}

$script:Adb = Find-Adb
Write-Host 'Warte auf das Handy (USB-Debugging am Handy erlauben, falls gefragt) …'
& $script:Adb wait-for-device

$accounts = Invoke-Adb shell dumpsys account
if ($accounts -match 'Accounts:\s*[1-9]') {
    Write-Warning 'Auf dem Handy sind noch Konten (z. B. Google). Android erlaubt die Einrichtung erst, wenn sie entfernt sind: Einstellungen → Konten. Danach das Skript erneut starten.'
    exit 1
}

$apk = Join-Path $env:TEMP 'PaCo-Kind.apk'
Write-Host "Lade PaCo von $Server …"
Invoke-WebRequest -UseBasicParsing "$Server/download/paco-kind.apk" -OutFile $apk

Write-Host 'Installiere PaCo …'
Invoke-Adb install -r $apk | Out-Null
Remove-Item $apk
# Which app is in front (time per app, phone calls do not count) – a special permission only granted from outside.
Invoke-Adb shell appops set $Package GET_USAGE_STATS allow | Out-Null
# Keyword alarms: reading notifications (chat messages) and the text on the screen (PaCo's accessibility service, it
# only works when the parents switch on checking the visible window text). Neither can be granted by the device owner itself.
Invoke-Adb shell cmd notification allow_listener "$Package/$Package.ChatListener" | Out-Null
$a11y = (Invoke-Adb shell settings get secure enabled_accessibility_services).Trim()
$mine = "$Package/$Package.ScreenText"
if ($a11y -eq 'null' -or $a11y -eq '') { $a11y = $mine } elseif ($a11y -notmatch [regex]::Escape($mine)) { $a11y = "$a11y`:$mine" }
Invoke-Adb shell settings put secure enabled_accessibility_services $a11y | Out-Null
Invoke-Adb shell settings put secure accessibility_enabled 1 | Out-Null
# Open PaCo with server and code filled in (kept until PaCo is device owner).
Invoke-Adb shell am start -n "$Package/.MainActivity" --es server $Server --es code $Code | Out-Null

Write-Host 'Mache PaCo zur Geräteverwaltung …'
$out = & $script:Adb shell dpm set-device-owner "$Package/.AdminReceiver" 2>&1 | Out-String
if ($out -notmatch 'Success') {
    Write-Warning "Android lehnt ab: $out"
    Write-Warning 'Häufige Ursachen: noch ein Konto auf dem Handy, ein zweiter Benutzer/Gastmodus, oder es gibt schon eine Geräteverwaltung.'
    exit 1
}
Write-Host ''
Write-Host 'Fertig. Am Handy in PaCo auf „Verbinden“ tippen und auswählen, wem das Handy gehört.' -ForegroundColor Green
Write-Host 'USB-Debugging wird von PaCo jetzt abgeschaltet, das Handy kann abgesteckt werden. Konten können wieder hinzugefügt werden.'
