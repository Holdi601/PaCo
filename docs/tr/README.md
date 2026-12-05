<!-- translated from README.md @ 6658ee1b224a9388 – edit the German source, not this file -->

# PaCo – Windows için Kendi Sunucunda Barındırılan Çocuk Koruma

**➡ Resimli ve Kurulum Rehberli Proje Web Sitesi: https://holdi601.github.io/PaCo/** ([English](https://holdi601.github.io/PaCo/) · [Deutsch](https://holdi601.github.io/PaCo/de/))

PaCo, Windows PC'lerde çocukların **ekran süresini** sınırlar, **web sitelerini ve programları** filtreler ve ebeveynlere kimin ne kadar süreyle PC başında olduğunu
**canlı olarak** gösterir. Sunucu kendi ev sunucunuzda (Docker) çalışır. Bulut hizmeti veya abonelik yoktur ve
çocuk verileri kendi ağınızdan dışarı çıkmaz.

> Microsoft Family Safety'nin yerine geliştirildi; bu uygulama bizde birkaç hafta sonra sürekli olarak zaman sınırlarını uygulamayı bırakıyordu.

## Özellikler

**Für Eltern (Weboberfläche, auch am Handy)**
- Übersicht pro Kind: heute genutzt, Restzeit, *ist gerade am PC*, aktuelles Programm, Status je Gerät (online/offline)
- Ein Tipp für **+15 / +30 / +60 Minuten** oder „heute unbegrenzt“. Ist der PC online, wirkt das nach wenigen Sekunden.
- **Jetzt sperren** (einzeln oder alle Kinder)
- **Freischaltcodes** (z. B. „30 Minuten“). Sie funktionieren auch, wenn der Kinder-PC **offline** ist, und gelten nur
  für dieses Kind, nur heute und nur einmal.
- Wochenplan: Minuten pro Tag und erlaubter Zeitraum (z. B. 14:00–19:00), mit Kopieren auf andere Tage
- Mehrere PCs: Tageszeit für alle PCs zusammen oder pro PC; einzelne PCs (z. B. Schul-Laptop) ohne Zeitlimit
- **Zeitlimits für Apps, Webseiten und Kategorien** (z. B. „Spiele 60 Min“, „Videos 30 Min“) – gezählt wird nur, was im
  Vordergrund ist; danach werden Programme geschlossen und Webseiten bis Mitternacht gesperrt
- **Lernzeit**: Lern-Apps und Lern-Webseiten im Vordergrund verbrauchen keine PC-Zeit
- **Lernmodus** (optional): Ist die Zeit aufgebraucht, bleiben Lern-Apps, Lern-Webseiten und **Hilfsmittel** (z. B.
  Taschenrechner) nutzbar – auch **einzelne Seiten oder Videos** (z. B. genau ein YouTube-Video, sonst kein YouTube).
  Alles andere wird geschlossen, eingebettete fremde Seiten bleiben gesperrt, Musik im Hintergrund hört auf.
- **Übungen gegen Zusatzzeit** (Deutsch und Mathe, Grundschule nach KMK-Standards): jede Aufgabe neu erzeugt, z. B.
  Leseverständnis mit immer neuen Geschichten; Schwierigkeit 1–10 fest oder automatisch; X Minuten pro gelöster Übung;
  optional „erst üben, dann PC-Zeit“; Statistik, welche Fragearten schwerfallen
  Andere Sprachen: Lese- und Matheaufgaben werden mit einer kostenlosen KI (lokal mit Ollama oder DeepL Free)
  übersetzt und geprüft – `python tools/exercises/build_bank.py --lang fr`; Oberflächentexte genauso mit
  `python tools/i18n/ai_translate.py`; alles zusammen rund um die Uhr: `python tools/ai/run_all.py`
- Bei Zeitablauf wahlweise **Sperrbildschirm** oder **sofortiges Abmelden**, jeweils vorher Ton aus; Warnung 5 und 1 Minute vorher
- Gesperrte Programme, gesperrte Webseiten (mit Vorlagen), SafeSearch, YouTube-Jugendschutz, kein privates Surfen,
  andere Browser sperren
- Statistik: 14-Tage-Verlauf, Programme pro Tag, Ereignisse (gesperrt, abgemeldet, falscher Code …)
- Warnungen: Kinderkonto mit Admin-Rechten, Gerät lange offline, Uhr verstellt, Deinstallation
- **Alarme**: Stichwörter (Suizid, Drogen, Gewalt, sexuelle Inhalte, Mobbing, Grooming, Extremismus, eigene) in
  Suchen, Fenstertiteln und Chats werden **lokal** erkannt. Gemeldet wird nur der Treffer mit kurzem Ausschnitt,
  **sofort als Push aufs Handy** über ein selbst gehostetes [ntfy](https://ntfy.sh). Bei Suizid-Stichwörtern sieht das
  Kind ein Hilfsangebot.
- **Bildschirmfoto auf Knopfdruck**: verschlüsselt gespeichert, nur für die eigene Familie sichtbar, nach 7 Tagen gelöscht.
  Das Kind wird optional informiert.
- **Familie**: Eltern laden weitere Elternteile in ihre Familie ein.
- **Sicherheits-Check** des Kinder-PCs (beim Einrichten und täglich): Standardkonto, Admin-Passwort, UAC,
  Virenschutz, Firewall, SmartScreen, Gastkonto, Auto-Login. Wo möglich mit automatischer Korrektur.
- **Auto-Update** der PCs auf Knopfdruck. Updates kommen nur über den eigenen Server und nur signiert.
- **Standort** pro Gerät (aus / auf Anforderung / alle 15 Minuten) über den Windows-Ortungsdienst, mit Karte
  (OpenStreetMap) und IP-Verlauf. Funktioniert auch am Anmeldebildschirm, z. B. bei Diebstahl. Speicherung 30 Tage.

- **39 Dil**: Tüm AB resmi dilleri, diğer Avrupa dilleri (Norveççe, İzlandaca, Ukraynaca,
  Türkçe, Sırpça dahil) ve Çince (basitleştirilmiş ve geleneksel/Tayvan), Japonca ve Korece. Her
  ebeveyn web sitesinde kendi dilini seçer. Çocuk için PC'de dil ayarı yapılabilir (kilit ekranı,
  uyarılar). Alarm anahtar kelimeleri her dilde mevcuttur ve yardım teklifi ülkenin acil durum numaralarını belirtir.

