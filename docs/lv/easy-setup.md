<!-- translated from deploy/easy/LIESMICH.md @ f542a21dfcf88222 – edit the German source, not this file -->

# PaCo-serveris – vienkārša iestatīšana

Vecākiem bez tehniskām zināšanām: Serveris darbojas datorā vai mazā mājas serverī, kas pēc iespējas biežāk ir ieslēgts
(Windows dators, Linux dators, Raspberry Pi 4/5, NAS ar Docker). Skripts jautā visu nepieciešamo. Adresi, sertifikātu,
porta atvēršanu un push paziņojumus tas iestata automātiski.

## Kas tev ir nepieciešams

- **Docker**: Windows sistēmā [Docker Desktop](https://www.docker.com/products/docker-desktop/), Linux sistēmā Docker ar Compose
- **Bezmaksas DuckDNS konts**: [duckdns.org](https://www.duckdns.org), reģistrēšanās, piemēram, ar Google vai GitHub.
  Tur izveido nosaukumu, piemēram, `familie-mueller-paco`, un nokopē **Token**.
  - **Tev jau ir DuckDNS Home Assistant?** Tad izmanto to pašu Token un vienkārši izveido *otru* nosaukumu
    PaCo (līdz 5 nosaukumiem ir bezmaksas). Home Assistant turpina darboties bez izmaiņām.
- **Maršrutētājs ar UPnP**, vai arī tu manuāli atver divus portus (skatīt zemāk).

## Iestatīšana

1. Novieto šo mapi kādā pastāvīgā vietā, piemēram, `C:\PaCo-Server` vai `~/paco-server`.
2. Palaid:
   - **Windows**: Dubultklikšķis uz **`setup.cmd`**
   - **Linux**: `sh setup.sh`
3. Ievadi DuckDNS nosaukumu, Token un savu e-pasta adresi. Pēc 2–5 minūtēm skripts parāda PaCo lapas adresi
   un tavu pagaidu paroli.
4. **Svarīgi:** Nokopē faila `.env` saturu savā paroļu pārvaldītājā. Tas satur galveno atslēgu.

Pēc tam piesakies PaCo lapā, izveido bērnus un instalē PaCo viņu datoros.

## Maršrutētājs

Skripts automātiski atver portus **8790** (PaCo) un **8792** (Push), izmantojot UPnP. Ja tas neizdodas:

- **FRITZ!Box**: *Mājas tīkls → Tīkls → Tīkla iestatījumi →* ieslēdz „Pārsūtīt statusa informāciju par UPnP“,
  un zem *Internets → Koplietošana →* servera datoram uzstādi „Atļaut šai ierīcei patstāvīgi atvērt portus“.
  Vai arī tur manuāli izveido divas porta koplietošanas (TCP 8790 un 8792) šim datoram.
- **Citi maršrutētāji**: rokasgrāmatā meklē „UPnP“ vai „Porta pāradresācija“.
- Ja skripts ziņo **„nav publiska IPv4 adrese“** (DS-Lite/CGNAT, piemēram, dažos kabeļu un optiskās šķiedras savienojumos),
  serveris nav sasniedzams no ārpuses. Pieprasi publisku IPv4 adresi pie pakalpojuma sniedzēja; tas bieži ir bezmaksas.

## Labi zināt

- **Atjauninājumi**: Atkārtoti palaid `setup.cmd` vai `setup.sh`. Jaunais attēls tiek lejupielādēts, iestatījumi saglabājas.
- **Servera datoram jāpaliek ieslēgtam.** Ja tas ir izslēgts, bērnu datoros joprojām darbojas pēdējās zināmās tias.
  Izmaiņas un paziņojumi nonāk līdz tikai tad, kad serveris atkal darbojas. Windows enerģijas taupīšanas plānā
  izslēdz miega režīmu. Docker Desktop automātiski startē pēc Windows pieteikšanās.
- **Dati** glabājas Docker tilpumos (`paco-server_paco-data` utt.), nevis šajā mapē. Dzēst tikai ar `docker compose down -v`.
- **Problēmas**: `docker compose logs duckdns` parāda adresi un sertifikātu, `docker compose logs paco` parāda servera žurnālu.
