<!-- translated from docs/client-install.md @ d55f7127b9f42848 – edit the German source, not this file -->

# Bērna datora iestatīšana (norādījums vecākiem)

Ilgums: aptuveni 5 minūtes. Tev ir nepieciešams bērna dators un **administratora konts** šajā datorā.

## Pārbaudīt pirms instalēšanas

- **Bērnam ir sava Windows konta**, kas **nav administrators**. Instalētājprogrammā vari ar atzīmi pārvērst administratora bērnu kontu par standarta kontu.
- Zini kāda **administratora konta** paroli datorā (piemēram, savu pašu kontu). Bērnam tā nedrīkst būt zināma.
- Ieteicams: Windows iestatījumos noņemt Microsoft Family ierobežojumus bērnam, lai abas sistēmas netraucētu viena otrai.

## Instalēšana

1. Uz bērna datora pieslēgties ar **administratora kontu**, nevis ar bērna kontu.
2. Atvērt PaCo vietni → **Ierīces** → **Lejupielādēt instalētāju**.
   Failā jau ir iekļauta servera adrese un vienreizējās saistīšanas kods (derīgs 24 stundas).
3. Palaist `PaCo-Setup.exe` un uz Windows jautājumu „Atļaut izmaiņas?“ atbildēt ar **Jā**.
   Ja parādās „Dators tika aizsargāts ar Windows“: **Vairāk informācijas → Tomēr palaist**.
4. Klikšķināt **Pievienot**.
5. Katram Windows kontam izvēlēties, kuram bērnam tas pieder, vai „bez bērna“ pieaugušajiem.
6. **Drošības pārbaude**: PaCo pārbauda, vai bērna konts ir standarta konts, vai administratora kontiem ir parole,
   vai darbojas vīrusu aizsardzība, ugunsmūris un SmartScreen utt. Ar atzīmi pie „Automātiski piemērot ieteiktos labojumus“
   PaCo izlabo to, ko var izlabot pats. **Sarkanos punktus bez automātikas lūdzu nokārtot pašam**, galvenokārt
   uzstādīt paroli katram administratora kontam.
7. **Instalēt**. Gatavs.

Pēc tam vietnē zem **Mobilo ierīču paziņojumi** iestatīt ntfy lietotni, lai brīdinājumi nekavējoties nonāktu telefonā.

Noteikumi uzreiz stājas spēkā visiem pieslēgtajiem bērniem un no nākamās pieslēgšanās reizes – visiem pārējiem.

## Ko redz bērns

- Vairoga simbols informācijas joslā apakšējā labajā stūrī. Uzvedot ar peli virs tā, parādās atlikušais laiks.
- Paziņojumi 10, 5 un 1 minūti pirms laika beigām.
- Laikam beidzoties, atkarībā no iestatījuma:
  - **Bloķēšanas ekrāns**: Skaņa izslēdzas un parādās melns ekrāns. Turpināt var tikai ar vecāku atbloķēšanas kodu
    vai papildu laiku, izmantojot vietni. Bērns tur var arī atslēgties.
  - **Atslēgties**: Skaņa izslēdzas un bērns tiek atslēgts. Ja tas pieslēdzas vēlreiz, tam ir 60 sekundes,
    lai ievadītu atbloķēšanas kodu.

## Atbloķēšanas kods

Vietnē pie bērna: **Atbloķēšanas kods → Izvēlēties ilgumu → Ģenerēt**. 10 ciparu kodu pasaka bērnam,
piemēram, pa telefonu. Tas derīgs tikai šodien, tikai šim bērnam un tikai vienu reizi, un tas darbojas **arī bez interneta**
datorā. Pēc 5 nepareiziem ievadījumiem ievade tiek bloķēta uz dažām minūtēm.

## Atjaunināt / Noņemt

- **Atjaunināt**: Palaist jauno instalētāju administratora kontā un izvēlēties **Atjaunināt**. Visi
  iestatījumi saglabāsies.
- **Noņemt**: Vispirms vietnē izvēlēties **Ierīces → Noņemt ierīci**. Pēc tam datorā administratora kontā zem
  *Iestatījumi → Lietotnes → PaCo Bērnu aizsardzība → Atinstalēt* noņemt.

## Padomi lielākai drošībai

- Uzstādīt **BIOS/UEFI paroli** un atspējot startēšanu no USB. Pretējā gadījumā tehniski zinošs bērns var mainīt
  laiku BIOS vai palaist citu sistēmu.
- Neviens bērns nezina administratora konta paroli.
- Vietnē zem **Noteikumi → Internets** ieslēgt opciju „Bloķēt citus pārlūkus“.
