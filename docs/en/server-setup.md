<!-- translated from docs/server-setup.md @ 807016604baa73ef – edit the German source, not this file -->

# Server einrichten

The PaCo server runs as a Docker container on a home server/NAS running Linux. It handles HTTPS itself, so a
reverse proxy isn't needed.

> **Easier way:** For Windows (Docker Desktop) and Linux, there is a ready-made image and a setup script that automatically configures the
> DuckDNS address, Let's Encrypt certificate, UPnP port forwarding, push notifications and the first access:
> [deploy/easy](easy-setup.md) (available as `PaCo-Server-Einfach.zip` with each release). The guide here is the
> manual method, e.g. using your own certificate.

## Requirements

- Linux server with Docker and Docker Compose
- An address under which the server is accessible from the internet, e.g. DynDNS such as DuckDNS
- A valid TLS certificate for this address as PEM files (certificate chain and private key), e.g. from
  Let's Encrypt via `acme.sh` using DNS challenge
- A free TCP port forwarded to the server on your router (default: `8790`)

> A certificate applies to the **name**, not the port. If you already have a certificate for your domain, e.g. for
> another service, PaCo can use the same files in a **read-only** manner.

## 1. Get the code and configure it

```bash
git clone <repo-url> paco && cd paco
cp deploy/.env.example deploy/.env
nano deploy/.env
```

| Variable | Meaning |
|---|---|
| `PACO_PUBLIC_URL` | Address that the children's PCs use to reach the server, e.g. `https://meinname.duckdns.org:8790` |
| `PACO_PORT` | Port on the host (router port forwarding to this port) |
| `PACO_TLS_DIR` | Folder containing the PEM files (mounted read-only) |
| `PACO_TLS_CERT` / `PACO_TLS_KEY` | Filenames of the certificate chain and key in this folder |
| `PACO_DATA_DIR` | Data folder (database, signing keys). **Back it up!** |
| `PACO_UID` / `PACO_GID` | User who owns the data folder and can read the TLS files (`id -u`, `id -g`) |
| `PACO_MASTER_KEY` | **Master key** (`openssl rand -base64 32`). Encrypts all stored secrets (2FA, emergency codes, family keys, signing keys). Deliberately **not** located in the data folder – a copy of the data folder alone is therefore worthless. Additionally store it in your password manager. |

```bash
mkdir -p /pfad/zu/paco-data        # muss PACO_UID gehören
```

## 2. Getting started

```bash
docker compose -f deploy/docker-compose.yml up -d --build
docker logs -f paco
```

The build takes a few minutes the first time. It builds the server **and** the Windows installer.

On first start, the server generates the **signature key** `policy-signing-key.pem` in the data folder. All children's PCs
trust exactly this key. If it is lost, all devices must be paired again, so it belongs in the
backup (see [Operations](operations.md)).

## Push notifications (ntfy)

The Compose stack also starts its own [ntfy](https://ntfy.sh) server (container `paco-ntfy`). Once only:

```bash
# in deploy/.env: PACO_NTFY_PUBLIC_URL=https://<adresse>:8792, PACO_NTFY_DIR=/pfad/zu/paco-ntfy
docker compose -f deploy/docker-compose.yml up -d ntfy
docker exec -it paco-ntfy ntfy user add --role=admin paco     # Passwort vergeben (wird nicht weiter gebraucht)
docker exec paco-ntfy ntfy token add paco                     # Token → PACO_NTFY_TOKEN in deploy/.env
docker compose -f deploy/docker-compose.yml up -d
```

Anonymous users can only **read**; messages are sent using PaCo's token. Each family is assigned a secret, random
topic. Parents set up the app via **mobile notifications** on the website (instructions with QR code).

## Optional: Guardian on the Home Network

If children's PCs are (at least sometimes) on the **same network as the server**, a small additional container
(`paco-lan-watch`) can report when a PC is switched on there but PaCo remains silent – for example, because it has been
turned off or another operating system has been started. Parents will then receive a push notification after 15 minutes
(can be disabled per device). The watcher is of no use for PCs on other networks – instead, there is a warning after
a few days without contact.

```bash
# in deploy/.env:
PACO_LAN_TOKEN=$(openssl rand -hex 32)     # Wert eintragen, nicht den Befehl
COMPOSE_PROFILES=lan
# optional: PACO_LAN_INTERFACE=eth0         (Standard: Netzwerkkarte mit der Standardroute)
docker compose -f deploy/docker-compose.yml up -d --build
docker logs paco-lan-watch                 # „PaCo-LAN-Wächter gestartet: Netzwerk an …“
```

How it works: The Watcher queries every minute via ARP which hardware addresses (MAC) respond in the network – ARP
responds to every powered-on device, even behind the Windows Firewall. It therefore runs in the host network with the
only permission `NET_RAW` and sends only the list of addresses (with token) to PaCo. PaCo compares them with
the addresses reported by your own PCs and stores nothing about other devices. Before sleep mode, the PC briefly
deregisters so that a network card still responding during sleep doesn't trigger a false alarm. The waiting time can be changed using
`PaCo__LanSilentMinutes`.

## 3. Router

Forward the TCP ports `PACO_PORT` (website, default 8790) and `PACO_NTFY_PORT` (push, default 8792) to the server. Test from outside, e.g. from your phone without Wi-Fi:
`https://<adresse>:8790` must display the login page with a valid padlock icon.

## 4. Create a Super-Admin

```bash
docker exec -it paco dotnet PaCo.Server.dll admin-create du@example.org
```

The output contains a **temporary password**. On your first login, you must:

1. set your own password (at least 12 characters) and
2. set up an authenticator app (Google Authenticator, Microsoft Authenticator, Aegis …) and note down the emergency codes.

Lost access? `admin-reset` resets the password and 2FA:

```bash
docker exec -it paco dotnet PaCo.Server.dll admin-reset du@example.org
```

## 5. Invite parents

**Administration → Invite parents**: Enter the name, email address and family (new or existing) and send the generated link
via a messenger app, for example. The link is valid for 7 days and can only be used once. This allows the parents to set their password
and configure 2FA.

## Updates

```bash
git pull
docker compose -f deploy/docker-compose.yml up -d --build
```

Database changes are applied automatically on startup. You update the children's PCs by running the new
installer on the PC and selecting **Update** (see [Children's PC](client-install.md)).