**Sunucu Yöneticisi (Süper Yönetici) için**
- Aileler oluşturun, ebeveynleri **davet bağlantısı** ile davet edin (7 gün geçerli, tek kullanımlık). Açık kayıt yoktur.
- Hesapları kilitleyin, erişimi sıfırlayın (şifremi unuttum / telefon kayboldu), aileleri yönetin
- Yönetici **hiçbir** çocuk verisini görmez. Her aile yalnızca kendi çocuklarını ve cihazlarını görür.

**Çocuk bilgisayarında**
- Yerleşik .NET çalışma zamanına sahip tek bir kurulum programı. Önceden kurulum gerektirmez (Windows 10/11, x64).
- Programı web sitesinden indirin, yönetici hesabında çalıştırın ve çocuk hesaplarını işaretleyin. Bitti.
- Süre dolmadan 10 / 5 / 1 dakika önce uyarılar, kalan süre sistem tepsisinde gösterilir

## Yapı

```
 Eltern (Browser) ──HTTPS + Login + 2FA──▶  PaCo-Server (ASP.NET Core, SQLite, Docker)
                                              │  signiert Regeln (ECDSA P-256)
 Kinder-PC                                    │
 ┌──────────────────────────────┐   HTTPS     │
 │ PaCo-Dienst (LocalSystem)    │◀───────────▶┘  Geräte-Token, alle 15–30 s
 │  • Zeit zählen & durchsetzen │
 │  • Regeln signiert gecacht   │  → funktioniert offline weiter
 │  • Browser-/App-Sperren      │
 ├──────────────────────────────┤
 │ Sitzungs-Agent (SYSTEM, in   │  Sperrbildschirm auf eigenem Desktop,
 │ der Kinder-Sitzung)          │  Ton aus, Warnungen, Programm-Statistik
 └──────────────────────────────┘
```

| Klasör | İçerik |
|---|---|
| `src/PaCo.Shared` | Ortak çekirdek: Kurallar, zaman mantığı, imzalar, kilit açma kodları |
| `src/PaCo.Server` | Web sunucusu, ebeveyn arayüzü, cihaz API'si |
| `src/PaCo.Client` | Windows: Yükleyici, hizmet, oturum ajanı (tek bir `PaCo.exe`) |
| `tests/PaCo.Tests` | Birim, API ve web arayüzü uçtan uca testleri |
| `deploy/` | Dockerfile, docker-compose, örnek yapılandırma |
| `docs/` | Kılavuzlar ve güvenlik konsepti |

## Dokümantasyon

- [Sunucuyu kurun](server-setup.md): Docker, HTTPS sertifikası, yönlendirici, ilk yönetici
- [Çocuk bilgisayarını kurun](client-install.md): Ebeveynler için rehber
- [Güvenlik](security.md): Manipülasyona karşı koruma, sınırlar, tehdit modeli
- [İşletim](operations.md): Günlükler, hata ayıklama, yedekleme, güncellemeler
- [Geliştirme](development.md): Derleme, testler, mimari detaylar

## Hızlı Başlangıç (Sunucu)

**Teknik bilgi olmadan:** En son sürümdeki `PaCo-Server-Einfach.zip` dosyasını açın ve `setup.cmd` (Docker Desktop yüklü Windows) veya `setup.sh` (Linux) komutunu çalıştırın – hazır imaj, DuckDNS, sertifika ve UPnP ile port yönlendirme otomatik olarak kurulur ([Rehber](easy-setup.md)).

```bash
cp deploy/.env.example deploy/.env      # Adresse, Zertifikat, Datenordner eintragen
docker compose -f deploy/docker-compose.yml up -d --build
docker exec -it paco dotnet PaCo.Server.dll admin-create du@example.org
```

Ardından `https://<deine-adresse>:8790` adresini açın, gösterilen geçici şifreyle giriş yapın, kendi şifrenizi belirleyin ve kimlik doğrulama uygulamasını kurun.

## Gizlilik

- Tüm veriler kendi sunucunuzda bulunur (veri klasöründeki SQLite dosyası).
- Program başına kullanım süreleri, olaylar ve kurallar kaydedilir; **ekran görüntüsü** ve **klavye girdileri** kaydedilmez.
- Depo, **erişim bilgileri**, anahtarlar veya kullanıcı verisi içermez. Bir Pre-Commit-Hook bunu engeller (bkz. [docs/development.md](development.md)).
