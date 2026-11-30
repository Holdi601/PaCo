<!-- translated from deploy/easy/LIESMICH.md @ f542a21dfcf88222 – edit the German source, not this file -->

# PaCo-Server – easy setup

For parents without technical knowledge: The server runs on a PC or small home server that should ideally be always on
(Windows PC, Linux computer, Raspberry Pi 4/5, NAS with Docker). A script asks for everything needed. It sets up the address, certificate,
port forwarding and push notifications itself.

## What you need

- **Docker**: on Windows [Docker Desktop](https://www.docker.com/products/docker-desktop/), on Linux Docker with Compose
- **A free DuckDNS account**: [duckdns.org](https://www.duckdns.org), sign up e.g. with Google or GitHub.
  There you create a name, e.g. `familie-mueller-paco`, and copy the **Token**.
  - **You already have DuckDNS for Home Assistant?** Then use the same token and simply create a *second* name for
    PaCo (up to 5 names are free). Home Assistant continues to run unchanged.
- **A router with UPnP**, or you open two ports manually (see below).

## Setup

1. Store this folder somewhere permanent, e.g. `C:\PaCo-Server` or `~/paco-server`.
2. Start:
   - **Windows**: Double-click on **`setup.cmd`**
   - **Linux**: `sh setup.sh`
3. Enter the DuckDNS name, token and your email address. After 2–5 minutes the script displays the address of the PaCo page
   and your temporary password.
4. **Important:** Copy the contents of the `.env` file into your password manager. It contains the master key.

After that, you log in to the PaCo page, create the children's profiles and install PaCo on their PCs.

## Router

The script opens ports **8790** (PaCo) and **8792** (Push) via UPnP. If this doesn't work:

- **FRITZ!Box**: Enable *Home Network → Network → Network settings →* “Transmit status information over UPnP”,
  and under *Internet → Sharing →* set “Allow independent port forwarding for this device” for the server PC.
  Or create two manual port forwards (TCP 8790 and 8792) for this PC there.
- **Other routers**: Look for “UPnP” or “Port forwarding” in the manual.
- If the script reports **“no own public IPv4”** (DS-Lite/CGNAT, e.g. with some cable and fibre connections),
  the server cannot be reached from outside. Request a public IPv4 address from your provider; this is often free.

## Good to know

- **Updates**: Start `setup.cmd` or `setup.sh` again. The new image is fetched, settings are retained.
- **The server PC should stay on.** If it is off, the last known rules apply on the children's PCs.
  Changes and notifications only arrive when it is running again. Disable hibernation in the power plan under Windows.
  Docker Desktop starts automatically after logging into Windows.
- **Data** is stored in Docker volumes (`paco-server_paco-data` etc.), not in this folder. Delete only with `docker compose down -v`.
- **Problems**: `docker compose logs duckdns` shows the address and certificate, `docker compose logs paco` shows the server.
