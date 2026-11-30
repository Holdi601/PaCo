#!/bin/sh
# PaCo – Einrichtung des Servers unter Linux (Docker mit Compose-Plugin). Start: sh setup.sh
# (als Benutzer in der Gruppe "docker" oder mit sudo). Kann jederzeit erneut ausgeführt werden, z. B. für Updates:
# vorhandene Einstellungen und Schlüssel bleiben erhalten.
set -eu
cd "$(dirname "$0")"
ENV=.env

say() { printf '%s\n' "$*"; }
step() { printf '\n== %s ==\n' "$*"; }
ask() { # ask VAR "Frage" default
  printf '%s%s: ' "$2" "${3:+ [$3]}"; read -r a || { say ""; say "Abgebrochen."; exit 1; }
  eval "$1=\${a:-\$3}"
}
get() { [ -f "$ENV" ] && sed -n "s/^$1=//p" "$ENV" | tail -n 1 || true; }
secret() { head -c "$1" /dev/urandom | base64 | tr -d '\n'; }
save() {
  umask 077
  {
    say "# PaCo – erzeugt von setup.sh. ENTHÄLT GEHEIME SCHLÜSSEL: nicht weitergeben, Kopie im Passwort-Manager aufbewahren."
    for k in PACO_DOMAIN DUCKDNS_TOKEN PACO_ADMIN PACO_PORT PACO_NTFY_PORT PACO_TZ PACO_VERSION PACO_MASTER_KEY PACO_NTFY_TOKEN COMPOSE_PROFILES; do
      eval "say \"$k=\${$k}\""
    done
  } > "$ENV"
}

PACO_DOMAIN=$(get PACO_DOMAIN); DUCKDNS_TOKEN=$(get DUCKDNS_TOKEN); PACO_ADMIN=$(get PACO_ADMIN)
PACO_PORT=$(get PACO_PORT); PACO_PORT=${PACO_PORT:-8790}
PACO_NTFY_PORT=$(get PACO_NTFY_PORT); PACO_NTFY_PORT=${PACO_NTFY_PORT:-8792}
PACO_TZ=$(get PACO_TZ); PACO_TZ=${PACO_TZ:-$(cat /etc/timezone 2>/dev/null || echo Europe/Berlin)}
PACO_VERSION=$(get PACO_VERSION); PACO_VERSION=${PACO_VERSION:-latest}
PACO_MASTER_KEY=$(get PACO_MASTER_KEY); PACO_NTFY_TOKEN=$(get PACO_NTFY_TOKEN); COMPOSE_PROFILES=$(get COMPOSE_PROFILES)

step "Docker prüfen"
if ! docker compose version >/dev/null 2>&1; then
  say "Docker mit Compose fehlt oder ist für diesen Benutzer nicht erlaubt."
  say "Installation: https://docs.docker.com/engine/install/ – danach: sudo usermod -aG docker \$USER (neu anmelden)"
  exit 1
fi
say "Docker läuft."

step "Adresse im Internet (DuckDNS, kostenlos)"
say "  1. https://www.duckdns.org öffnen und anmelden (z. B. mit einem Google- oder GitHub-Konto)"
say "  2. Unter „domains“ einen Namen eintragen, z. B. familie-mueller-paco, und „add domain“ klicken"
say "  3. Den „token“ oben auf der Seite kopieren"
say "Du nutzt DuckDNS schon für Home Assistant? Dann denselben Token nehmen und nur einen ZWEITEN Namen für PaCo anlegen."
while :; do
  ask d "DuckDNS-Name" "${PACO_DOMAIN%.duckdns.org}"; d=$(printf '%s' "${d%.duckdns.org}" | tr 'A-Z' 'a-z')
  ask t "DuckDNS-Token" "$DUCKDNS_TOKEN"
  if ! printf '%s' "$d" | grep -Eq '^[a-z0-9-]+$' || ! printf '%s' "$t" | grep -Eq '^[0-9a-f-]{36}$'; then
    say "Name (nur a–z, 0–9, -) oder Token (36 Zeichen) sieht nicht richtig aus."; continue
  fi
  r=$(curl -fsS --max-time 20 "https://www.duckdns.org/update?domains=$d&token=$t" 2>/dev/null || echo "keine Verbindung")
  [ "$r" = "OK" ] && break
  say "DuckDNS antwortet „$r“: Name oder Token stimmt nicht (der Name muss in deinem DuckDNS-Konto angelegt sein)."
