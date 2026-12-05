<!-- translated from docs/client-install.md @ d55f7127b9f42848 – edit the German source, not this file -->

# Nastavení dětského počítače (návod pro rodiče)

Délka: cca 5 minut. Potřebujete PC dítěte a **účet správce** na tomto PC.

## Předem zkontrolovat

- **Dítě má vlastní účet Windows**, který **není administrátorem**. V instalačním programu můžeš zaškrtnutím přepnout dětský účet s oprávněním správce na standardní účet.
- Znáš heslo k **účtu administrátora** na PC (např. ke svému vlastnímu účtu). Dítě ho nesmí znát.
- Doporučeno: V nastavení Windows vypni omezení Microsoft Family pro dítě, aby se oba systémy navzájem neblokovaly.

## Instalace

1. Přihlaste se na dětském PC pod **účtem správce**, ne pod účtem dítěte.
2. Otevřete webové stránky PaCo → **Zařízení** → **Stáhnout instalační program**.
   Soubor již obsahuje adresu serveru a jednorázový párovací kód (platný 24 hodin).
3. Spusťte `PaCo-Setup.exe` a odpovězte na otázku systému Windows „Povolit změny?“ možností **Ano**.
   Pokud se zobrazí zpráva „Tento počítač byl chráněn systémem Windows“: **Další informace → Přesto spustit**.
4. Klikněte na **Připojit**.
5. U každého účtu systému Windows vyberte, ke kterému dítěti patří, nebo zvolte „žádné dítě“ pro dospělé.
6. **Kontrola zabezpečení**: PaCo zkontroluje, zda je dětský účet standardním účtem, zda mají účty správců heslo,
   zda běží antivirová ochrana, firewall a SmartScreen atd. Zaškrtnutím políčka „Automaticky použít doporučené opravy“
   PaCo opraví vše, co umí samo. **Červené body bez automatické opravy prosím vyřešte sami**, zejména nastavte heslo
   pro každý účet správce.
7. **Instalovat**. Hotovo.

Poté na webu pod **Oznámení v telefonu** nastavte aplikaci ntfy, aby se upozornění okamžitě dostala do vašeho telefonu.

Pravidla platí okamžitě pro všechny přihlášené děti a od dalšího přihlášení pro všechny ostatní.

## Co vidí dítě

- Ikona štítu v oznamovací oblasti vpravo dole. Při najetí myší zobrazuje zbývající čas.
- Upozornění 10, 5 a 1 minutu před uplynutím.
- Po uplynutí času, podle nastavení:
  - **Obrazovka uzamčení**: Zvuk se vypne a objeví se černá obrazovka. Pokračovat lze pouze pomocí
    odemykacího kódu rodičů nebo přídavného času přes webové stránky. Dítě se zde může také odhlásit.
  - **Odhlášení**: Zvuk se vypne a dítě je odhlášeno. Pokud se znovu přihlásí, má 60 sekund na
    zadání odemykacího kódu.

## Kód pro odemčení

Na webu u dítěte: **Kód pro odemčení → Vybrat dobu trvání → Vytvořit**. 10místný kód sdělíte dítěti,
např. telefonicky. Platí pouze dnes, pouze pro toto dítě a pouze jednou, a funguje **i bez internetu** na
PC. Po 5 nesprávných zadáních je vstup na několik minut zablokován.

## Aktualizace / Odstranění

- **Aktualizovat**: Spusťte nový instalační program v účtu správce a vyberte možnost **Aktualizovat**. Všechna
  nastavení zůstanou zachována.
- **Odstranit**: Nejprve na webu vyberte **Zařízení → Odebrat zařízení**. Poté na PC v účtu správce odeberte aplikaci pod
  *Nastavení → Aplikace → PaCo Rodičovská kontrola → Odinstalovat*.

## Tipy pro větší bezpečnost

- Nastavte **heslo BIOS/UEFI** a deaktivujte bootování z USB. Jinak může technicky zdatné dítě
  nastavit hodiny v BIOSu nebo spustit jiný systém.
- Žádné dítě nezná heslo k účtu správce.
- Na webu v sekci **Pravidla → Internet** zapněte možnost „Blokovat jiné prohlížeče“.
