<!-- translated from docs/operations.md @ 9dff23a287b2e854 – edit the German source, not this file -->

# Operation, Troubleshooting, Backup

## Logs

**Server**

```bash
docker logs --tail 200 -f paco
```

Logins (including failed ones, with IP), account locks, invitations, pairings and errors are logged.
The logs rotate automatically (5 × 10 MB).

**Children's PC**

`C:\ProgramData\PaCo\paco.log` (readable only by administrators, rotates at 2 MB). It contains, among other things:

- Service start and version, detected child sessions, agent start and connection
- every lock, release, logoff and warning with reason
- sync errors (server unreachable …)
- accepted or rejected rules

Important events (locked, logged off, wrong code, clock tampered with, agent error) are additionally reported to the server.
They appear on the website under the child's **Statistics** and as a warning in the **Overview**.

**On the website:**

- **Devices → 📋 Log** (parents): all events from the PC, filterable by *possible bypass attempts*
  (clock tampered with, wrong code, blocked program started, safe mode, usage without internet,
  session program terminated …) and *technical errors*. With **“Retrieve diagnostic log”**, the PC uploads the last
  entries of its `paco.log` (stored encrypted, the last 3 are retained).
- **Administration → 🩺 Device Status** (Super Admin): version, last contact and technical errors for all devices, without
  child data.

Client errors are automatically reported to the server, at most 20 per hour and device.

Service status on the PC (Admin PowerShell):

```powershell
Get-Service PaCo
Get-Content C:\ProgramData\PaCo\paco.log -Tail 50
```

## Common Problems

| Problem | Cause / Solution |
|---|---|
| Device “offline” on the website | PC is off or no internet. Look for “Sync failed” in the log. Rules still apply. |
| “+15 Min” doesn't work | The PC is offline. Give the child an **unlock code** instead. |
| Child is not monitored | Website → Devices: Is the Windows account assigned to the child? |
| Warning “Administrator rights” | Convert the child's account to a standard account (Settings → Accounts → Family & other users). |
| Pairing code invalid | It is valid for 24 h and can only be used once. Download a new installer from the website. |
| SmartScreen warning during setup | The program is not signed: *More info → Run anyway*. |

## Client Updates

1. **Publish new version** (Developer): increase `<Version>` in `Directory.Build.props`, commit,
   set tag and push (`git tag v1.2.0 && git push --tags`). GitHub Actions tests, builds `PaCo-Setup.exe` and
   creates a release with the SHA-256 checksum.
   Then **sign** on the developer PC: `dotnet run tools/release/sign.cs -- release 1.2.0`. The private
   key is stored only there (encrypted for the Windows user); the server only accepts signed releases –
   a compromised GitHub account alone cannot bring software onto the children's PCs.
2. **Fetch on the server** (Super Admin): *Administration → Check GitHub for updates*. The server downloads the
   release, verifies the checksum and offers the version immediately, also for new installations.
3. **Distribute**: *Administration → Update all devices* or per device by parents under
   *Devices → Install update*.

Security: The children's PCs download updates **only from your server**. Each update comes with a manifest
(version, SHA-256, size), which the server signs with its signing key. The PC verifies signature and checksum,
replaces the program atomically and restarts the service. If the new version does not start, the previous one is
automatically restored.

## Backup

`deploy/backup/backup.sh` backs up the **entire installation** encrypted to an SMB share every night
(e.g. a second NAS): the PaCo directory including `deploy/.env` (all credentials and the master key), the
data folder (database – copied consistently while running –, keyring, encrypted signing key,
screenshots) and the ntfy data.

- Encryption: AES-256 (GPG, symmetric) with the **backup key** `~/.paco-backup-key`. This key
  is **never** copied to the share. **Store in password manager** – without it, no backup can be
  restored. Even an open guest share only reads unreadable data this way.
- Settings in `~/.paco-backup.conf`, e.g. `SMB_SHARE=//nas2/backup`, `SMB_DIR=PaCo-Backup`, `KEEP_DAYS=14`.
- The SMB transfer runs in a small Docker image (`deploy/backup/Dockerfile`), nothing is installed on the host.
- Schedule via `crontab -e`: `30 3 * * * /home/<user>/paco/deploy/backup/backup.sh >> /home/<user>/paco-backup.log 2>&1`

## Restore

```bash
# Backup-Datei von der Freigabe holen, dann:
gpg --batch --pinentry-mode loopback --passphrase-file ~/.paco-backup-key -d paco-2026-11-22_0330.tar.gz.gpg | tar -xzf -
# Ergebnis: paco/ (Code + deploy/.env), paco-data/, paco-ntfy/ – an ihren Platz legen, dann:
cd paco && docker compose -f deploy/docker-compose.yml up -d --build
```