done
PACO_DOMAIN="$d.duckdns.org"; DUCKDNS_TOKEN=$t
say "OK – die Adresse ist $PACO_DOMAIN."

step "Dein Zugang"
until printf '%s' "$PACO_ADMIN" | grep -Eq '^[^@ ]+@[^@ ]+\.[^@ ]+$'; do ask PACO_ADMIN "Deine E-Mail-Adresse (zum Anmelden auf der PaCo-Seite)" "$PACO_ADMIN"; done
[ -n "$PACO_MASTER_KEY" ] || PACO_MASTER_KEY=$(secret 32)
save

step "Router: Ports freigeben (UPnP)"
docker compose pull --quiet --ignore-pull-failures
if docker compose run --rm --no-deps upnp upnp --check --port "$PACO_PORT" --port "$PACO_NTFY_PORT"; then
  COMPOSE_PROFILES=upnp   # keeps the forwarding alive (renewed every 20 minutes)
  say "Die Ports werden automatisch freigegeben und regelmäßig erneuert."
else
  say "Ohne UPnP: Im Router die TCP-Ports $PACO_PORT und $PACO_NTFY_PORT an diesen Rechner weiterleiten (siehe LIESMICH.md)."
  ask go "Trotzdem weitermachen? (j/n)" "j"; [ "$go" = "j" ] || exit 1
fi
save

step "PaCo starten"
say "Beim ersten Mal holt PaCo ein Zertifikat für die Adresse – das dauert 2–5 Minuten."
if ! docker compose up -d; then
  say "Start fehlgeschlagen. Die letzten Meldungen:"; docker compose logs --tail 30 duckdns; exit 1
fi

step "Push-Benachrichtigungen einrichten"
if [ -z "$PACO_NTFY_TOKEN" ]; then
  docker compose exec -T -e "NTFY_PASSWORD=$(secret 24)" ntfy ntfy user add --role=admin paco >/dev/null 2>&1 || true
  PACO_NTFY_TOKEN=$(docker compose exec -T ntfy ntfy token add paco 2>&1 | grep -o 'tk_[A-Za-z0-9]*' | head -n 1 || true)
  if [ -n "$PACO_NTFY_TOKEN" ]; then save; docker compose up -d paco; say "Push ist eingerichtet."
  else say "Push konnte nicht eingerichtet werden – setup.sh später erneut starten."; fi
else say "Push war schon eingerichtet."; fi

step "Dein Konto anlegen"
login_pw=""
i=0
while [ $i -lt 6 ] && [ -z "$login_pw" ]; do
  sleep 10; i=$((i + 1))
  out=$(docker compose exec -T paco dotnet PaCo.Server.dll admin-create "$PACO_ADMIN" 2>&1 || true)
  login_pw=$(printf '%s\n' "$out" | sed -n 's/^Vorläufiges Passwort:[[:space:]]*//p')
  printf '%s' "$out" | grep -q "existiert bereits" && login_pw="(unverändert – dein bisheriges Passwort)"
done

step "Fertig"
say "PaCo-Seite:  https://$PACO_DOMAIN:$PACO_PORT"
say "Anmelden:    $PACO_ADMIN"
if [ -n "$login_pw" ]; then say "Passwort:    $login_pw"; else say "Konto noch nicht angelegt – setup.sh in ein paar Minuten erneut starten."; fi
say ""
say "Beim ersten Anmelden wählst du ein eigenes Passwort und richtest eine Authenticator-App ein."
say "WICHTIG: Die Datei .env in diesem Ordner enthält den Hauptschlüssel. Kopiere ihren Inhalt in deinen"
say "         Passwort-Manager – ohne ihn sind die gespeicherten Daten nach einer Neuinstallation verloren."
say "Test von außen: am Handy WLAN aus und die PaCo-Seite öffnen – sie muss mit Schloss-Symbol erscheinen."
