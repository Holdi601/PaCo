# PaCo – opens the ports in the home router via UPnP (Windows; Docker Desktop cannot do it from inside a container).
# setup.ps1 runs it once and then every hour as a scheduled task (routers forget the forwarding after a restart).
#   -Check  only checks: router with UPnP found, own public IPv4 (no DS-Lite/CGNAT)?
param([int[]]$Ports = @(8790, 8792), [switch]$Check, [switch]$Quiet)
$ErrorActionPreference = 'Stop'

function Say($text) { if (-not $Quiet) { Write-Host $text } }
$types = 'urn:schemas-upnp-org:service:WANIPConnection:2', 'urn:schemas-upnp-org:service:WANIPConnection:1', 'urn:schemas-upnp-org:service:WANPPPConnection:1'

function Find-Services {
    $udp = New-Object System.Net.Sockets.UdpClient
    $udp.Client.ReceiveTimeout = 1000
    $group = New-Object System.Net.IPEndPoint ([System.Net.IPAddress]::Parse('239.255.255.250')), 1900
    foreach ($st in 'urn:schemas-upnp-org:device:InternetGatewayDevice:1', 'urn:schemas-upnp-org:device:InternetGatewayDevice:2') {
        $msg = [Text.Encoding]::ASCII.GetBytes("M-SEARCH * HTTP/1.1`r`nHOST: 239.255.255.250:1900`r`nMAN: `"ssdp:discover`"`r`nMX: 2`r`nST: $st`r`n`r`n")
        [void]$udp.Send($msg, $msg.Length, $group)
    }
    $seen = @{}; $found = @(); $end = (Get-Date).AddSeconds(4)
    while ((Get-Date) -lt $end) {
        $from = New-Object System.Net.IPEndPoint ([System.Net.IPAddress]::Any), 0
        try { $data = $udp.Receive([ref]$from) } catch { continue }
        $loc = ([Text.Encoding]::ASCII.GetString($data) -split "`r`n" | Where-Object { $_ -match '^LOCATION:\s*(http://\S+)' } | ForEach-Object { $matches[1] }) | Select-Object -First 1
        if (-not $loc -or $seen[$loc]) { continue }
        $seen[$loc] = $true
        $uri = [Uri]$loc
        if ($uri.Host -ne $from.Address.ToString()) { continue }   # only the device that answered
        try { [xml]$xml = (Invoke-WebRequest -UseBasicParsing -TimeoutSec 5 $loc).Content } catch { continue }
        $base = if ($xml.root.URLBase) { [Uri]$xml.root.URLBase } else { $uri }
        $socket = New-Object System.Net.Sockets.Socket ([System.Net.Sockets.AddressFamily]::InterNetwork), ([System.Net.Sockets.SocketType]::Dgram), ([System.Net.Sockets.ProtocolType]::Udp)
        $socket.Connect($uri.Host, 1900); $local = $socket.LocalEndPoint.Address.ToString(); $socket.Close()
        foreach ($t in $types) {
            foreach ($svc in $xml.GetElementsByTagName('service') | Where-Object { $_.serviceType -eq $t -and $_.controlURL }) {
                $url = New-Object Uri $base, $svc.controlURL
                if ($url.Host -eq $uri.Host -and -not ($found | Where-Object { $_.Url -eq $url })) { $found += [pscustomobject]@{ Url = $url; Type = $t; Local = $local } }
            }
        }
    }
    $udp.Close()
    return $found
}

function Invoke-Soap($svc, $action, $fields) {
    $inner = ($fields.GetEnumerator() | ForEach-Object { "<$($_.Key)>$([Security.SecurityElement]::Escape([string]$_.Value))</$($_.Key)>" }) -join ''
    $body = "<?xml version=`"1.0`"?><s:Envelope xmlns:s=`"http://schemas.xmlsoap.org/soap/envelope/`" s:encodingStyle=`"http://schemas.xmlsoap.org/soap/encoding/`"><s:Body><u:$action xmlns:u=`"$($svc.Type)`">$inner</u:$action></s:Body></s:Envelope>"
    try {
        [xml](Invoke-WebRequest -UseBasicParsing -TimeoutSec 10 -Method Post -Uri $svc.Url -Body $body -ContentType 'text/xml; charset="utf-8"' -Headers @{ SOAPAction = "`"$($svc.Type)#$action`"" }).Content
    } catch {
        $text = ''
        try { $text = (New-Object IO.StreamReader $_.Exception.Response.GetResponseStream()).ReadToEnd() } catch { }
        $code = if ($text -match '<errorCode>\s*(\d+)') { [int]$matches[1] } else { 0 }
        throw [pscustomobject]@{ Code = $code; Message = "$action fehlgeschlagen (Fehler $code)" }
    }
}

function Test-Public([string]$ip) {
    $b = ([System.Net.IPAddress]::Parse($ip)).GetAddressBytes()
    -not ($b[0] -in 0, 10, 127 -or ($b[0] -eq 100 -and $b[1] -ge 64 -and $b[1] -lt 128) -or ($b[0] -eq 169 -and $b[1] -eq 254) -or
          ($b[0] -eq 172 -and $b[1] -ge 16 -and $b[1] -lt 32) -or ($b[0] -eq 192 -and $b[1] -eq 168))
}

$services = @(Find-Services)
if ($services.Count -eq 0) {
    Say 'Kein Router mit UPnP gefunden. Im Router UPnP einschalten (FRITZ!Box: Heimnetz → Netzwerk → Netzwerkeinstellungen →'
    Say '„Statusinformationen über UPnP übertragen“) – oder die Ports von Hand freigeben.'
    exit 1
}
foreach ($svc in $services) {
    try {
        # Optional: some routers (e.g. Sagemcom) do not answer this – forwarding still works there.
        $ext = $null
        try { $ext = (Invoke-Soap $svc 'GetExternalIPAddress' ([ordered]@{})).GetElementsByTagName('NewExternalIPAddress') | Select-Object -First 1 } catch { }
        $public = -not $ext -or -not $ext.InnerText -or (Test-Public $ext.InnerText)
        if (-not $public) {
            Say 'Achtung: Der Anschluss hat keine eigene öffentliche IPv4-Adresse (vermutlich DS-Lite oder CGNAT).'
            Say 'Portfreigaben funktionieren dann nicht – beim Internetanbieter eine öffentliche IPv4 anfragen (oft kostenlos).'
        }
        if ($Check) { if ($public) { Say 'Router mit UPnP gefunden, öffentliche IPv4 vorhanden.' }; exit ([int](-not $public)) }
        foreach ($p in $Ports) {
            $mapping = [ordered]@{ NewRemoteHost = ''; NewExternalPort = $p; NewProtocol = 'TCP'; NewInternalPort = $p; NewInternalClient = $svc.Local
                                   NewEnabled = 1; NewPortMappingDescription = "PaCo $p"; NewLeaseDuration = 7200 }
            try { [void](Invoke-Soap $svc 'AddPortMapping' $mapping) }
            catch { if ($_.TargetObject.Code -eq 725) { $mapping.NewLeaseDuration = 0; [void](Invoke-Soap $svc 'AddPortMapping' $mapping) } else { throw } }
        }
        Say "Ports $($Ports -join ', ') (TCP) sind an diesen PC ($($svc.Local)) weitergeleitet."
        exit 0
    } catch {
        $code = $_.TargetObject.Code
        if ($code -eq 606) { Say 'Der Router erlaubt diesem PC keine Portfreigaben. FRITZ!Box: Internet → Freigaben → diesen PC auswählen →'; Say '„Selbstständige Portfreigaben für dieses Gerät erlauben“.'; exit 1 }
        if ($code -eq 718) { Say 'Der Port ist im Router schon an ein anderes Gerät freigegeben – dort die alte Freigabe löschen.'; exit 1 }
    }
}
Say 'UPnP-Portfreigabe hat nicht geklappt – bitte die Ports von Hand im Router freigeben.'
exit 1
