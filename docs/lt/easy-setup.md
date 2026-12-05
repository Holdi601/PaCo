<!-- translated from deploy/easy/LIESMICH.md @ f542a21dfcf88222 – edit the German source, not this file -->

# PaCo-Server – paprastas diegimas

Tėvams, kurie neturi techninių žinių: serveris veikia kompiuteryje arba mažame namų serveryje, kuris kuo ilgiau būtų įjungtas
(„Windows“ kompiuteris, „Linux“ kompiuteris, „Raspberry Pi 4/5“, NAS su „Docker“). Skriptas paklausia visko, ko reikia. Adresą, sertifikatą,
prievadų atidarymą ir pranešimus jis nustato pats.

## Ko tau reikia

- **Docker**: „Windows“ sistemoje [Docker Desktop](https://www.docker.com/products/docker-desktop/), „Linux“ sistemoje Docker su Compose
- **Nemokama DuckDNS paskyra**: [duckdns.org](https://www.duckdns.org), prisijungti galima pvz. naudojant Google arba GitHub.
  Ten sukuriate pavadinimą, pvz. `familie-mueller-paco`, ir nukopijuojate **Tokeną**.
  - **Jau turite DuckDNS Home Assistant?** Tada naudokite tą patį tokeną ir tiesiog sukurkite *antrą* pavadinimą
    PaCo (iki 5 pavadinimų yra nemokama). Home Assistant veikia nepasikeitęs.
- **Maršrutizatorius su UPnP**, arba du prievadus atidarykite rankiniu būdu (žr. žemiau).

## Diegimas

1. Šį aplanką išsaugokite nuolatinėje vietoje, pvz. `C:\PaCo-Server` arba `~/paco-server`.
2. Paleiskite:
   - **Windows**: dukart spustelėkite **`setup.cmd`**
   - **Linux**: `sh setup.sh`
3. Įveskite DuckDNS pavadinimą, tokeną ir savo el. pašto adresą. Po 2–5 minučių skriptas parodo PaCo puslapio adresą
   ir jūsų laikiną slaptažodį.
4. **Svarbu:** Failo `.env` turinį nukopijuokite į slaptažodžių tvarkyklę. Jame yra pagrindinis raktas.

Tada prisijunkite prie PaCo puslapio, sukurkite vaikų paskyras ir įdiekite PaCo jų kompiuteriuose.

## Maršrutizatorius

Skriptas automatiškai atidaro prievadus **8790** (PaCo) ir **8792** (Push) naudojant UPnP. Jei tai nepavyksta:

- **FRITZ!Box**: *Heimnetz → Netzwerk → Netzwerkeinstellungen →* įjunkite „Statusinformationen über UPnP übertragen“,
  o skiltyje *Internet → Freigaben →* serverio kompiuteriui nustatykite „Selbstständige Portfreigaben für dieses Gerät erlauben“.
  Arba ten rankiniu būdu sukurkite du prievadų atidarymus (TCP 8790 ir 8792) šiam kompiuteriui.
- **Kiti maršrutizatoriai**: vadove ieškokite „UPnP“ arba „Portforwarding“.
- Jei skriptas praneša **„keine eigene öffentliche IPv4“** (DS-Lite/CGNAT, pvz., kai kuriuose kabeliniuose ir šviesolaidinio tinklo jungtyse),
  serveris iš išorės nepasiekiamas. Paprašykite paslaugų teikėjo viešojo IPv4 adreso; tai dažnai būna nemokama.

## Verta žinoti

- **Atnaujinimai**: paleiskite `setup.cmd` arba `setup.sh` dar kartą. Naujas atvaizdas atsisiunčiamas, nustatymai išsaugomi.
- **Serverio kompiuteris turėtų likti įjungtas.** Jei jis išjungtas, vaikų kompiuteriuose galioja paskutiniai žinoti taisyklės.
  Pakeitimai ir pranešimai pasiekiami tik tada, kai serveris vėl veikia. „Windows“ energijos taupymo plane išjunkite miego režimą.
  Docker Desktop automatiškai paleidžiamas prisijungus prie „Windows“.
- **Duomenys** saugomi Docker tūriuose (`paco-server_paco-data` ir kt.), ne šiame aplanke. Šalinti tik naudojant `docker compose down -v`.
- **Problemos**: `docker compose logs duckdns` parodo adresą ir sertifikatą, `docker compose logs paco` – serverio žurnalą.
