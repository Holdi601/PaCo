<!-- translated from deploy/easy/LIESMICH.md @ f542a21dfcf88222 – edit the German source, not this file -->

# PaCo-Server – jednostavna instalacija

Za roditelje bez tehničkog znanja: Server radi na PC-u ili malom kućnom serveru koji je po mogućnosti uvijek uključen
(Windows PC, Linux računalo, Raspberry Pi 4/5, NAS s Dockerom). Skripta pita sve potrebne podatke. Adresu, certifikat,
prosljeđivanje portova i push poruke postavlja sama.

## Što ti treba

- **Docker**: na Windowsu [Docker Desktop](https://www.docker.com/products/docker-desktop/), na Linuxu Docker s Composeom
- **Besplatni DuckDNS račun**: [duckdns.org](https://www.duckdns.org), prijava npr. putem Googlea ili GitHuba.
  Tamo stvoriš ime, npr. `familie-mueller-paco`, i kopiraš **token**.
  - **Već imaš DuckDNS za Home Assistant?** Tada uzmi isti token i jednostavno stvori *drugo* ime za
    PaCo (do 5 imena je besplatno). Home Assistant nastavlja raditi nepromijenjen.
- **Router s UPnP-om**, ili ručno prosljeđuješ dva porta (vidi dolje).

## Postavljanje

1. Ovaj folder trajno spremi negdje, npr. `C:\PaCo-Server` ili `~/paco-server`.
2. Pokreni:
   - **Windows**: dvoklik na **`setup.cmd`**
   - **Linux**: `sh setup.sh`
3. Unesi DuckDNS ime, token i svoju e-mail adresu. Nakon 2–5 minuta skripta prikazuje adresu PaCo stranice
   i tvoju privremenu lozinku.
4. **Važno:** Sadržaj datoteke `.env` kopiraj u svoj upravitelj lozinki. On sadrži glavni ključ.

Nakon toga prijavi se na PaCo stranicu, stvori profile za djecu i instaliraj PaCo na njihove PC-ove.

## Router

Skripta prosljeđuje portove **8790** (PaCo) i **8792** (Push) putem UPnP-a. Ako to ne uspije:

- **FRITZ!Box**: *Heimnetz → Netzwerk → Netzwerkeinstellungen →* uključi „Statusinformationen über UPnP übertragen“,
  i pod *Internet → Freigaben →* za PC servera postavi „Selbstständige Portfreigaben für dieses Gerät erlauben“.
  Ili tamo ručno stvori dva prosljeđivanja portova (TCP 8790 i 8792) za taj PC.
- **Drugi routeri**: u priručniku potraži „UPnP“ ili „Portweiterleitung“.
- Ako skripta prijavi **„keine eigene öffentliche IPv4“** (DS-Lite/CGNAT, npr. kod nekih kabelskih i optičkih priključaka),
  server nije dostupan izvana. Zatraži od pružatelja usluga javnu IPv4 adresu; to je često besplatno.

## Dobro je znati

- **Ažuriranja**: ponovno pokreni `setup.cmd` odnosno `setup.sh`. Preuzima se nova slika, postavke ostaju sačuvane.
- **PC servera bi trebao biti uključen.** Ako je isključen, na PC-ovima djece vrijede zadnje poznata pravila.
  Promjene i obavijesti stižu tek kada ponovno radi. Na Windowsu u planu napajanja isključi hibernaciju.
  Docker Desktop se automatski pokreće nakon prijave u Windows.
- **Podaci** se nalaze u Docker volumima (`paco-server_paco-data` itd.), ne u ovom folderu. Brisanje samo s `docker compose down -v`.
- **Problemi**: `docker compose logs duckdns` prikazuje adresu i certifikat, `docker compose logs paco` prikazuje server.
