<!-- translated from docs/operations.md @ 9dff23a287b2e854 – edit the German source, not this file -->

# Operació, resolució d'errors i còpia de seguretat

## Registres

**Servidor**

```bash
docker logs --tail 200 -f paco
```

Es registren els inicis de sessió (també els fallits, amb IP), les suspensions de comptes, les invitacions, els vincles i els errors.
Els registres roten automàticament (5 × 10 MB).

**PC dels nens**

`C:\ProgramData\PaCo\paco.log` (només llegible com a administrador, rota als 2 MB). Conté, entre altres coses:

- Inici del servei i versió, sessions de nens detectades, inici i connexió de l'agent
- Cada bloqueig, alliberament, tancament de sessió i avís amb el motiu
- Errors de sincronització (servidor no accessible…)
- Regles acceptades o rebutjades

Els esdeveniments importants (bloquejat, sessió tancada, codi incorrecte, rellotge alterat, error de l'agent) es reporten addicionalment al servidor.
Apareixen a la web a les **Estadístiques** del nen i com a avís al **Resum**.

**A la web:**

- **Dispositius → 📋 Registre** (pares): tots els esdeveniments del PC, filtrables per *possibles intents d'eludir*
  (rellotge alterat, codi incorrecte, programa bloquejat iniciat, mode segur, ús sense Internet,
  programa de sessió tancat…) i *errors tècnics*. Amb **„Obtenir registre de diagnòstic“** el PC carrega les últimes
  entrades del seu `paco.log` (emmagatzemat xifrat, es conserven les 3 últimes).
- **Administració → 🩺 Estat dels dispositius** (superadministrador): versió, últim contacte i errors tècnics de tots els dispositius, sense
  dades dels nens.

Els errors del client es reporten automàticament al servidor, com a màxim 20 per hora i dispositiu.

Estat del servei al PC (PowerShell com a administrador):

```powershell
Get-Service PaCo
Get-Content C:\ProgramData\PaCo\paco.log -Tail 50
```

## Problemes freqüents

| Problema | Causa / Solució |
|---|---|
| Dispositiu „offline“ a la web | PC apagat o sense Internet. Busca „Sync failed“ al registre. Les regles segueixen vigents igualment. |
| „+15 Min“ no funciona | El PC està offline. En lloc d'això, dona al nen un **codi de desbloqueig**. |
| No es supervisa el nen | Web → Dispositius: Està associat el compte de Windows al nen? |
| Avís „Drets d'administrador“ | Converteix el compte del nen en un compte estàndard (Configuració → Comptes → Família i altres usuaris). |
| Codi de vincle no vàlid | És vàlid durant 24 h i només es pot utilitzar una vegada. Descarrega un nou instal·lador des de la web. |
| Avís de SmartScreen durant la instal·lació | El programa no està signat: *Més informació → Executar de totes maneres*. |

## Actualitzacions del client

1. **Publicar una nova versió** (desenvolupador): augmenta `<Version>` a `Directory.Build.props`, fes commit,
   crea la etiqueta i fes push (`git tag v1.2.0 && git push --tags`). GitHub Actions prova, construeix `PaCo-Setup.exe` i
   la publica juntament amb la suma de verificació SHA-256 com a release.
   Després, al PC del desenvolupador **signa**: `dotnet run tools/release/sign.cs -- release 1.2.0`. La clau privada
   només hi és (xifrada per a l'usuari de Windows); el servidor només accepta releases signades –
   un compte de GitHub compromès no pot instal·lar programari als PCs dels nens.
2. **Obtenir al servidor** (superadministrador): *Administració → Buscar actualitzacions a GitHub*. El servidor descarrega el
   release, verifica la suma de verificació i ofereix la versió immediatament, també per a noves instal·lacions.
3. **Distribuir**: *Administració → Actualitzar tots els dispositius* o per dispositiu pels pares a
   *Dispositius → Instal·lar actualització*.

Seguretat: Els PCs dels nens descarreguen les actualitzacions **només del teu servidor**. Cada actualització ve amb un manifest
(versió, SHA-256, mida) que el servidor signa amb la seva clau de signatura. El PC verifica la signatura i la suma de verificació,
substitueix el programa de manera atòmica i reinicia el servei. Si la nova versió no s'inicia, es restaura automàticament
la versió anterior.

## Còpia de seguretat

`deploy/backup/backup.sh` fa cada nit una còpia de seguretat xifrada de **tota la instal·lació** a un compartit SMB
(p. ex., un segon NAS): el directori PaCo inclòs `deploy/.env` (totes les credencials i la clau mestra), el
directori de dades (base de dades – còpia coherent en funcionament –, anell de claus, clau de signatura xifrada,
captures de pantalla) i les dades de ntfy.

- Xifratge: AES-256 (GPG, simètric) amb la **clau de còpia de seguretat** `~/.paco-backup-key`. Aquesta clau
  **mai** es copia al compartit. **Guarda-la al gestor de contrasenyes** – sense ella no es pot restaurar cap còpia de seguretat.
  Fins i tot un compartit obert per a convidats només llegiria dades il·legibles.
- Configuració a `~/.paco-backup.conf`, p. ex., `SMB_SHARE=//nas2/backup`, `SMB_DIR=PaCo-Backup`, `KEEP_DAYS=14`.
- La transferència SMB es fa en una imatge Docker petita (`deploy/backup/Dockerfile`); a l'amfitrió no s'instal·la res.
- Planificació amb `crontab -e`: `30 3 * * * /home/<user>/paco/deploy/backup/backup.sh >> /home/<user>/paco-backup.log 2>&1`

## Restaurar

```bash
# Backup-Datei von der Freigabe holen, dann:
gpg --batch --pinentry-mode loopback --passphrase-file ~/.paco-backup-key -d paco-2026-11-22_0330.tar.gz.gpg | tar -xzf -
# Ergebnis: paco/ (Code + deploy/.env), paco-data/, paco-ntfy/ – an ihren Platz legen, dann:
cd paco && docker compose -f deploy/docker-compose.yml up -d --build
```
