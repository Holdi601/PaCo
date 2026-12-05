<!-- translated from docs/client-install.md @ d55f7127b9f42848 – edit the German source, not this file -->

# Gyerekszámítógép beállítása (útmutató szülőknek)

Időtartam: kb. 5 perc. Szükséged van a gyermek számítógépére és a **rendszergazdai fiókra** ezen a gépen.

## Előzetes ellenőrzés

- **A gyermeknek saját Windows-fiókkal kell rendelkeznie**, amely **nem rendszergazdai**. A telepítőprogramban egy
  jelölőnégyzettel átalakíthatsz egy rendszergazdai gyermeket alapértelmezett fiókká.
- Ismered a számítógépen lévő egyik **rendszergazdai fiók** jelszavát (pl. a sajátod). A gyermek nem ismerheti ezt.
- Ajánlott: A Windows beállításaiban távolítsd el a Microsoft Family korlátozásait a gyermek számára, hogy a két
  rendszer ne ütközzön egymással.

## Telepítés

1. Jelentkezz be a gyermek számítógépén a **rendszergazdai fiókkal**, ne a gyermek fiókjával.
2. Nyisd meg a PaCo weboldalát → **Eszközök** → **Telepítő letöltése**.
   A fájl már tartalmazza a szervercímet és egy egyszeri párosítási kódot (24 óráig érvényes).
3. Indítsd el a `PaCo-Setup.exe` fájlt, és válaszolj **Igen**-nel a Windows „Változtatások engedélyezése?” kérdésére.
   Ha megjelenik a „A számítógépet a Windows védte” üzenet: **További információk → Futtatás mégis**.
4. Kattints a **Kapcsolódás** gombra.
5. Minden Windows-fióknál válaszd ki, melyik gyermekhez tartozik, vagy jelöld „nincs gyermek”-nek a felnőttek fiókjait.
6. **Biztonsági ellenőrzés**: A PaCo ellenőrzi, hogy a gyermeki fiók alapértelmezett-e, hogy a rendszergazdai fiókoknak
   van-e jelszavuk, hogy fut-e a vírusvédelem, a tűzfal és a SmartScreen stb. A „Ajánlott javítások automatikus
   alkalmazása” jelölőnégyzet bejelölésével a PaCo elvégzi azt, amit maga tud. **A piros pontokat automatika nélkül
   magadnak kell megoldani**, különösen jelszó beállítását minden rendszergazdai fiókhoz.
7. **Telepítés**. Kész.

Ezután a weboldalon az **Mobil értesítések** alatt állítsd be az ntfy alkalmazást, hogy a riasztások azonnal megérkezzenek
a telefonodra.

A szabályok azonnal érvényesek minden bejelentkezett gyermekre, és a következő bejelentkezéstől kezdve minden másra is.

## Amit a gyermek lát

- Egy pajzs ikon az információs sávban, jobb alul. Ha az egeret fölé viszed, mutatja a hátralévő időt.
- Emlékeztetők 10, 5 és 1 perccel a letelte előtt.
- Időleteltkor, beállítástól függően:
  - **Zárolt képernyő**: A hang kikapcsol, és fekete képernyő jelenik meg. Tovább csak szülői feloldó kóddal vagy
    a weboldalon keresztül igényelhető plusz idővel lehet haladni. A gyermek itt ki is jelentkezhetszik.
  - **Kijelentkezés**: A hang kikapcsol, és a gyermeket kijelenti. Ha újra bejelentkezik, 60 másodperce van
    feloldó kód megadására.

## Feloldó kód

A weboldalon a gyermeknél: **Feloldó kód → Időtartam választása → Létrehozás**. A 10 jegyű kódot mondjuk el a gyermeknek,
pl. telefonon. Csak ma érvényes, csak erre a gyermekre és csak egyszer, és **internet nélkül is működik** a
számítógépen. 5 hibás bevitel után a bevitelet néhány percre letiltják.

## Frissítés / Eltávolítás

- **Frissítés**: Indítsd el az új telepítőprogramot a rendszergazdai fiókkal, és válaszd a **Frissítés** lehetőséget. Minden
  beállítás megmarad.
- **Eltávolítás**: Először a weboldalon válaszd az **Eszközök → Eszköz eltávolítása** lehetőséget. Ezután a számítógépen,
  a rendszergazdai fiókkal, a *Beállítások → Alkalmazások → PaCo Gyermekvédelem → Eltávolítás* menüpont alatt távolítsd el.

## Tippek a nagyobb biztonságért

- Állíts be **BIOS/UEFI jelszót**, és tiltsd le az USB-ről történő indítást. Máskülönben egy technikailag jártas gyermek
  átállíthatja az órát a BIOS-ban, vagy másik rendszert indíthat.
- Semmilyen gyermek nem ismeri a rendszergazdai fiók jelszavát.
- A weboldalon a **Szabályok → Internet** alatt kapcsold be az „Egyéb böngészők letiltása” opciót.
