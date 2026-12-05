<!-- translated from docs/development.md @ 2f631f0a407a4704 – edit the German source, not this file -->

# Geliştirme

## Gereksinimler

- .NET SDK 10 (bkz. `global.json`)
- İstemci için Windows. Sunucu Linux ve macOS üzerinde de çalışır.

## Derleme ve test

```bash
dotnet build PaCo.slnx
dotnet test
```

Testler şunları kapsar:

- **Çekirdek**: Zaman kuralları (kota, zaman aralığı, ek süre, kodlar), kilidi açma kodları (manipülasyon, yanlış gün/çocuk),
  imza doğrulama, kaba kuvvet saldırısı engelleme
- **Sunucu/API**: Eşleştirme (tek kullanımlık kod), hesap eşleme, imza doğrulamalı senkronizasyon, yabancı çocukların ve
  hatalı token'ların reddedilmesi, **kiracı izolasyonu**
- **Uçtan uca web arayüzü**: TOTP ile yönetici girişi → davet → şifre + 2FA → çocuk ekleme → kurallar →
  ek süre, kilidi açma kodu, kilit → tüm sayfalar. Ayrıca hatalı denemelerden sonra hesap kilitleme.

Windows istemcisi için ayrıca bir VM testi (kurulum, zaman aşımı, kilit, oturum kapatma) mevcuttur, bkz.
`tests/e2e-vm/` (yakında).

## Sunucuyu yerel olarak başlatma

```bash
dotnet run --project src/PaCo.Server --launch-profile https
dotnet run --project src/PaCo.Server -- admin-create dev@example.org
```

Veriler `src/PaCo.Server/paco-data/` dizinine kaydedilir (git tarafından yok sayılır).

## İstemci

Birden fazla rol içeren tek bir `PaCo.exe`:

| Çağrı | Rol |
|---|---|
| `PaCo.exe` | Kurulum sihirbazı (çift tıklama, yönetici hakları ister) |
| `PaCo.exe --service` | Windows hizmeti (LocalSystem) |
| `PaCo.exe --agent <pipe>` | Oturum ajanı, çocuk oturumunda SYSTEM olarak hizmet tarafından başlatılır |
| `PaCo.exe --uninstall` | Kaldırma |
| `PaCo.exe --install --server URL --code CODE --child kind1=Lena [--make-standard kind1]` | gözetimsiz kurulum |

Bağımsız tek dosya olarak yayınla (.NET çalışma zamanını içerir):

```bash
dotnet publish src/PaCo.Client -c Release -o out/client
```

Docker derlemesi bunu otomatik olarak yapar ve dosyayı sunucu imajına `PaCo-Setup.exe` olarak yerleştirir. İndirme sırasında
sunucu, sunucu adresini ve eşleştirme kodunu dosyaya iliştirir (`SetupPayload`).

## Çeviriler

Kaynak dil Almancadır. Almanca metin aynı zamanda anahtardır (gettext'teki gibi):

- Web sitesi: Razor içinde `@T("…")` / `@F("… {0}", x)`, C# içinde `Ui.T` / `Ui.F` → `src/PaCo.Server/I18n/server.{lang}.json`
- İstemci: `L.T` / `L.F` / `L.In(lang, …)` → `src/PaCo.Client/I18n/client.{lang}.json`
- Ortak metinler (olaylar, güvenlik kontrolü, alarm kategorileri, yardım teklifi): `LocText.Of("…", args)`,
  `SharedText.T` → `src/PaCo.Shared/I18n/shared.{lang}.json`
- Dil başına alarm anahtar kelimeleri: `src/PaCo.Shared/I18n/keywords.{lang}.json`
- Etiket tabloları `// i18n-keys:start <katalog>` ve `// i18n-keys:end` arasındadır.

İstemci, olayları şablon ve argümanlarla (`LocText`) kaydeder; böylece web sitesi bunları ilgili ebeveynin dilinde görüntüler. Push bildirimleri, ailenin çoğu ebeveyninin seçtiği dilde gönderilir.

Metinleri değiştirdikten veya ekledikten sonra:

```
python tools/i18n/extract.py      # aktualisiert tools/i18n/keys/*.json
python tools/i18n/check.py        # zeigt fehlende Übersetzungen und Platzhalterfehler
```

`I18nTests`, bir dil bir metni çevirmediğinde, `{0}` yer tutucuları farklılaştığında veya anahtar listeleri güncel olmadığında başarısız olur. Yeni bir dil `Languages.All` içine eklenir (`src/PaCo.Shared/I18n/Languages.cs`).

## Veritabanı geçişleri

```bash
dotnet tool restore
dotnet ef migrations add <Name> --project src/PaCo.Server --output-dir Data/Migrations
```

## Gizli bilgiler ve Git

Klonladıktan sonra gizli bilgi koruyucusunu bir kez etkinleştir:

```bash
git config core.hooksPath .githooks
```

`.githooks/pre-commit` kancası şu öğeleri içeren commit'leri engeller:

- Veritabanları, anahtarlar, sertifikalar, `.env` dosyaları, Exe dosyaları
- Tipik gizli bilgi desenleri (özel anahtarlar, GitHub-/AWS token'ları, DuckDNS token'ı, şifre atamaları)
- Adları `.git/secret-envvars.txt` içinde yer alan ortam değişkenlerinin **değerleri** (örn. sunucu şifreleri)
- `.git/secret-patterns.txt` içindeki kişisel desenler (kendi alan adınız, adınız, ev IP'si …)

Her iki `.git/…` dosyası yalnızca yereldir ve asla commit edilmez.
