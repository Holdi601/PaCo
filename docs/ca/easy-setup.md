<!-- translated from deploy/easy/LIESMICH.md @ f542a21dfcf88222 – edit the German source, not this file -->

# PaCo-Server – einfache Einrichtung

Per a pares sense coneixements tècnics: el servidor s'executa en un PC o un petit servidor domèstic que estigui encès sempre que sigui possible
(PC amb Windows, ordinador Linux, Raspberry Pi 4/5, NAS amb Docker). Un script pregunta tot el necessari. Configura automàticament l'adreça, el certificat,
la obertura de ports i les notificacions push.

## Què necessites

- **Docker**: a Windows [Docker Desktop](https://www.docker.com/products/docker-desktop/), a Linux Docker amb Compose
- **Un compte gratuït de DuckDNS**: [duckdns.org](https://www.duckdns.org), registre per exemple amb Google o GitHub.
  Allà crees un nom, per exemple `familie-mueller-paco`, i copies el **Token**.
  - **Ja tens DuckDNS per a Home Assistant?** Aleshores utilitza el mateix token i crea simplement un *segon* nom per
    PaCo (fins a 5 noms són gratuïts). Home Assistant continua funcionant sense canvis.
- **Un router amb UPnP**, o bé obres dos ports manualment (vegeu més avall).

## Configuració

1. Desa aquesta carpeta en un lloc permanent, per exemple `C:\PaCo-Server` o `~/paco-server`.
2. Inicia:
   - **Windows**: Fes doble clic a **`setup.cmd`**
   - **Linux**: `sh setup.sh`
3. Introdueix el nom de DuckDNS, el token i la teva adreça de correu electrònic. Després de 2–5 minuts, l'script mostrarà l'adreça de la pàgina de PaCo
   i la teva contrasenya provisional.
4. **Important:** Copia el contingut del fitxer `.env` al teu gestor de contrasenyes. Conté la clau mestra.

Després, inicia sessió a la pàgina de PaCo, crea els perfils dels nens i instal·la PaCo als seus ordinadors.

## Router

L'script allibera els ports **8790** (PaCo) i **8792** (Push) mitjançant UPnP. Si no funciona:

- **FRITZ!Box**: activa *Heimnetz → Netzwerk → Netzwerkeinstellungen →* „Statusinformationen über UPnP übertragen“,
  i a *Internet → Freigaben →*, configura el PC servidor amb „Selbstständige Portfreigaben für dieses Gerät erlauben“.
  O bé, crea-hi manualment dues obertures de port (TCP 8790 i 8792) per a aquest PC.
- **Altres routers**: consulta el manual buscant „UPnP“ o „Portweiterleitung“.
- Si l'script informa **„keine eigene öffentliche IPv4“** (DS-Lite/CGNAT, p. ex., en algunes connexions de cable i fibra òptica),
  no es pot accedir al servidor des de fora. Demana una adreça IPv4 pública al teu proveïdor; sovint és gratuït.

## Cal saber-ho

- **Actualitzacions**: torna a executar `setup.cmd` o `setup.sh`. Es descarregarà la nova imatge i es conservaran els ajustaments.
- **L'ordinador del servidor ha de romandre encès.** Si està apagat, als ordinadors dels nens s'aplicaran les últimes regles conegudes.
  Els canvis i les notificacions només arribaran quan torni a funcionar. A Windows, desactiva la hibernació al pla d'estalvi d'energia.
  Docker Desktop s'inicia automàtament després de l'inici de sessió de Windows.
- **Les dades** es troben en volums de Docker (`paco-server_paco-data`, etc.), no en aquesta carpeta. Elimina-les només amb `docker compose down -v`.
- **Problemes**: `docker compose logs duckdns` mostra l'adreça i el certificat, i `docker compose logs paco` mostra els del servidor.
