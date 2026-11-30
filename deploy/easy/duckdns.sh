#!/bin/sh
# Runs in the acme.sh container: keeps the DuckDNS address pointing at this connection (every 5 minutes) and gets and
# renews the Let's Encrypt certificate via DNS (no port 80 needed). Writes /tls/fullchain.pem and /tls/key.pem.
set -u
D="${PACO_DOMAIN%.duckdns.org}"
FQDN="$D.duckdns.org"
log() { echo "$(date '+%Y-%m-%d %H:%M:%S') $*"; }
[ -n "$D" ] && [ -n "${DUCKDNS_TOKEN:-}" ] || { log "PACO_DOMAIN und DUCKDNS_TOKEN in .env eintragen (setup ausführen)"; exit 1; }
export DuckDNS_Token="$DUCKDNS_TOKEN"

update() {
  r=$(curl -fsS --max-time 20 "https://www.duckdns.org/update?domains=$D&token=$DUCKDNS_TOKEN" 2>&1) || r="keine Verbindung"
  [ "$r" = "OK" ] || log "DuckDNS-Aktualisierung fehlgeschlagen: $r – Name und Token prüfen"
}

install() {
  acme.sh --install-cert -d "$FQDN" --ecc --fullchain-file /tls/fullchain.pem --key-file /tls/key.pem >/dev/null || return 1
  # PaCo and ntfy run as user 1000 and only read the files.
  chown "${PACO_UID:-1000}" /tls/fullchain.pem /tls/key.pem
  chmod 644 /tls/fullchain.pem
  chmod 600 /tls/key.pem
}

# Fresh Docker volumes belong to root – ntfy runs as user 1000 and must write its database.
chown "${PACO_UID:-1000}" /ntfy-data 2>/dev/null

update
if ! acme.sh --list | grep -q "$FQDN"; then
  log "Hole das Zertifikat für $FQDN (dauert 2–5 Minuten) …"
  # Let's Encrypt allows only a few failed tries per hour – so wait 20 minutes between tries.
  until acme.sh --issue --server letsencrypt --dns dns_duckdns -d "$FQDN" --dnssleep 90; do
    log "Zertifikat noch nicht bekommen – neuer Versuch in 20 Minuten"
    sleep 1200
    update
  done
fi
install && log "Bereit: https://$FQDN"

n=0
while true; do
  sleep 300
  update
  n=$((n + 1))
  if [ $((n % 144)) -eq 0 ]; then   # twice a day: renews when less than 30 days are left
    acme.sh --cron >/dev/null 2>&1
    install
  fi
done
